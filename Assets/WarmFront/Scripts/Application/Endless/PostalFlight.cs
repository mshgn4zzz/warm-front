using System;
using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public class PostalFlight
    {
        public const int RegionLength = RouteTicket.RegionLength;
        public const int EnvelopeOffset = RouteTicket.EnvelopeOffset;
        public const int StandardReward = 6;
        public const int SpecialReward = 20;
        public const int RepeatCardReward = 35;

        private const float AnnouncementSeconds = 2.2f;
        private const float ThermalThreshold = 0.46f;
        private const float WarningSpeed = 24.5f;
        private const float RecoveredSpeed = 27.5f;

        private readonly FlightJournal _journal;
        private readonly RegionSequence _order;
        private int _lastLift = -1;
        private int _lastChain;
        private int _usedChain;
        private DispatchSignal _notice;
        private float _noticeLeft;
        private float _distance;
        private bool _isSlow;
        private bool _isCollected;
        private bool _isRecordShown;

        public PostalFlight(FlightJournal journal, RouteTicket route)
        {
            _journal = journal;
            if (journal == null || route.IsAssigned == false)
            {
                throw new ArgumentException("Postal flights need a journal and an assigned route.");
            }

            Route = route;
            _order = new RegionSequence(route.Seed, FlightJournal.RegionCount);
            RouteBest = journal.ReadRecord(route);
            Destination = _order.Read(0);
            Announce(DispatchSignal.Launch);
        }

        public ExpressChase Chase { get; } = new ExpressChase();
        public RouteTicket Route { get; }
        public int RouteBest { get; }
        public int Destination { get; private set; }
        public int Delivered { get; private set; }
        public int Express { get; private set; }
        public int LastReward { get; private set; }
        public bool IsCheckpoint { get; private set; }
        public bool IsTraceReward { get; private set; }

        public bool TryCollectEnvelope()
        {
            if (_isCollected)
            {
                return false;
            }

            float offset = _distance - RegionLength * Delivered - EnvelopeOffset;
            if (MathF.Abs(offset) > 16f)
            {
                return false;
            }

            _isCollected = true;
            Chase.Begin(_distance, (Delivered + 1) * RegionLength);
            _noticeLeft = 0f;
            return true;
        }

        public bool TryIntercept(float transverseDistanceSquared)
        {
            if (Chase.TryCatch(_distance, transverseDistanceSquared) == false)
            {
                return false;
            }

            Announce(DispatchSignal.Intercept);
            return true;
        }

        public int Advance(GlideState state, float seconds, int column, float thermal, int chain, FlockPass pass)
        {
            _distance = state.Position.Z;
            if (state.Speed > 0f && state.Speed < WarningSpeed)
            {
                _isSlow = true;
            }
            else if (state.Speed > RecoveredSpeed)
            {
                _isSlow = false;
            }

            _noticeLeft = Math.Max(0f, _noticeLeft - seconds);
            IsCheckpoint = false;
            int cards = _journal.Cards;
            if (thermal >= ThermalThreshold && column > _lastLift && state.WingFold < 0.4f)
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

            if (pass == FlockPass.Feathers)
            {
                Announce(DispatchSignal.Flock);
            }
            else if (pass == FlockPass.Slipstream)
            {
                Announce(DispatchSignal.Wake);
            }

            if (_isRecordShown == false && RouteBest > 0 && _distance > RouteBest)
            {
                _isRecordShown = true;
                Announce(DispatchSignal.Record);
            }

            if (Chase.IsActive)
            {
                Chase.Advance(_distance, state.Speed, seconds);
                if (Chase.IsActive == false)
                {
                    Announce(DispatchSignal.Missed);
                }
            }

            int reward = 0;
            if (_distance >= (Delivered + 1) * RegionLength)
            {
                reward = Deliver();
            }

            if (_journal.Cards > cards)
            {
                _usedChain = chain;
                IsCheckpoint = true;
                IsTraceReward = _journal.Cards <= FlightJournal.TraceCount;
                if (IsTraceReward == false)
                {
                    reward += RepeatCardReward;
                }

                LastReward = reward;
                Announce(DispatchSignal.Card);
            }

            return reward;
        }

        public DispatchFrame ReadFrame()
        {
            int remaining = Math.Max(0, (int)MathF.Ceiling(RegionLength * (Delivered + 1) - _distance));
            int gap = Math.Max(0, (int)MathF.Ceiling(Chase.Position - _distance));
            DispatchSignal signal = ReadSignal(remaining);
            return new DispatchFrame(this, remaining, signal, gap);
        }

        private int Deliver()
        {
            Delivered++;
            _journal.Deliver(Destination, Delivered, Chase.IsCaught);
            LastReward = StandardReward;
            Announce(DispatchSignal.Delivered);
            if (Chase.IsCaught)
            {
                Express++;
                LastReward = SpecialReward;
                Announce(DispatchSignal.Express);
            }

            IsCheckpoint = true;
            Destination = _order.Read(Delivered);
            _isCollected = false;
            Chase.Reset();
            return LastReward;
        }

        private DispatchSignal ReadSignal(int remaining)
        {
            if (_noticeLeft > 0f)
            {
                return _notice;
            }

            if (Chase.IsActive)
            {
                return DispatchSignal.Pursuit;
            }

            if (_isSlow)
            {
                return DispatchSignal.Slow;
            }

            float distance = RegionLength * Delivered + EnvelopeOffset - _distance;
            if (_isCollected == false && distance > 0f && distance < 145f)
            {
                return DispatchSignal.Envelope;
            }

            if (remaining < 250)
            {
                return DispatchSignal.Approach;
            }

            return DispatchSignal.Clear;
        }

        private void Announce(DispatchSignal signal)
        {
            _notice = signal;
            _noticeLeft = AnnouncementSeconds;
        }
    }
}
