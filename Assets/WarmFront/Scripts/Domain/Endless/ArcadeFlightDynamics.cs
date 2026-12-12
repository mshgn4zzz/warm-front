using System;
using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public class ArcadeFlightDynamics
    {
        public const float LaunchSpeed = 40f;
        public const float MinimumSpeed = 28f;
        public const float CorridorHalfWidth = 232f;
        public const float Ceiling = 182f;

        private const float Gravity = 9.81f;
        private const float MaximumBank = 0.76f;
        private const float EdgeBlendWidth = 38f;
        private const float MinimumSink = 2.4f;
        private const float BoostSpeed = 21f;
        private const float SteeringLoss = 0.29f;
        private const float ResponseLoss = 0.42f;

        private readonly GlideTuning _tuning;
        private readonly float _handling;
        private readonly float _lift;
        private FlightPressure _pressure;
        private float _bank;
        private float _pitch;
        private float _wingFold;

        public ArcadeFlightDynamics(GlideTuning tuning)
        {
            _tuning = tuning;
            FlightModifiers parts = tuning.Modifiers;
            _handling = (1f + tuning.ControlLevel * 0.07f) / (MathF.Sqrt(parts.Mass) * parts.Inertia);
            _lift = MathF.Sqrt(parts.Lift / parts.Mass);
        }

        public static Vector3 ReadLaunchVelocity()
        {
            return new Vector3(0f, -MinimumSink, LaunchSpeed);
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
            float sideways = Math.Clamp(velocity.Z * 0.77f, 24f, 40f) * MathF.Sqrt(parts.Lateral);
            sideways *= 1f - 0.18f * _wingFold;
            float targetX = stick * (sideways + MathF.Sign(stick) * wind.X * 0.35f);
            float targetY = VerticalSpeed(pitch, thermal, position.Y) + wind.Y;
            float drivePitch = Math.Min(command, pitch);
            float targetZ = ForwardSpeed(drivePitch, wind.Z, boost);

            float x = Smooth(velocity.X, targetX, rollRate, seconds);
            float y = Smooth(velocity.Y, targetY, pitchRate, seconds);
            float z = Smooth(velocity.Z, targetZ, (0.98f + 1.4f * boost) / parts.Mass, seconds);
            x = Math.Clamp(x, Math.Min(0f, -CorridorHalfWidth - position.X) / seconds,
                Math.Max(0f, CorridorHalfWidth - position.X) / seconds);
            z = Math.Max(MinimumSpeed, z);

            _bank = Smooth(_bank, MaximumBank * stick, rollRate, seconds);
            _pitch = Smooth(_pitch, MathF.Atan2(targetY, z) * 0.79f, pitchRate, seconds);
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

        private float VerticalSpeed(float pitch, float thermal, float altitude)
        {
            float sink = (MinimumSink + _wingFold * (6f - _tuning.WingLevel * 0.65f)) / (_lift * _lift);
            float climb = pitch * 27f;
            if (pitch > 0f)
            {
                climb = pitch * 22f * _lift * (1f - 0.36f * _wingFold);
            }

            float air = Math.Clamp(thermal, 0f, 1f) * 14f * _lift * (1f - 0.86f * _wingFold);
            float speed = climb + air - sink + 0.26f * _tuning.GlideLevel;
            return Math.Min(speed, Math.Max(-16f, (Ceiling - altitude) * 1.65f));
        }

        private float ForwardSpeed(float pitch, float wind, float boost)
        {
            FlightModifiers parts = _tuning.Modifiers;
            float speed = LaunchSpeed + wind + _tuning.GlideLevel;
            speed += 12f * _wingFold / parts.FoldedDrag + BoostSpeed * boost;
            speed += Math.Max(0f, -pitch) * 19f - Math.Max(0f, pitch) * 11f;
            return Math.Clamp(speed / MathF.Sqrt(parts.Drag), MinimumSpeed, 76f);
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
