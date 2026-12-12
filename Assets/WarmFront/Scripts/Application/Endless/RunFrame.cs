using System;
using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public readonly struct RunFrame
    {
        public const int CoinsPerBoost = CoinStreak.Target;
        public const float BoostDuration = CoinStreak.BoostDuration;

        private readonly HangarProgress _progress;
        private readonly GlideState _glide;

        public RunFrame(RunPhase phase, HangarProgress progress, GlideState glide = default,
            float distance = 0f, int runCoins = 0, float lift = 0f, CoinStreak streak = default)
        {
            Phase = phase;
            _progress = progress;
            _glide = glide;
            Distance = distance;
            RunCoins = runCoins;
            StreakCount = streak.Count;
            StreakWindow = streak.Window / CoinStreak.MaximumGap;
            BoostSeconds = streak.BoostSeconds;
            Lift01 = Math.Clamp(lift, 0f, 1f);
        }

        public RunPhase Phase { get; }
        public float Distance { get; }
        public float BestDistance => _progress.BestDistance;
        public float Speed => _glide.Speed;
        public float Altitude => _glide.Position.Y;
        public float VerticalSpeed => _glide.Velocity.Y;
        public int StreakCount { get; }
        public float StreakWindow { get; }
        public float BoostSeconds { get; }
        public float Lift01 { get; }
        public bool IsFolded => _glide.IsFolded;
        public int Coins => _progress.Coins;
        public int RunCoins { get; }
    }
}
