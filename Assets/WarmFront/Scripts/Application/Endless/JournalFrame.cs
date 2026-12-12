using System;
using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public readonly struct JournalFrame
    {
        public const int StationCount = FlightJournal.RegionCount;
        public const int TraceCount = FlightJournal.TraceCount;

        public JournalFrame(FlightJournal book, int todayBest)
        {
            Stamps = book.Stamps;
            Collected = CountStamps(Stamps);
            Express = book.Express;
            ExpressCollected = CountStamps(Express);
            LongestRoute = book.LongestRoute;
            Delivered = book.Delivered;
            Cards = book.Cards;
            Trace = book.Trace;
            Thermals = book.Thermals;
            ThermalGoal = book.ReadThermalTarget();
            BestChain = book.BestChain;
            ChainGoal = book.ReadChainTarget();
            Parcels = book.Parcels;
            MailGoal = book.ReadMailTarget();
            TodayBest = todayBest;
            IsDecorated = book.IsDecorationHidden == false;
            IsBadgeUnlocked = book.LongestRoute >= FlightJournal.BadgeDistance;
            IsMapUnlocked = book.LongestRoute >= StationCount;
        }

        public int Stamps { get; }
        public int Collected { get; }
        public int Express { get; }
        public int ExpressCollected { get; }
        public int LongestRoute { get; }
        public int Delivered { get; }
        public int Cards { get; }
        public int Trace { get; }
        public int Thermals { get; }
        public int ThermalGoal { get; }
        public int BestChain { get; }
        public int ChainGoal { get; }
        public int Parcels { get; }
        public int MailGoal { get; }
        public int TodayBest { get; }
        public bool IsDecorated { get; }
        public bool IsBadgeUnlocked { get; }
        public bool IsMapUnlocked { get; }

        public static string ReadRequirement(FleetAward award, FlightJournal book)
        {
            switch (award)
            {
                case FleetAward.DistrictStamps:
                    return $"Марки · {CountStamps(book.Stamps)}/{StationCount}";

                case FleetAward.ExpressSeals:
                    return $"Печати · {CountStamps(book.Express)}/{StationCount}";

                default:
                    return string.Empty;
            }
        }

        public static string ReadTrace(int number)
        {
            switch (number)
            {
                case 0:
                    return "Белый";

                case 1:
                    return "Лагуна";

                case 2:
                    return "Закат";

                case 3:
                    return "Янтарь";

                case 4:
                    return "Сирень";

                case 5:
                    return "Лайм";

                default:
                    throw new ArgumentOutOfRangeException(nameof(number));
            }
        }

        public static string ReadStation(int index)
        {
            switch (index)
            {
                case 0:
                    return "Обсерватория";

                case 1:
                    return "Мельница";

                case 2:
                    return "Маяк";

                case 3:
                    return "Полюс";

                case 4:
                    return "Форт";

                case 5:
                    return "Гавань";

                case 6:
                    return "Сад";

                case 7:
                    return "Кальдера";

                default:
                    throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        private static int CountStamps(int stamps)
        {
            int count = 0;
            while (stamps > 0)
            {
                stamps &= stamps - 1;
                count++;
            }

            return count;
        }
    }
}
