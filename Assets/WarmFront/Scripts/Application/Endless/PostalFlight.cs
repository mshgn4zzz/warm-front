using System;
using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public class PostalFlight
    {
        public const int LegLength = RouteTicket.MailInterval;
        public const int EnvelopeOffset = RouteTicket.EnvelopeOffset;
        public const int RepeatCardReward = 35;
        public const float EnvelopeLead = 260f;

        private const float AnnouncementSeconds = 2.2f;
        private const float CollectionWindow = 17f;
        private const float ThermalThreshold = 0.46f;
        private const float WarningSpeed = 24.5f;
        private const float RecoveredSpeed = 27.5f;

        private readonly FlightJournal _journal;
        private readonly RegionSequence _order;
        private int _lastLift = -1;
        private int _lastChain;
        private int _usedChain;
        private int _consecutive;
        private DispatchSignal _notice;
        private float _noticeLeft;
        private float _distance;
        private float _speed;
        private bool _isSlow;
        private bool _isPassed;
        private bool _isRecordShown;

        public PostalFlight(FlightJournal journal, RouteTicket route)
        {
            if (journal == null || route.IsAssigned == false)
            {
                throw new ArgumentException("Postal flights need a journal and an assigned route.");
            }

            _journal = journal;
            Route = route;
            _order = new RegionSequence(route.Seed, FlightJournal.RegionCount);
            RouteBest = journal.ReadRecord(route);
            PrepareLeg(0);
            Announce(DispatchSignal.Launch);
        }

        public ExpressChase Chase { get; } = new ExpressChase();
        public RouteTicket Route { get; }
        public int RouteBest { get; }
        public int Destination { get; private set; }
        public int Leg { get; private set; }
        public int Delivered { get; private set; }
        public int Express { get; private set; }
        public int Streak => _consecutive;
        public int LastReward { get; private set; }
        public bool IsCarrying { get; private set; }
        public bool IsCheckpoint { get; private set; }
        public bool IsTraceReward { get; private set; }

        public bool TryCollectEnvelope()
        {
            float offset = _distance - LegLength * Leg - EnvelopeOffset;
            if (_isPassed || MathF.Abs(offset) > CollectionWindow)
            {
                return false;
            }

            _isPassed = true;
            IsCarrying = true;
            float limit = (Leg + 1) * LegLength - ExpressChase.RunOut;
            Chase.Begin(_distance, limit, Math.Max(GlideEnergy.MinimumSpeed, _speed));
            Announce(DispatchSignal.Loaded, 1.85f);
            return true;
        }

        public bool TryHandoff(CourierContact contact, out int coins)
        {
            coins = 0;
            if (IsCarrying == false || Chase.TryHandoff(contact) == false)
            {
                return false;
            }

            int cards = _journal.Cards;
            coins = Deliver(Chase.IsCaught);
            coins += ReadCardBonus(cards);
            return true;
        }

        public int Advance(GlideState state, float seconds, int column, float thermal, int chain, FlockPass pass)
        {
            _distance = state.Position.Z;
            _speed = state.Speed;
            _noticeLeft = Math.Max(0f, _noticeLeft - seconds);
            IsCheckpoint = false;
            int cards = _journal.Cards;
            UpdateFlight(column, thermal, state.WingFold, chain, pass);
            bool isInTransit = IsCarrying;
            UpdateMail(seconds, pass);

            if (isInTransit == false && _distance >= (Leg + 1) * LegLength)
            {
                PrepareLeg((int)(_distance / LegLength));
            }

            return ReadCardBonus(cards);
        }

        public DispatchFrame ReadFrame()
        {
            float target = Leg * LegLength + EnvelopeOffset;
            if (IsCarrying)
            {
                target = Chase.Position;
                if (Chase.IsDiverted)
                {
                    target = Chase.RingDistance;
                }
            }

            int remaining = Math.Max(0, (int)MathF.Ceiling(target - _distance));
            return new DispatchFrame(this, remaining, ReadSignal());
        }

        private void PrepareLeg(int leg)
        {
            Leg = leg;
            int region = leg * (LegLength / RouteTicket.RegionLength);
            int origin = _order.Read(region);
            int approach = _order.Read(region + 1);
            Destination = _order.Read(leg);
            _isPassed = false;
            Chase.Prepare(MailOrder.Create(Route.Seed, Leg, origin, approach, Streak));
        }

        private void UpdateFlight(int column, float thermal, float fold, int chain, FlockPass pass)
        {
            if (_speed > 0f && _speed < WarningSpeed)
            {
                _isSlow = true;
            }
            else if (_speed > RecoveredSpeed)
            {
                _isSlow = false;
            }

            if (thermal >= ThermalThreshold && column > _lastLift && fold < 0.4f)
            {
                _lastLift = column;
                _journal.RecordThermal();
            }

            if (chain < _lastChain)
            {
                _usedChain = 0;
            }

            if (chain != _lastChain && chain > _usedChain)
            {
                _journal.RecordChain(chain - _usedChain);
            }

            _lastChain = chain;
            bool isRecord = _isRecordShown == false && RouteBest > 0 && _distance > RouteBest;
            _isRecordShown |= isRecord;
            if (IsCarrying || _noticeLeft > 0f && (_notice == DispatchSignal.Delivered ||
                _notice == DispatchSignal.Express || _notice == DispatchSignal.Card ||
                _notice == DispatchSignal.Dropped || _notice == DispatchSignal.Damaged))
            {
                return;
            }

            if (isRecord)
            {
                Announce(DispatchSignal.Record);
            }
            else if (pass == FlockPass.Feathers)
            {
                Announce(DispatchSignal.Flock);
            }
            else if (pass == FlockPass.Slipstream)
            {
                Announce(DispatchSignal.Wake);
            }
        }

        private void UpdateMail(float seconds, FlockPass pass)
        {
            if (IsCarrying)
            {
                if (pass == FlockPass.Feathers && Chase.Order.Parcel == ParcelKind.Fragile)
                {
                    LoseParcel(DispatchSignal.Damaged);
                    return;
                }

                bool isChasing = Chase.IsActive;
                Chase.Advance(_distance, _speed, seconds);
                if (Chase.IsLost)
                {
                    LoseParcel(DispatchSignal.Dropped);
                }
                else if (isChasing && Chase.IsDiverted)
                {
                    Announce(DispatchSignal.Missed, 1.05f);
                }
            }

            if (_isPassed == false && _distance > LegLength * Leg + EnvelopeOffset + CollectionWindow)
            {
                _isPassed = true;
                _consecutive = 0;
                Announce(DispatchSignal.Empty, 1.75f);
            }
        }

        private void LoseParcel(DispatchSignal reason)
        {
            Chase.Lose();
            IsCarrying = false;
            _consecutive = 0;
            LastReward = 0;
            Announce(reason);
        }

        private int Deliver(bool isExpress)
        {
            Delivered++;
            _consecutive++;
            IsCarrying = false;
            _journal.Deliver(Destination, _consecutive, isExpress);
            IsCheckpoint = true;
            if (isExpress)
            {
                Express++;
                Announce(DispatchSignal.Express);
            }
            else
            {
                Announce(DispatchSignal.Delivered);
            }

            LastReward = Chase.Order.ReadFare(isExpress, Streak);
            return LastReward;
        }

        private int ReadCardBonus(int previous)
        {
            if (_journal.Cards == previous)
            {
                return 0;
            }

            _usedChain = _lastChain;
            IsTraceReward = _journal.Cards <= FlightJournal.TraceCount;
            int bonus = 0;
            if (IsTraceReward == false)
            {
                bonus = RepeatCardReward;
            }

            if (IsCheckpoint == false && IsCarrying == false)
            {
                LastReward = 0;
                Announce(DispatchSignal.Card);
            }

            LastReward += bonus;
            IsCheckpoint = true;
            return bonus;
        }

        private DispatchSignal ReadSignal()
        {
            float distance = LegLength * Leg + EnvelopeOffset - _distance;
            bool isReceipt = _notice == DispatchSignal.Delivered || _notice == DispatchSignal.Dropped ||
                _notice == DispatchSignal.Damaged;
            if (isReceipt && _noticeLeft > 0f && (_isPassed || distance > 138f))
            {
                return _notice;
            }

            if (_isPassed == false && distance <= EnvelopeLead)
            {
                return DispatchSignal.Envelope;
            }

            if (_noticeLeft > 0f)
            {
                return _notice;
            }

            if (Chase.IsActive)
            {
                if (Chase.IsAlongside)
                {
                    return DispatchSignal.Alongside;
                }

                return DispatchSignal.Pursuit;
            }

            if (IsCarrying)
            {
                return DispatchSignal.Approach;
            }

            if (_isSlow)
            {
                return DispatchSignal.Slow;
            }

            return DispatchSignal.Clear;
        }

        private void Announce(DispatchSignal signal, float duration = AnnouncementSeconds)
        {
            _notice = signal;
            _noticeLeft = duration;
        }
    }
}
