using System;

namespace WarmFront.Domain.Endless
{
    public readonly struct RouteTicket
    {
        public const int RegionLength = 900;
        public const int MailInterval = RegionLength * 2;
        public const int EnvelopeOffset = 486;

        public RouteTicket(int seed, int day = 0)
        {
            if (seed < 0 || day < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(seed));
            }

            Seed = seed;
            Day = day;
            IsAssigned = true;
            IsDaily = day > 0;
        }

        public int Seed { get; }
        public int Day { get; }
        public bool IsAssigned { get; }
        public bool IsDaily { get; }

        public static RouteTicket CreateDaily(DateTime utc)
        {
            int day = utc.Year * 10000 + utc.Month * 100 + utc.Day;
            uint hash = unchecked((uint)day * 2654435761u);
            hash = unchecked((hash ^ hash >> 16) * 2246822519u);
            int seed = (int)((hash ^ hash >> 13) & int.MaxValue);
            return new RouteTicket(seed, day);
        }
    }
}
