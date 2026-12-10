using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public readonly struct RunFrame
    {
        private readonly HangarProgress _progress;
        private readonly GlideState _glide;

        public RunFrame(RunPhase phase, HangarProgress progress, GlideState glide = default,
            float distance = 0f, int runCoins = 0, int gates = 0)
        {
            Phase = phase;
            _progress = progress;
            _glide = glide;
            Distance = distance;
            RunCoins = runCoins;
            Gates = gates;
        }

        public RunPhase Phase { get; }
        public float Distance { get; }
        public float BestDistance => _progress.BestDistance;
        public float Speed => _glide.Speed;
        public float Altitude => _glide.Position.Y;
        public float VerticalSpeed => _glide.Velocity.Y;
        public float Bank => _glide.Bank;
        public float Stall01 => _glide.Stall01;
        public bool IsSpinning => _glide.IsSpinning;
        public bool IsFolded => _glide.IsFolded;
        public int Coins => _progress.Coins;
        public int RunCoins { get; }
        public int Gates { get; }
        public int EquippedLivery => _progress.SelectedLivery;

        public int GetUpgradeLevel(int index)
        {
            return _progress.GetUpgradeLevel((HangarUpgrade)index);
        }

        public int GetUpgradeCost(int index)
        {
            return _progress.GetUpgradePrice((HangarUpgrade)index);
        }

        public int GetLiveryCost(int index)
        {
            return _progress.GetLiveryPrice(index);
        }

        public bool IsLiveryOwned(int index)
        {
            return _progress.OwnsLivery(index);
        }
    }
}
