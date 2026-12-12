using System;

namespace WarmFront.Domain.Endless
{
    public class ExpressChase
    {
        public const float InitialLead = 106f;
        public const float JoinDuration = 3.25f;
        public const float RingLead = 580f;
        public const float RunOut = 344f;

        private const float PassedBy = 16f;
        private const float CrossingMargin = 4f;
        private const float Response = 1.55f;
        private const float FinalStraight = 186f;
        private const float LatestArrival = 35f;

        private float _destination;
        private float _playerZ;
        private float _hoverPoint;

        public MailOrder Order { get; private set; }
        public float Position { get; private set; }
        public float Speed { get; private set; }
        public float Age { get; private set; }
        public float RingDistance { get; private set; }
        public bool IsActive { get; private set; }
        public bool IsCaught { get; private set; }
        public bool IsAlongside { get; private set; }
        public bool IsDiverted { get; private set; }
        public bool IsPosted { get; private set; }
        public bool IsLost { get; private set; }

        public void Prepare(MailOrder order)
        {
            Order = order;
            Position = 0f;
            Speed = 0f;
            Age = 0f;
            RingDistance = 0f;
            IsActive = false;
            IsCaught = false;
            IsAlongside = false;
            IsDiverted = false;
            IsPosted = false;
            IsLost = false;
        }

        public void Begin(float launch, float destination, float pilotSpeed)
        {
            if (float.IsFinite(launch) == false || float.IsFinite(destination) == false ||
                destination <= launch + InitialLead || float.IsFinite(pilotSpeed) == false || pilotSpeed <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(destination));
            }

            Prepare(Order);
            _destination = destination;
            _playerZ = launch;
            float approach = Math.Clamp(pilotSpeed * 18f, 450f, 836f);
            _hoverPoint = Math.Min(launch + approach, destination - 76f);
            Position = launch + InitialLead;
            Speed = pilotSpeed;
            switch (Order.Courier)
            {
                case CourierKind.Balloon:
                    Position = _hoverPoint;
                    Speed = 1.8f;
                    break;

                case CourierKind.Airship:
                    Position = launch + approach * 0.63f;
                    Speed = Math.Min(17f, pilotSpeed * 0.34f);
                    break;

                case CourierKind.Helicopter:
                    Position = launch + 171f;
                    break;
            }

            IsActive = true;
        }

        public void Advance(float playerZ, float playerSpeed, float seconds)
        {
            if (IsActive == false && IsDiverted == false)
            {
                return;
            }

            if (float.IsFinite(seconds) == false || seconds <= 0f || float.IsFinite(playerZ) == false ||
                float.IsFinite(playerSpeed) == false || playerSpeed < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            _playerZ = playerZ;
            if (IsDiverted)
            {
                if (playerZ > RingDistance + CrossingMargin)
                {
                    Lose();
                }

                return;
            }

            Age += seconds;
            float target = ReadTargetSpeed(playerSpeed);
            float response = 1f - MathF.Exp(-Response * seconds);
            Speed += (target - Speed) * response;
            Position += Speed * seconds;
            if (playerZ > Position + 4.5f && Order.IsBasketOnly() == false)
            {
                IsAlongside = true;
            }
            else if (playerZ < Position - 1f)
            {
                IsAlongside = false;
            }

            bool isExpired = Order.Parcel == ParcelKind.Urgent && Age >= MailOrder.ExpressSeconds;
            if (Position >= _destination || playerZ >= _destination || playerZ - Position > PassedBy ||
                isExpired || Age >= LatestArrival)
            {
                IsActive = false;
                IsAlongside = false;
                IsDiverted = true;
                RingDistance = playerZ + RingLead + Math.Clamp(playerSpeed - 43f, 0f, 34f) * 1.4f;
            }
        }

        public bool TryHandoff(CourierContact contact)
        {
            if (contact == CourierContact.Ring && IsDiverted && _playerZ >= RingDistance &&
                _playerZ <= RingDistance + CrossingMargin)
            {
                IsDiverted = false;
                IsPosted = true;
                return true;
            }

            if (IsActive == false || contact != CourierContact.Mailbag && contact != CourierContact.Airframe ||
                contact == CourierContact.Airframe && Order.IsBasketOnly())
            {
                return false;
            }

            IsActive = false;
            IsCaught = true;
            IsAlongside = contact == CourierContact.Airframe;
            return true;
        }

        public void Lose()
        {
            IsActive = false;
            IsAlongside = false;
            IsDiverted = false;
            IsLost = true;
        }

        private static float Smooth(float value)
        {
            float t = Math.Clamp(value, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        private float ReadTargetSpeed(float playerSpeed)
        {
            float gap = Position - _playerZ;
            float wait = Math.Max(0f, gap - InitialLead) * 0.31f;
            float dive = Math.Max(0f, playerSpeed - 43f);
            float approach = Smooth(1f - (_destination - _playerZ) / FinalStraight);
            float closure = 5.85f + 0.29f * dive + wait;
            switch (Order.Courier)
            {
                case CourierKind.Airship:
                    return Math.Min(17f, playerSpeed * 0.34f);

                case CourierKind.Balloon:
                    return 1.8f;

                case CourierKind.Helicopter:
                    float cruise = playerSpeed - 6.7f - 0.22f * dive - Math.Max(0f, gap - 174f) * 0.4f;
                    return Math.Max(0f, Math.Min(cruise, (_hoverPoint - Position) * 0.86f));

                case CourierKind.Racer:
                    float sprint = 48f + 1.7f * MathF.Sin(Age * 0.79f) - wait;
                    return Math.Max(playerSpeed - 19f, Math.Max(20f, sprint));

                case CourierKind.Floatplane:
                    closure *= 0.94f;
                    break;
            }

            float close = Smooth((32f - gap) / 26f);
            closure = Math.Min(closure, 20f - 12f * close);
            float opening = 0.22f + 0.78f * Smooth(Age / JoinDuration);
            float pace = playerSpeed - closure * opening;
            return Math.Max(4f, Math.Min(pace, playerSpeed * (1f - 0.55f * approach)));
        }
    }
}
