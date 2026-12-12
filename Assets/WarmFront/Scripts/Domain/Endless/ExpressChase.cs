using System;

namespace WarmFront.Domain.Endless
{
    public class ExpressChase
    {
        public const float InitialLead = 72f;
        public const float CaptureDepth = 13f;
        public const float CaptureRadius = 16f;

        private const float CruiseSpeed = 35f;
        private const float FarLead = 58f;
        private const float ChaseResponse = 2.4f;
        private const float FinalApproach = 210f;
        private const float MissedBy = 24f;

        private float _destination;

        public float Position { get; private set; }
        public float Speed { get; private set; }
        public bool IsActive { get; private set; }
        public bool IsCaught { get; private set; }

        public void Begin(float launch, float destination)
        {
            if (float.IsFinite(launch) == false || float.IsFinite(destination) == false ||
                destination <= launch + InitialLead)
            {
                throw new ArgumentOutOfRangeException(nameof(destination));
            }

            Position = launch + InitialLead;
            Speed = CruiseSpeed;
            _destination = destination;
            IsActive = true;
            IsCaught = false;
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

            float gap = Position - playerZ;
            float close = Math.Clamp((FarLead - gap) / 40f, 0f, 1f);
            float pace = CruiseSpeed + Math.Clamp((playerSpeed - CruiseSpeed) * 0.22f, -5f, 7f);
            float target = pace - 10f + 13f * close;
            if (gap > FarLead)
            {
                float wait = Math.Clamp((gap - FarLead) * 0.65f, 0f, 18f);
                target = Math.Min(target, Math.Max(7f, playerSpeed - wait));
            }

            float approach = Math.Clamp(1f - (_destination - playerZ) / FinalApproach, 0f, 1f);
            if (approach > 0f)
            {
                float smooth = approach * approach * (3f - 2f * approach);
                float landing = playerSpeed * (1.04f - smooth * 0.64f);
                target = Math.Min(target, landing);
            }

            Speed += (target - Speed) * (1f - MathF.Exp(-ChaseResponse * seconds));
            Position += Speed * seconds;
            if (Position >= _destination || playerZ >= _destination || playerZ - Position > MissedBy)
            {
                IsActive = false;
            }
        }

        public bool TryCatch(float playerZ, float transverseDistanceSquared)
        {
            if (IsActive == false || MathF.Abs(Position - playerZ) > CaptureDepth ||
                transverseDistanceSquared < 0f || transverseDistanceSquared > CaptureRadius * CaptureRadius ||
                float.IsFinite(transverseDistanceSquared) == false || float.IsFinite(playerZ) == false)
            {
                return false;
            }

            IsActive = false;
            IsCaught = true;
            return true;
        }

        public void Reset()
        {
            Position = 0f;
            Speed = 0f;
            IsCaught = false;
            IsActive = false;
        }
    }
}
