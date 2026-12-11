using System;
using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public class ArcadeFlightDynamics
    {
        public const float LaunchSpeed = 38f;
        public const float CorridorHalfWidth = 320f;
        public const float MaximumCourseAngle = 0.66f;

        private const float CorridorAssistStart = 210f;
        private const float CorridorReturnAngle = 0.20f;
        private const float MaximumCourseRate = 0.60f;
        private const float Gravity = 9.81f;
        private const float TrimPitch = -0.051f;
        private const float MaximumBank = 0.72f;
        private const float MaximumHeading = 1.02f;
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
        private float _steeringInput;
        private float _pitchInput;
        private float _wingFold;
        private float _stall;
        private float _spinDirection = 1f;
        private float _spinPhase;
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
            Vector3 angularVelocity, Vector3 wind, float thermal, float seconds, float lateralPosition)
        {
            if (float.IsFinite(seconds) == false || seconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            if (float.IsFinite(lateralPosition) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(lateralPosition));
            }

            input = ApplyRecoveryAssist(input, seconds);
            _steeringInput = Approach(_steeringInput, input.Bank, 6f, seconds);
            _pitchInput = Approach(_pitchInput, input.Pitch, 11f, seconds);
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
            float pitchOfTravel = ReadPitch(travel);
            float angleOfAttack = pitch - pitchOfTravel;
            float stallSpeed = _baseStallSpeed + _wingFold * (6f - _tuning.WingLevel * 0.7f);
            UpdateStall(input, speed, stallSpeed, angleOfAttack, pitch, bank, seconds);

            float course = MathF.Atan2(velocity.X, velocity.Z);
            float horizontalSpeed = new Vector2(velocity.X, velocity.Z).Length();
            float targetCourse = EvaluateTargetCourse(wind.X, horizontalSpeed, lateralPosition);
            float turnRate = EvaluateCourseRate(course, targetCourse, speed, stallSpeed);
            Vector3 liftAcceleration = EvaluateLift(travel, pitchOfTravel, angleOfAttack, speed, stallSpeed, thermal);
            Vector3 dragAcceleration = EvaluateDrag(travel, angleOfAttack, speed);
            Vector3 lateralAcceleration = new Vector3(velocity.Z, 0f, -velocity.X) * turnRate;
            Vector3 torque = EvaluateTorque(input, course, targetCourse, turnRate, rotation, angularVelocity);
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
                _spinPhase = 0f;
            }

            if (_isSpinning == false)
            {
                if (_recoveryTime > 0f && speed > stallSpeed + 6f && _stall < 0.18f)
                {
                    _recoveryTime = 0f;
                }

                return;
            }

            _spinPhase = MathF.IEEERemainder(_spinPhase + 4.2f * seconds, 2f * MathF.PI);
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

        private float EvaluateTargetCourse(float crosswind, float horizontalSpeed, float lateralPosition)
        {
            float drift = MathF.Atan2(crosswind, Math.Max(horizontalSpeed, 18f)) * 0.40f;
            float target = _steeringInput * MaximumCourseAngle + drift;
            if (_isSpinning)
            {
                target = target * 0.38f + MathF.Sin(_spinPhase) * _spinDirection * 0.11f;
            }

            target = Math.Clamp(target, -MaximumCourseAngle, MaximumCourseAngle);
            float edge = SmoothStep(CorridorAssistStart, CorridorHalfWidth, MathF.Abs(lateralPosition));
            if (edge <= 0f)
            {
                return target;
            }

            float outwardDirection = MathF.Sign(lateralPosition);
            float outwardCourse = target * outwardDirection;
            float returnedCourse = outwardCourse + (-CorridorReturnAngle - outwardCourse) * edge;
            return Math.Min(outwardCourse, returnedCourse) * outwardDirection;
        }

        private float EvaluateCourseRate(float course, float targetCourse, float speed, float stallSpeed)
        {
            float error = MathF.IEEERemainder(targetCourse - course, 2f * MathF.PI);
            float authority = 0.68f + 0.32f * SmoothStep(stallSpeed - 5f, stallSpeed + 4f, speed);
            float handling = _tuning.Modifiers.Yaw * (1f + _tuning.ControlLevel * 0.08f) / MathF.Sqrt(_inertia);
            float response = 1.78f * Math.Clamp(handling, 0.50f, 1.60f) * (1f - _wingFold * 0.24f);
            return Math.Clamp(error * response * authority, -MaximumCourseRate, MaximumCourseRate);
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

        private Vector3 EvaluateTorque(GlideInput input, float course, float targetCourse, float turnRate,
            Quaternion rotation, Vector3 angularVelocity)
        {
            FlightModifiers modifiers = _tuning.Modifiers;
            float bankAuthority = Math.Clamp(modifiers.Roll * (1f + _tuning.ControlLevel * 0.09f), 0.55f, 1.26f);
            float bank = (targetCourse * 0.30f + turnRate * 0.72f) * bankAuthority;
            float targetBank = Math.Clamp(bank * (1f - _wingFold * 0.24f), -MaximumBank, MaximumBank);
            float pitchLimit = ClimbLimit;
            if (_pitchInput < 0f)
            {
                pitchLimit = DiveLimit;
            }

            float pitchAuthority = Math.Clamp(modifiers.Pitch * (1f + _tuning.ControlLevel * 0.045f), 0.67f, 1.22f);
            float foldedDive = MathF.Min(0f, _pitchInput) * _wingFold * 0.14f;
            float targetPitch = TrimPitch + _pitchInput * pitchLimit * pitchAuthority + foldedDive;
            float targetHeading = course + turnRate * 0.11f;
            if (_isSpinning)
            {
                float spinSwing = MathF.Sin(_spinPhase);
                targetBank = _spinDirection * (0.64f + spinSwing * 0.24f);
                targetPitch = -0.63f - MathF.Cos(_spinPhase) * 0.09f;
                targetHeading += _spinDirection * spinSwing * 0.29f;
                if (input.Pitch < -0.35f && MathF.Abs(input.Bank) < 0.42f)
                {
                    targetBank *= 0.24f;
                    targetPitch = -0.85f;
                    targetHeading = course;
                }
            }

            targetHeading = Math.Clamp(targetHeading, -MaximumHeading, MaximumHeading);
            Quaternion target = Quaternion.CreateFromYawPitchRoll(targetHeading, -targetPitch, -targetBank);
            Quaternion error = Quaternion.Normalize(target * Quaternion.Conjugate(rotation));
            if (error.W < 0f)
            {
                error = Quaternion.Negate(error);
            }

            Vector3 axis = new Vector3(error.X, error.Y, error.Z);
            float halfSine = axis.Length();
            Vector3 desiredRate = turnRate * Vector3.UnitY;
            if (halfSine > MinimumDirectionLength)
            {
                float angle = 2f * MathF.Atan2(halfSine, error.W);
                float rate = angle * (6.4f / _inertia) / halfSine;
                desiredRate += axis * rate;
            }

            desiredRate = ClampMagnitude(desiredRate, 3.15f);
            float torqueLimit = 22f / (_inertia * _inertia);
            return ClampMagnitude((desiredRate - angularVelocity) * (13.5f / _inertia), torqueLimit);
        }
    }
}
