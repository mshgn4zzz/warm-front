using System;

namespace WarmFront.Domain.Endless
{
    public class FlightJournal
    {
        public const int RegionCount = 8;
        public const int BadgeDistance = 4;
        public const int TraceCount = 5;
        public const int StampMask = (1 << RegionCount) - 1;

        private readonly FlightJournalData _data = new FlightJournalData();

        public FlightJournal(FlightJournalData data = null)
        {
            if (data == null)
            {
                return;
            }

            _data.Stamps = Math.Max(0, data.Stamps) & StampMask;
            _data.Express = data.Express & _data.Stamps;
            _data.LongestRoute = Math.Max(0, data.LongestRoute);
            _data.Delivered = Math.Max(_data.LongestRoute, data.Delivered);
            _data.Cards = Math.Clamp(data.Cards, 0, 1000000);
            _data.Trace = Math.Clamp(data.Trace, 0, Math.Min(_data.Cards, TraceCount));
            _data.Thermals = Math.Clamp(data.Thermals, 0, ReadThermalTarget());
            _data.BestChain = Math.Clamp(data.BestChain, 0, ReadChainTarget());
            _data.Parcels = Math.Clamp(data.Parcels, 0, ReadMailTarget());
            _data.Day = Math.Max(0, data.Day);
            _data.TodayBest = Math.Max(0, data.TodayBest);
            _data.LastSeed = Math.Max(0, data.LastSeed);
            _data.LastBest = Math.Max(0, data.LastBest);
            _data.IsDecorationHidden = data.IsDecorationHidden;
        }

        public int Stamps => _data.Stamps;
        public int Express => _data.Express;
        public int LongestRoute => _data.LongestRoute;
        public int Delivered => _data.Delivered;
        public int Cards => _data.Cards;
        public int Trace => _data.Trace;
        public int Thermals => _data.Thermals;
        public int BestChain => _data.BestChain;
        public int Parcels => _data.Parcels;
        public bool IsDecorationHidden => _data.IsDecorationHidden;

        public int ReadThermalTarget()
        {
            return 3 + Math.Min(Cards, 7);
        }

        public int ReadChainTarget()
        {
            return Math.Min(CoinStreak.Target, 4 + Cards);
        }

        public int ReadMailTarget()
        {
            return 5 + Math.Min(15, Cards * 2);
        }

        public int ReadRecord(RouteTicket route)
        {
            if (route.IsDaily)
            {
                if (route.Day == _data.Day)
                {
                    return _data.TodayBest;
                }

                return 0;
            }

            if (route.IsAssigned && route.Seed == _data.LastSeed)
            {
                return _data.LastBest;
            }

            return 0;
        }

        public void RecordDistance(RouteTicket route, float meters)
        {
            if (route.IsAssigned == false || float.IsFinite(meters) == false || meters < 0f)
            {
                return;
            }

            int best = Math.Max(ReadRecord(route), (int)Math.Min(meters, 2000000000f));
            if (route.IsDaily)
            {
                if (route.Day >= _data.Day)
                {
                    _data.Day = route.Day;
                    _data.TodayBest = best;
                }

                return;
            }

            _data.LastSeed = route.Seed;
            _data.LastBest = best;
        }

        public void RecordChain(int count)
        {
            _data.BestChain = Math.Clamp(count, BestChain, ReadChainTarget());
            CheckCard();
        }

        public void RecordThermal()
        {
            _data.Thermals = Math.Min(Thermals + 1, ReadThermalTarget());
            CheckCard();
        }

        public void Deliver(int region, int legs, bool isExpress)
        {
            if (region < 0 || region >= RegionCount || legs < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(region));
            }

            _data.Stamps |= 1 << region;
            if (isExpress)
            {
                _data.Express |= 1 << region;
            }

            _data.LongestRoute = Math.Max(LongestRoute, legs);
            if (_data.Delivered < int.MaxValue)
            {
                _data.Delivered++;
            }

            _data.Parcels = Math.Min(Parcels + 1, ReadMailTarget());
            CheckCard();
        }

        public void SelectNextTrace()
        {
            _data.Trace = (Trace + 1) % (1 + Math.Min(Cards, TraceCount));
        }

        public void ToggleDecoration()
        {
            _data.IsDecorationHidden = _data.IsDecorationHidden == false;
        }

        public FlightJournalData CopyData()
        {
            return new FlightJournalData
            {
                Stamps = Stamps,
                Express = Express,
                LongestRoute = LongestRoute,
                Delivered = Delivered,
                Cards = Cards,
                Trace = Trace,
                Thermals = Thermals,
                BestChain = BestChain,
                Parcels = Parcels,
                Day = _data.Day,
                TodayBest = _data.TodayBest,
                LastSeed = _data.LastSeed,
                LastBest = _data.LastBest,
                IsDecorationHidden = IsDecorationHidden
            };
        }

        private void CheckCard()
        {
            if (Thermals < ReadThermalTarget() || BestChain < ReadChainTarget() || Parcels < ReadMailTarget())
            {
                return;
            }

            _data.Cards++;
            if (Cards <= TraceCount)
            {
                _data.Trace = Cards;
            }

            _data.Thermals = 0;
            _data.BestChain = 0;
            _data.Parcels = 0;
        }
    }
}
