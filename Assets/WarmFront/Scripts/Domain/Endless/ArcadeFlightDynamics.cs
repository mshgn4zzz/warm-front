using System;
using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public class ArcadeFlightDynamics
    {
        public const float LaunchSpeed = 40f;
        public const float MinimumSpeed = GlideEnergy.MinimumSpeed;
        public const float CorridorHalfWidth = 232f;
        public const float Ceiling = 182f;

        private const float Gravity = 9.81f;
        private const float MaximumBank = 0.76f;
        private const float EdgeBlendWidth = 38f;
        private const float MinimumSink = 2.4f;
        private const float SteeringLoss = 0.29f;
        private const float ResponseLoss = 0.42f;

        private readonly AirContact _contact = new AirContact();
        private readonly GlideTuning _tuning;
        private readonly float _handling;
        private readonly GlideEnergy _energy;
        private FlightPressure _pressure;
        private float _bank;
        private float _pitch;
        private float _wingFold;

        public ArcadeFlightDynamics(GlideTuning tuning)
        {
            _tuning = tuning;
            FlightModifiers parts = tuning.Modifiers;
            _handling = (1f + tuning.ControlLevel * 0.07f) / (MathF.Sqrt(parts.Mass) * parts.Inertia);
            _energy = new GlideEnergy(tuning);
        }

        public static Vector3 ReadLaunchVelocity()
        {
            return new Vector3(0f, -MinimumSink, LaunchSpeed);
        }

        public void ApplyContact(FlockPass kind, float speed)
        {
            _contact.Apply(kind, speed);
        }

        public ArcadeFlightForces Evaluate(GlideInput input, Vector3 position, Vector3 velocity,
            Vector3 wind, float thermal, float boost, float seconds)
        {
            if (float.IsFinite(seconds) == false || seconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            FlightModifiers parts = _tuning.Modifiers;
            float foldTarget = 0f;
            if (input.IsFolded)
            {
                foldTarget = 1f;
            }

            float foldRate = (2.1f + _tuning.WingLevel * 0.19f) * parts.Fold;
            _wingFold += Math.Clamp(foldTarget - _wingFold, -seconds * foldRate, seconds * foldRate);
            boost = Math.Clamp(boost, 0f, 1f);
            _pressure = _pressure.Advance(velocity.Z, boost, _wingFold, seconds);
            float authority = 1f - SteeringLoss * _pressure.Intensity;
            float response = 1f - ResponseLoss * _pressure.Intensity;
            float stick = Shape(input.Bank) * authority;
            float edge = Math.Clamp((CorridorHalfWidth - MathF.Abs(position.X)) / EdgeBlendWidth, 0f, 1f);
            if (position.X * stick > 0f)
            {
                stick *= edge * (2f - edge);
            }

            float command = Shape(input.Pitch);
            float pitch = command * authority;
            if (pitch > 0f)
            {
                pitch *= Math.Clamp((Ceiling - position.Y) / 22f, 0f, 1f);
            }

            float rollRate = Math.Clamp(7.5f * _handling * parts.Roll, 5f, 12f) * response;
            float pitchRate = Math.Clamp(7f * _handling * parts.Pitch, 5f, 12f) * response;
            float sideways = Math.Clamp(velocity.Z * 0.815f, 24f, 40f) * MathF.Sqrt(parts.Lateral);
            sideways *= 1f - 0.18f * _wingFold;
            float targetX = stick * (sideways + MathF.Sign(stick) * wind.X * 0.35f);
            float air = Math.Clamp(thermal, 0f, 1f);
            float vertical = _energy.ReadVertical(pitch, velocity.Z, stick, _wingFold, air) + wind.Y;
            float targetY = Math.Min(vertical, Math.Max(-16f, (Ceiling - position.Y) * 1.65f));

            float x = Smooth(velocity.X, targetX, rollRate, seconds);
            float y = Smooth(velocity.Y, targetY, pitchRate, seconds);
            float z = _energy.ReadForward(velocity.Z, command, stick, _wingFold, wind.Z, air, boost, seconds);
            z = Math.Clamp(z + _contact.Advance(boost, seconds), MinimumSpeed, GlideEnergy.MaximumSpeed);
            x = Math.Clamp(x, Math.Min(0f, -CorridorHalfWidth - position.X) / seconds,
                Math.Max(0f, CorridorHalfWidth - position.X) / seconds);

            _bank = Smooth(_bank, MaximumBank * stick, rollRate, seconds);
            float inclination = Math.Clamp(MathF.Atan2(targetY, z) * 0.79f, -0.6f, 0.6f);
            _pitch = Smooth(_pitch, inclination, pitchRate, seconds);
            Quaternion attitude = Quaternion.CreateFromYawPitchRoll(0f, -_pitch, -_bank);
            Vector3 acceleration = (new Vector3(x, y, z) - velocity) / seconds + Gravity * Vector3.UnitY;
            return new ArcadeFlightForces(acceleration, attitude);
        }

        public GlideState ReadState(Vector3 position, Vector3 velocity)
        {
            Quaternion pose = Quaternion.CreateFromYawPitchRoll(0f, -_pitch, -_bank);
            return new GlideState(position, velocity, Vector3.Transform(Vector3.UnitZ, pose),
                Vector3.Transform(Vector3.UnitY, pose), _bank, velocity.Z, _wingFold, _pressure);
        }

        private static float Shape(float value)
        {
            return value * (0.62f + 0.38f * MathF.Abs(value));
        }

        private static float Smooth(float value, float target, float rate, float seconds)
        {
            return target + (value - target) * MathF.Exp(-rate * seconds);
        }
    }
}
