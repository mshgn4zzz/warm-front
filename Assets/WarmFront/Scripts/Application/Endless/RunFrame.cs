using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public readonly struct RunFrame
    {
        public const float StreakSeconds = CoinStreak.MaximumGap;
        public const int CoinsPerBoost = CoinStreak.Target;
        public const float BoostDuration = CoinStreak.BoostDuration;

        private readonly HangarProgress _progress;
        private readonly GlideState _glide;

        public RunFrame(RunPhase phase, HangarProgress progress, GlideState glide = default,
            float distance = 0f, int runCoins = 0, CoinStreak streak = default, bool isFoldRequested = false,
            bool isNewRecord = false, DispatchFrame dispatch = default)
        {
            Dispatch = dispatch;
            Phase = phase;
            IsNewRecord = isNewRecord;
            IsFoldRequested = isFoldRequested;
            _progress = progress;
            _glide = glide;
            Distance = distance;
            RunCoins = runCoins;
            StreakCount = streak.Count;
            StreakWindow = streak.Window / CoinStreak.MaximumGap;
            BoostSeconds = streak.BoostSeconds;
        }

        public DispatchFrame Dispatch { get; }
        public RunPhase Phase { get; }
        public bool IsNewRecord { get; }
        public float Distance { get; }
        public float BestDistance => _progress.BestDistance;
        public float Speed => _glide.Speed;
        public float Altitude => _glide.Position.Y;
        public float VerticalSpeed => _glide.Velocity.Y;
        public int StreakCount { get; }
        public float StreakWindow { get; }
        public float BoostSeconds { get; }
        public bool IsFoldRequested { get; }
        public int Coins => _progress.Coins;
        public int RunCoins { get; }

        public JournalFrame ReadJournal()
        {
            RouteTicket today = RouteTicket.CreateDaily(System.DateTime.UtcNow);
            int best = _progress.Journal.ReadRecord(today);
            return new JournalFrame(_progress.Journal, best);
        }
    }
}
