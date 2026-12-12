using System;

namespace WarmFront.Domain.Endless
{
    public class ExpressChase
    {
        public const float InitialLead = 61f;
        public const float JoinDuration = 2.45f;

        private const float EntryPace = 0.93f;
        private const float FarLead = 65f;
        private const float ChaseResponse = 3.5f;
        private const float FastClosure = 21.5f;
        private const float HandoffClosure = 9.5f;
        private const float FinalApproach = 184f;
        private const float MissedBy = 17f;

        private float _destination;

        public float Position { get; private set; }
        public float Speed { get; private set; }
        public float Age { get; private set; }
        public bool IsActive { get; private set; }
        public bool IsCaught { get; private set; }
        public bool IsAlongside { get; private set; }

        public void Begin(float launch, float destination, float pilotSpeed)
        {
            if (float.IsFinite(launch) == false || float.IsFinite(destination) == false ||
                destination <= launch + InitialLead || float.IsFinite(pilotSpeed) == false || pilotSpeed <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(destination));
            }

            Position = launch + InitialLead;
            Speed = pilotSpeed * EntryPace;
            Age = 0f;
            _destination = destination;
            IsActive = true;
            IsCaught = false;
            IsAlongside = false;
        }

        public void Advance(float playerZ, float playerSpeed, float seconds)
        {
            if (IsActive == false)
            {
                return;
            }

            if (float.IsFinite(seconds) == false || seconds <= 0f || float.IsFinite(playerZ) == false ||
                float.IsFinite(playerSpeed) == false || playerSpeed < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            Age += seconds;
            float target = ReadTargetSpeed(playerZ, playerSpeed);
            float response = 1f - MathF.Exp(-ChaseResponse * seconds);
            Speed += (target - Speed) * response;
            Position += Speed * seconds;
            if (playerZ > Position + 4.5f)
            {
                IsAlongside = true;
            }
            else if (playerZ < Position - 1f)
            {
                IsAlongside = false;
            }

            if (Position >= _destination || playerZ >= _destination || playerZ - Position > MissedBy)
            {
                IsActive = false;
            }
        }

        public bool TryHandoff(CourierContact contact)
        {
            if (IsActive == false || contact != CourierContact.Mailbag && contact != CourierContact.Airframe)
            {
                return false;
            }

            IsActive = false;
            IsCaught = true;
            IsAlongside = contact == CourierContact.Airframe;
            return true;
        }

        public void Reset()
        {
            Position = 0f;
            Speed = 0f;
            Age = 0f;
            IsCaught = false;
            IsAlongside = false;
            IsActive = false;
        }

        private static float Smooth(float value)
        {
            float t = Math.Clamp(value, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        private float ReadTargetSpeed(float playerZ, float playerSpeed)
        {
            float gap = Position - playerZ;
            float close = Smooth((FarLead - gap) / 55f);
            float wait = Math.Max(0f, gap - FarLead) * 0.37f;
            float cruise = 23f + (playerSpeed - 35f) * 0.25f + 11f * close - wait;
            float closure = Math.Min(8.65f - 4.45f * close, playerSpeed * 0.5f);
            float target = Math.Min(cruise, playerSpeed - closure);
            float braking = Smooth(1f - gap / 25f);
            float limit = FastClosure - (FastClosure - HandoffClosure) * braking;
            target = Math.Max(Math.Max(7f, playerSpeed - limit), target);

            float approach = Smooth(1f - (_destination - playerZ) / FinalApproach);
            target = Math.Min(target, playerSpeed * (0.96f - approach * 0.6f));
            float entry = playerSpeed * EntryPace;
            return entry + (target - entry) * Smooth(Age / JoinDuration);
        }
    }
}
