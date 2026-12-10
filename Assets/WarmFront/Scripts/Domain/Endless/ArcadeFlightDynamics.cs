using System;
using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public class ArcadeFlightDynamics
    {
        public const float LaunchSpeed = 38f;

        private const float Gravity = 9.81f;
        private const float TrimPitch = -0.051f;
        private const float BankLimit = 1.12f;
        private const float ClimbLimit = 0.63f;
        private const float DiveLimit = 0.88f;
        private const float SpinEntryStall = 0.74f;
        private const float RecoveryStall = 0.42f;
        private const float AssistedRecoverySeconds = 4f;
        private const float MinimumDirectionLength = 0.001f;

        private readonly GlideTuning _tuning;
        private readonly float _inertia;
        private readonly float _baseStallSpeed;
        private readonly float _liftPerMass;

        private Vector3 _movingAir;
        private float _wingFold;
        private float _stall;
        private float _spinDirection = 1f;
        private float _spinBreakTime;
        private float _recoveryTime;
        private bool _isSpinning;

        public ArcadeFlightDynamics(GlideTuning tuning)
        {
            _tuning = tuning;
            FlightModifiers modifiers = tuning.Modifiers;
            _inertia = MathF.Sqrt(modifiers.Mass) * modifiers.Inertia;
            _baseStallSpeed = 19f * MathF.Sqrt(modifiers.Mass / modifiers.Lift) * modifiers.Stall;
            _liftPerMass = modifiers.Lift / modifiers.Mass;
        }

        public static Quaternion ReadLaunchRotation()
        {
            return Quaternion.CreateFromAxisAngle(Vector3.UnitX, -TrimPitch);
        }

        public static Vector3 ReadLaunchVelocity()
        {
            return Vector3.Transform(Vector3.UnitZ, ReadLaunchRotation()) * LaunchSpeed;
        }

        public ArcadeFlightForces Evaluate(GlideInput input, Vector3 velocity, Quaternion rotation,
            Vector3 angularVelocity, Vector3 wind, float thermal, float seconds)
        {
            if (float.IsFinite(seconds) == false || seconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            input = ApplyRecoveryAssist(input, seconds);
            UpdateWingFold(input.IsFolded, seconds);

            Vector3 forward = Vector3.Transform(Vector3.UnitZ, rotation);
            Vector3 up = Vector3.Transform(Vector3.UnitY, rotation);
            float pitch = ReadPitch(forward);
            float bank = ReadBank(forward, up);
            thermal = Math.Clamp(thermal, 0f, 1f);
            _movingAir = wind + thermal * 11f * Vector3.UnitY;
            Vector3 airVelocity = velocity - _movingAir;
            float speed = airVelocity.Length();
            Vector3 travel = NormalizeOr(airVelocity, forward);
            Vector3 horizontalTravel = NormalizeOr(new Vector3(travel.X, 0f, travel.Z), Vector3.UnitZ);
            float pitchOfTravel = ReadPitch(travel);
            float angleOfAttack = pitch - pitchOfTravel;
            float stallSpeed = _baseStallSpeed + _wingFold * (6f - _tuning.WingLevel * 0.7f);
            UpdateStall(input, speed, stallSpeed, angleOfAttack, pitch, bank, seconds);

            float turnRate = EvaluateTurnRate(bank, speed, stallSpeed);
            float heading = MathF.Atan2(horizontalTravel.X, horizontalTravel.Z);
            Vector3 liftAcceleration = EvaluateLift(travel, pitchOfTravel, angleOfAttack, speed, stallSpeed, thermal);
            Vector3 dragAcceleration = EvaluateDrag(travel, angleOfAttack, speed);
            Vector3 lateralAcceleration = EvaluateLateralAcceleration(horizontalTravel, wind, airVelocity, turnRate);
            Vector3 torque = EvaluateTorque(input, heading, turnRate, rotation, angularVelocity, seconds);
            return new ArcadeFlightForces(liftAcceleration + dragAcceleration + lateralAcceleration, torque);
        }

        public GlideState ReadState(Vector3 position, Vector3 velocity, Quaternion rotation)
        {
            Vector3 forward = Vector3.Transform(Vector3.UnitZ, rotation);
            Vector3 up = Vector3.Transform(Vector3.UnitY, rotation);
            return new GlideState(position, velocity, forward, up,
                ReadBank(forward, up), (velocity - _movingAir).Length(),
                _stall, _wingFold, _isSpinning, _recoveryTime > 0f);
        }

        public bool TryRecover()
        {
            if (_recoveryTime > 0f || (_isSpinning == false && _stall < RecoveryStall))
            {
                return false;
            }

            _recoveryTime = AssistedRecoverySeconds;
            return true;
        }

        private static Vector3 NormalizeOr(Vector3 value, Vector3 fallback)
        {
            if (value.LengthSquared() < MinimumDirectionLength * MinimumDirectionLength)
            {
                return fallback;
            }

            return Vector3.Normalize(value);
        }

        private static float ReadPitch(Vector3 forward)
        {
            return MathF.Asin(Math.Clamp(forward.Y, -1f, 1f));
        }

        private static float ReadBank(Vector3 forward, Vector3 up)
        {
            Vector3 levelRight = NormalizeOr(Vector3.Cross(Vector3.UnitY, forward), Vector3.UnitX);
            Vector3 levelUp = Vector3.Cross(forward, levelRight);
            return MathF.Atan2(Vector3.Dot(up, levelRight), Vector3.Dot(up, levelUp));
        }

        private static float SmoothStep(float minimum, float maximum, float value)
        {
            float fraction = Math.Clamp((value - minimum) / (maximum - minimum), 0f, 1f);
            return fraction * fraction * (3f - 2f * fraction);
        }

        private static float Approach(float current, float target, float response, float seconds)
        {
            return target + (current - target) * MathF.Exp(-response * seconds);
        }

        private static Vector3 ClampMagnitude(Vector3 value, float maximum)
        {
            if (value.LengthSquared() <= maximum * maximum)
            {
                return value;
            }

            return Vector3.Normalize(value) * maximum;
        }

        private GlideInput ApplyRecoveryAssist(GlideInput input, float seconds)
        {
            if (_recoveryTime <= 0f)
            {
                return input;
            }

            _recoveryTime = Math.Max(0f, _recoveryTime - seconds);
            return new GlideInput(0f, -0.84f, false);
        }

        private void UpdateWingFold(bool isFolded, float seconds)
        {
            float target = 0f;
            if (isFolded)
            {
                target = 1f;
            }

            float hingeRate = (6.2f + _tuning.WingLevel * 0.55f) * _tuning.Modifiers.Fold;
            _wingFold = Approach(_wingFold, target, hingeRate, seconds);
        }

        private void UpdateStall(GlideInput input, float speed, float stallSpeed, float attack,
            float pitch, float bank, float seconds)
        {
            const float OpenWingSeparationLimit = 0.32f;
            const float FoldedWingSeparationLimit = 0.87f;

            float lowSpeed = 1f - SmoothStep(stallSpeed - 3f, stallSpeed + 7f, speed);
            float separation = SmoothStep(0.27f, 0.64f, attack);
            float separationLimit = OpenWingSeparationLimit +
                (FoldedWingSeparationLimit - OpenWingSeparationLimit) * _wingFold;
            float separationWarning = separation * (separationLimit + lowSpeed * (1f - separationLimit));
            float warning = Math.Max(lowSpeed, separationWarning);
            if (_isSpinning)
            {
                warning = Math.Max(warning, 0.85f);
            }

            _stall = Approach(_stall, warning, 4.8f, seconds);
            if (_isSpinning == false && _stall > SpinEntryStall && input.Pitch >= -0.24f)
            {
                _spinDirection = 1f;
                if (bank < -0.06f || input.Bank < -0.06f)
                {
                    _spinDirection = -1f;
                }

                _isSpinning = true;
            }

            if (_isSpinning == false)
            {
                if (_recoveryTime > 0f && speed > stallSpeed + 6f && _stall < 0.18f)
                {
                    _recoveryTime = 0f;
                }

                return;
            }

            if (input.Pitch < -0.35f && MathF.Abs(input.Bank) < 0.42f && _wingFold < 0.2f &&
                speed > stallSpeed + 5.5f && pitch < -0.35f)
            {
                _spinBreakTime += seconds;
            }
            else
            {
                _spinBreakTime = 0f;
            }

            if (_spinBreakTime >= 0.35f)
            {
                _isSpinning = false;
                _spinBreakTime = 0f;
                _stall = Math.Min(0.38f, _stall);
            }
        }

        private float EvaluateTurnRate(float bank, float speed, float stallSpeed)
        {
            if (_isSpinning)
            {
                return 0.38f * _spinDirection;
            }

            float authority = SmoothStep(stallSpeed - 5f, stallSpeed + 4f, speed);
            FlightModifiers modifiers = _tuning.Modifiers;
            float steering = modifiers.Yaw * (1f + _tuning.ControlLevel * 0.1f);
            return 1.08f * MathF.Sin(bank) / MathF.Sin(BankLimit)
                * authority * (1f - _wingFold * 0.30f) * steering;
        }

        private Vector3 EvaluateLift(Vector3 travel, float pitchOfTravel, float attack, float speed,
            float stallSpeed, float thermal)
        {
            Vector3 liftDirection = NormalizeOr(Vector3.UnitY - Vector3.Dot(Vector3.UnitY, travel) * travel,
                Vector3.Zero);
            float dynamicPressure = SmoothStep(0f, stallSpeed + 3f, speed);
            float effectiveLift = (1f - _wingFold * 0.47f) * (1f - _stall * 0.46f) * dynamicPressure;
            float lift = Gravity * MathF.Cos(pitchOfTravel) + 35f * Math.Clamp(attack, -0.55f, 0.47f);
            float liftUpgrade = 1f + _tuning.GlideLevel * 0.055f;
            float risingAir = thermal * 4.8f * (1f - _wingFold * 0.73f);
            if (_isSpinning)
            {
                effectiveLift *= 0.18f;
            }

            return (liftDirection * (lift * effectiveLift * liftUpgrade) + Vector3.UnitY * risingAir)
                * _liftPerMass;
        }

        private Vector3 EvaluateDrag(Vector3 travel, float attack, float speed)
        {
            FlightModifiers modifiers = _tuning.Modifiers;
            float highSpeedDrag = SmoothStep(38f, 53f, speed) * 0.00082f;
            float profile = (0.00038f + highSpeedDrag) * (1f - _wingFold * 0.60f);
            profile *= modifiers.Drag * (1f + (modifiers.FoldedDrag - 1f) * _wingFold);
            float induced = MathF.Min(0.5f, MathF.Abs(attack)) * speed * 0.12f;
            float stallDrag = speed * _stall * 0.043f;
            float excessSpeed = Math.Max(0f, speed - 73f);
            float braking = profile * speed * speed + induced + stallDrag + excessSpeed * 2.1f;
            return -travel * (braking / modifiers.Mass);
        }

        private Vector3 EvaluateLateralAcceleration(Vector3 horizontalTravel, Vector3 wind, Vector3 airVelocity,
            float turnRate)
        {
            Vector3 travelRight = Vector3.Cross(Vector3.UnitY, horizontalTravel);
            float horizontalSpeed = new Vector2(airVelocity.X, airVelocity.Z).Length();
            float crosswind = Vector3.Dot(wind, travelRight) * (0.48f - _wingFold * 0.18f) / _tuning.Modifiers.Mass;
            return travelRight * (horizontalSpeed * turnRate + crosswind);
        }

        private Vector3 EvaluateTorque(GlideInput input, float heading, float turnRate, Quaternion rotation,
            Vector3 angularVelocity, float seconds)
        {
            FlightModifiers modifiers = _tuning.Modifiers;
            float bankAuthority = Math.Clamp(modifiers.Roll * (1f + _tuning.ControlLevel * 0.09f), 0.55f, 1.26f);
            float targetBank = input.Bank * BankLimit * bankAuthority * (1f - _wingFold * 0.30f);
            float pitchLimit = ClimbLimit;
            if (input.Pitch < 0f)
            {
                pitchLimit = DiveLimit;
            }

            float pitchAuthority = Math.Clamp(modifiers.Pitch * (1f + _tuning.ControlLevel * 0.045f), 0.67f, 1.22f);
            float foldedDive = MathF.Min(0f, input.Pitch) * _wingFold * 0.14f;
            float targetPitch = TrimPitch + input.Pitch * pitchLimit * pitchAuthority + foldedDive;
            float yawRate = turnRate;
            if (_isSpinning)
            {
                targetBank = _spinDirection * 0.98f;
                targetPitch = -0.62f;
                yawRate = _spinDirection * 1.75f;
                if (input.Pitch < -0.35f && MathF.Abs(input.Bank) < 0.42f)
                {
                    targetBank *= 0.24f;
                    yawRate *= 0.32f;
                    targetPitch = -0.85f;
                }
            }

            float targetHeading = heading + turnRate * 0.035f;
            if (_isSpinning)
            {
                Vector3 forward = Vector3.Transform(Vector3.UnitZ, rotation);
                targetHeading = MathF.Atan2(forward.X, forward.Z) + yawRate * seconds;
            }

            Quaternion target = Quaternion.CreateFromYawPitchRoll(targetHeading, -targetPitch, -targetBank);
            Quaternion error = Quaternion.Normalize(target * Quaternion.Conjugate(rotation));
            if (error.W < 0f)
            {
                error = Quaternion.Negate(error);
            }

            Vector3 axis = new Vector3(error.X, error.Y, error.Z);
            float halfSine = axis.Length();
            Vector3 desiredRate = yawRate * Vector3.UnitY;
            if (halfSine > MinimumDirectionLength)
            {
                float angle = 2f * MathF.Atan2(halfSine, error.W);
                float rate = angle * (10.4f / _inertia) / halfSine;
                desiredRate += axis * rate;
            }

            desiredRate = ClampMagnitude(desiredRate, 5f);
            float torqueLimit = 53f / (_inertia * _inertia);
            return ClampMagnitude((desiredRate - angularVelocity) * (22f / _inertia), torqueLimit);
        }
    }
}
