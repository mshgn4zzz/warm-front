using System;

namespace WarmFront.Domain.Endless
{
    public readonly struct CoinStreak
    {
        public const int Target = 6;
        public const float MaximumGap = 2.7f;
        public const float BoostDuration = 3f;

        private const float ClockTolerance = 0.00001f;

        private CoinStreak(int chain, float window, float boostSeconds)
        {
            Chain = chain;
            Count = chain % Target;
            Window = window;
            BoostSeconds = boostSeconds;
            Strength = boostSeconds / BoostDuration;
        }

        public int Chain { get; }
        public int Count { get; }
        public float Window { get; }
        public float BoostSeconds { get; }
        public float Strength { get; }

        public CoinStreak Advance(int pickups, float seconds)
        {
            if (pickups < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(pickups));
            }

            if (float.IsFinite(seconds) == false || seconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            float boost = BoostSeconds - seconds;
            if (boost < ClockTolerance)
            {
                boost = 0f;
            }

            int chain = Chain;
            float window = Window - seconds;
            if (window < -ClockTolerance)
            {
                chain = 0;
            }

            if (pickups == 0)
            {
                return new CoinStreak(chain, Math.Max(0f, window), boost);
            }

            if (chain % Target + pickups >= Target)
            {
                boost = BoostDuration;
            }

            return new CoinStreak(chain + pickups, MaximumGap, boost);
        }
    }
}
