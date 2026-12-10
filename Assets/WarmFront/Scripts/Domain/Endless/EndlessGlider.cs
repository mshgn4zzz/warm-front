using System;
using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public class EndlessGlider
    {
        public const float LaunchSpeed = 31f;

        private const float TrimPitch = -0.046f;
        private const float MaximumSlice = 1f / 120f;
        private const float MaximumElapsed = 1f;
        private const float NoseUpLimit = 0.88f;
        private const float DiveLimit = 0.91f;
        private const float BankLimit = 1.10f;
        private const float ThermalVerticalSpeed = 12f;
        private const float StallSpeed = 17.4f;
        private const float FoldedStallPenalty = 5.2f;
        private const float SpinEntryWarning = 0.73f;
        private const float RecoveryWarning = 0.42f;
        private const float RecoveryInputPitch = -0.35f;
        private const float SpinBreakSeconds = 0.45f;
        private const float RecoveryLimit = 4.5f;
        private const float Revolution = MathF.PI * 2f;

        private readonly GlideTuning _tuning;
        private readonly float _angularInertia;
        private readonly float _stallSpeedFactor;

        private Vector3 _position;
        private Vector3 _velocity;
        private float _heading;
        private float _pitch = TrimPitch;
        private float _bank;
        private float _yawRate;
        private float _pitchRate;
        private float _bankRate;
        private float _wingFold;
        private float _stall;
        private float _spinDirection = 1f;
        private float _spinBreakTime;
        private float _recoveryTime;
        private bool _isSpinning;

        public EndlessGlider(Vector3 spawn, GlideTuning tuning)
        {
            CheckFinite(spawn, nameof(spawn));
            _tuning = tuning;
            FlightModifiers modifiers = tuning.Modifiers;
            _angularInertia = MathF.Sqrt(modifiers.Mass) * modifiers.Inertia;
            _stallSpeedFactor = MathF.Sqrt(modifiers.Mass / modifiers.Lift) * modifiers.Stall;
            _position = spawn;
            _velocity = new Vector3(0f, -1.35f, LaunchSpeed);
            State = ReadState(_velocity.Length());
        }

        public GlideState State { get; private set; }

        public bool TryRecover()
        {
            if (_recoveryTime > 0f || (_isSpinning == false && _stall < RecoveryWarning))
            {
                return false;
            }

            _recoveryTime = RecoveryLimit;
            State = ReadState(State.Speed);
            return true;
        }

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

        private static void RespondToStick(ref float angle, ref float rate, float target, float response,
            float seconds)
        {
            float error = angle - target;
            float momentum = rate + response * error;
            float damping = MathF.Exp(-response * seconds);
            angle = target + (error + momentum * seconds) * damping;
            rate = (rate - response * momentum * seconds) * damping;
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
            bool isAssisted = _recoveryTime > 0f;
            if (isAssisted)
            {
                input = new GlideInput(0f, -0.70f, false);
                _recoveryTime = Math.Max(0f, _recoveryTime - seconds);
            }

            float foldTarget = 0f;
            if (input.IsFolded)
            {
                foldTarget = 1f;
            }

            float hingeRate = (5.2f + 0.55f * _tuning.WingLevel) * _tuning.Modifiers.Fold;
            _wingFold = Approach(_wingFold, foldTarget, hingeRate, seconds);
            Vector3 airVelocity = _velocity - movingAir;
            float airspeed = airVelocity.Length();
            bool isRecoveringSpin = UpdateAttitude(input, airspeed, seconds);
            UpdateStall(input, airVelocity, airspeed, isRecoveringSpin, seconds);

            Vector3 acceleration = GliderAerodynamics.CalculateAcceleration(airVelocity, ReadForward(), ReadRight(),
                _bank, _pitch, _wingFold, _stall, _tuning);
            Vector3 nextVelocity = _velocity + acceleration * seconds;
            Vector3 nextAirVelocity = nextVelocity - movingAir;
            UpdateHeading(airVelocity, nextAirVelocity, isRecoveringSpin, seconds);
            _position += 0.5f * (_velocity + nextVelocity) * seconds;
            _velocity = nextVelocity;

            if (isAssisted && _isSpinning == false && _stall < 0.23f && _wingFold < 0.1f
                && airspeed > ReadStallSpeed() + 6f && _pitch < -0.25f)
            {
                _recoveryTime = 0f;
            }
        }

        private bool UpdateAttitude(GlideInput input, float airspeed, float seconds)
        {
            bool isRecoveringSpin = _isSpinning && input.IsFolded == false && input.Pitch < RecoveryInputPitch
                && Math.Abs(input.Bank) < 0.25f;
            if (_isSpinning)
            {
                float bankTarget = _spinDirection * 1.18f;
                if (isRecoveringSpin)
                {
                    bankTarget = _spinDirection * 0.16f;
                }

                RespondToStick(ref _bank, ref _bankRate, bankTarget, 5f / _angularInertia, seconds);
                RespondToStick(ref _pitch, ref _pitchRate, -0.87f, 4.4f / _angularInertia, seconds);
                return isRecoveringSpin;
            }

            float targetBank = input.Bank * BankLimit * (1f - 0.27f * _wingFold);
            float targetPitch = TrimPitch + input.Pitch * NoseUpLimit;
            if (input.Pitch < 0f)
            {
                targetPitch = TrimPitch + input.Pitch * DiveLimit;
            }

            targetPitch -= 0.08f * _wingFold;
            float authority = 0.53f + 0.47f * EvaluateSmoothStep(13f, 29f, airspeed);
            float rollResponse = (7.5f + 1.1f * _tuning.ControlLevel) * authority * _tuning.Modifiers.Roll;
            float pitchResponse = (4.4f + 0.51f * _tuning.ControlLevel) * authority * _tuning.Modifiers.Pitch;
            RespondToStick(ref _bank, ref _bankRate, targetBank, rollResponse / _angularInertia, seconds);
            RespondToStick(ref _pitch, ref _pitchRate, targetPitch, pitchResponse / _angularInertia, seconds);
            return false;
        }

        private void UpdateHeading(Vector3 airVelocity, Vector3 nextAirVelocity, bool isRecoveringSpin, float seconds)
        {
            float targetYaw = 0f;
            float yawAuthority = _tuning.Modifiers.Yaw;
            const float MinimumHorizontalSpeedSquared = 4f;
            float horizontalSpeedSquared = nextAirVelocity.X * nextAirVelocity.X
                + nextAirVelocity.Z * nextAirVelocity.Z;
            if (_isSpinning)
            {
                targetYaw = 1.55f * _spinDirection;
                if (isRecoveringSpin)
                {
                    targetYaw = 0.30f * _spinDirection;
                }
            }
            else if (horizontalSpeedSquared > MinimumHorizontalSpeedSquared)
            {
                float travel = MathF.Atan2(nextAirVelocity.X, nextAirVelocity.Z);
                float courseError = MathF.IEEERemainder(travel - _heading, Revolution);
                float cross = nextAirVelocity.X * airVelocity.Z - nextAirVelocity.Z * airVelocity.X;
                float courseRate = cross / (horizontalSpeedSquared * seconds);
                targetYaw = courseRate + 2.45f * yawAuthority * courseError;
                targetYaw = Math.Clamp(targetYaw, -1.5f, 1.5f);
            }

            _yawRate = Approach(_yawRate, targetYaw, 5.2f * yawAuthority / _angularInertia, seconds);
            _heading = MathF.IEEERemainder(_heading + _yawRate * seconds, Revolution);
        }

        private void UpdateStall(GlideInput input, Vector3 airVelocity, float speed, bool isRecoveringSpin,
            float seconds)
        {
            float stallSpeed = ReadStallSpeed();
            if (_isSpinning)
            {
                RecoverSpin(speed, stallSpeed, isRecoveringSpin, seconds);
                return;
            }

            float airPitch = 0f;
            if (speed > 0.05f)
            {
                airPitch = MathF.Asin(Math.Clamp(airVelocity.Y / speed, -1f, 1f));
            }

            float attack = _pitch - airPitch;
            float lowSpeed = 1f - EvaluateSmoothStep(stallSpeed - 1f, stallSpeed + 7f, speed);
            float flowSeparation = 0.57f * EvaluateSmoothStep(0.28f, 0.65f, attack)
                + 0.38f * EvaluateSmoothStep(0.60f, 0.88f, attack);
            float warning = Math.Max(lowSpeed, flowSeparation);
            _stall = Approach(_stall, warning, 4.4f, seconds);
            bool isLoaded = attack > 0.09f && (input.Pitch > 0.25f || Math.Abs(_bank) > 0.43f);
            bool isSeparated = attack > 0.73f && speed <= stallSpeed + 5.5f;
            bool isBelowStallSpeed = speed <= stallSpeed + 1.4f;
            if (_stall > SpinEntryWarning && isLoaded && (isSeparated || isBelowStallSpeed))
            {
                _isSpinning = true;
                _spinBreakTime = 0f;
                _spinDirection = 1f;
                if (_bank < -0.015f)
                {
                    _spinDirection = -1f;
                }
            }
        }

        private float ReadStallSpeed()
        {
            float load = 1f + 0.31f * (1f - MathF.Cos(_bank));
            return (StallSpeed + FoldedStallPenalty * _wingFold - 0.72f * _tuning.WingLevel)
                * _stallSpeedFactor * load;
        }

        private void RecoverSpin(float speed, float stallSpeed, bool isRecoveringSpin, float seconds)
        {
            float targetStall = 1f;
            if (isRecoveringSpin && _wingFold < 0.22f && speed > stallSpeed + 3.7f && _pitch < -0.40f)
            {
                _spinBreakTime += seconds;
                targetStall = 0.48f;
            }
            else
            {
                _spinBreakTime = 0f;
            }

            _stall = Approach(_stall, targetStall, 4.8f, seconds);
            if (_spinBreakTime >= SpinBreakSeconds)
            {
                _isSpinning = false;
            }
        }

        private GlideState ReadState(float airspeed)
        {
            Vector3 forward = ReadForward();
            Vector3 right = ReadRight();
            Vector3 up = Vector3.Cross(forward, right) * MathF.Cos(_bank) + right * MathF.Sin(_bank);
            return new GlideState(_position, _velocity, forward, up, _bank, airspeed, _stall, _wingFold, _isSpinning,
                _recoveryTime > 0f);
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
