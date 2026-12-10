using System;
using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public class EndlessGlider
    {
        public const float LaunchSpeed = 31f;

        private const float TrimPitch = -0.035f;
        private const float MaximumSlice = 1f / 120f;
        private const float MaximumElapsed = 1f;
        private const float NoseUpLimit = 0.88f;
        private const float DiveLimit = 0.89f;
        private const float BankLimit = 1.10f;
        private const float RecoverySeconds = 0.56f;
        private const float ThermalVerticalSpeed = 12f;
        private const float StallSpeed = 17.4f;
        private const float FoldedStallPenalty = 5.2f;
        private const float SpinEntryWarning = 0.73f;
        private const float RecoveryInputPitch = -0.35f;
        private const float Revolution = MathF.PI * 2f;

        private readonly GlideTuning _tuning;
        private readonly float _inertia;
        private readonly float _stallSpeedFactor;

        private Vector3 _position;
        private Vector3 _velocity;
        private float _heading;
        private float _pitch = TrimPitch;
        private float _bank;
        private float _wingFold;
        private float _stall;
        private float _spinDirection = 1f;
        private float _recovery;
        private bool _isSpinning;

        public EndlessGlider(Vector3 spawn, GlideTuning tuning)
        {
            CheckFinite(spawn, nameof(spawn));
            _tuning = tuning;
            _inertia = MathF.Sqrt(tuning.Modifiers.Mass);
            _stallSpeedFactor = MathF.Sqrt(tuning.Modifiers.Mass / tuning.Modifiers.Lift);
            _position = spawn;
            _velocity = new Vector3(0f, -1f, LaunchSpeed);
            State = ReadState(_velocity.Length());
        }

        public GlideState State { get; private set; }

        public GlideState Step(GlideInput input, Vector3 wind, float lift, float seconds)
        {
            if (float.IsFinite(seconds) == false || seconds <= 0f || seconds > MaximumElapsed)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            if (float.IsFinite(lift) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(lift));
            }

            CheckFinite(wind, nameof(wind));
            Vector3 movingAir = wind + Vector3.UnitY * (ThermalVerticalSpeed * Math.Clamp(lift, 0f, 1f));
            int slices = Math.Max(1, (int)Math.Ceiling(seconds / MaximumSlice));
            float delta = seconds / slices;
            for (int slice = 0; slice < slices; slice++)
            {
                Integrate(input, movingAir, delta);
            }

            State = ReadState((_velocity - movingAir).Length());
            return State;
        }

        private static float EvaluateSmoothStep(float minimum, float maximum, float value)
        {
            float fraction = Math.Clamp((value - minimum) / (maximum - minimum), 0f, 1f);
            return fraction * fraction * (3f - 2f * fraction);
        }

        private static float Approach(float current, float target, float response, float seconds)
        {
            return target + (current - target) * MathF.Exp(-response * seconds);
        }

        private static void CheckFinite(Vector3 value, string parameter)
        {
            if (float.IsFinite(value.X) == false
                || float.IsFinite(value.Y) == false
                || float.IsFinite(value.Z) == false)
            {
                throw new ArgumentOutOfRangeException(parameter);
            }
        }

        private void Integrate(GlideInput input, Vector3 movingAir, float seconds)
        {
            float foldTarget = 0f;
            if (input.IsFolded)
            {
                foldTarget = 1f;
            }

            float hingeRate = (5.2f + 0.55f * _tuning.WingLevel) * _tuning.Modifiers.Fold;
            _wingFold = Approach(_wingFold, foldTarget, hingeRate, seconds);
            Vector3 airVelocity = _velocity - movingAir;
            float airspeed = airVelocity.Length();
            UpdateAttitude(input, airspeed, seconds);
            UpdateStall(input, airVelocity, airspeed, seconds);
            Vector3 forward = ReadForward();
            Vector3 right = ReadRight();
            Vector3 acceleration = GliderAerodynamics.CalculateAcceleration(airVelocity, forward, right,
                _bank, _pitch, _wingFold, _stall, _tuning);
            Vector3 nextVelocity = _velocity + acceleration * seconds;
            _position += 0.5f * (_velocity + nextVelocity) * seconds;
            _velocity = nextVelocity;
        }

        private void UpdateAttitude(GlideInput input, float airspeed, float seconds)
        {
            if (_isSpinning)
            {
                float spinRate = 1.58f;
                if (input.Pitch < RecoveryInputPitch && input.IsFolded == false)
                {
                    spinRate = 1.12f;
                }

                _heading = MathF.IEEERemainder(_heading + _spinDirection * spinRate * seconds, Revolution);
                _pitch = Approach(_pitch, -0.94f, 2.8f, seconds);
                _bank = Approach(_bank, _spinDirection * 1.42f, 3f, seconds);
                return;
            }

            float bankTarget = input.Bank * BankLimit * (1f - 0.24f * _wingFold);
            float pitchTarget = TrimPitch + input.Pitch * NoseUpLimit;
            if (input.Pitch < 0f)
            {
                pitchTarget = TrimPitch + input.Pitch * DiveLimit;
            }

            pitchTarget -= 0.10f * _wingFold;
            float authority = 0.66f + 0.34f * EvaluateSmoothStep(16f, 29f, airspeed);
            float rollRate = (3.4f + 0.51f * _tuning.ControlLevel) * authority * _tuning.Modifiers.Roll / _inertia;
            float pitchRate = (1.35f + 0.18f * _tuning.ControlLevel) * authority * _tuning.Modifiers.Pitch / _inertia;
            _bank = Approach(_bank, bankTarget, rollRate, seconds);
            _pitch = Approach(_pitch, pitchTarget, pitchRate, seconds);

            float turn = GliderAerodynamics.Gravity * MathF.Tan(_bank) / Math.Max(airspeed, 14f);
            turn *= (1f - 0.62f * _stall) * (1f - 0.41f * _wingFold);
            _heading = MathF.IEEERemainder(_heading + turn * seconds, Revolution);
        }

        private void UpdateStall(GlideInput input, Vector3 airVelocity, float speed, float seconds)
        {
            float stallSpeed = (StallSpeed + FoldedStallPenalty * _wingFold - 0.72f * _tuning.WingLevel)
                * _stallSpeedFactor;
            if (_isSpinning)
            {
                RecoverSpin(input, speed, stallSpeed, seconds);
                return;
            }

            float airPitch = 0f;
            if (speed > 0.05f)
            {
                airPitch = MathF.Asin(Math.Clamp(airVelocity.Y / speed, -1f, 1f));
            }

            float attack = _pitch - airPitch;
            float lowSpeed = 1f - EvaluateSmoothStep(stallSpeed - 1f, stallSpeed + 7f, speed);
            float flowSeparation = 0.61f * EvaluateSmoothStep(0.31f, 0.73f, attack);
            float warning = Math.Max(lowSpeed, flowSeparation);
            _stall = Approach(_stall, warning, 4.4f, seconds);
            bool isLoaded = attack > 0.07f && (input.Pitch > 0.25f || Math.Abs(_bank) > 0.43f);
            if (_stall > SpinEntryWarning && speed <= stallSpeed + 1.4f && isLoaded)
            {
                _isSpinning = true;
                _recovery = 0f;
                _spinDirection = 1f;
                if (_bank < -0.015f)
                {
                    _spinDirection = -1f;
                }
            }
        }

        private void RecoverSpin(GlideInput input, float speed, float stallSpeed, float seconds)
        {
            _stall = Approach(_stall, 1f, 5f, seconds);
            bool isRecovering = input.IsFolded == false && _wingFold < 0.25f && input.Pitch < RecoveryInputPitch;
            if (isRecovering && speed > stallSpeed + 4f && _pitch < -0.40f)
            {
                _recovery += seconds;
            }
            else
            {
                _recovery = 0f;
            }

            if (_recovery >= RecoverySeconds)
            {
                _isSpinning = false;
                _bank *= 0.7f;
                _stall = 0.44f;
            }
        }

        private GlideState ReadState(float airspeed)
        {
            Vector3 forward = ReadForward();
            Vector3 right = ReadRight();
            Vector3 up = Vector3.Cross(forward, right) * MathF.Cos(_bank) + right * MathF.Sin(_bank);
            return new GlideState(_position, _velocity, forward, up, _bank, airspeed, _stall, _wingFold, _isSpinning);
        }

        private Vector3 ReadForward()
        {
            float level = MathF.Cos(_pitch);
            return new Vector3(MathF.Sin(_heading) * level, MathF.Sin(_pitch), MathF.Cos(_heading) * level);
        }

        private Vector3 ReadRight()
        {
            return new Vector3(MathF.Cos(_heading), 0f, -MathF.Sin(_heading));
        }
    }
}
