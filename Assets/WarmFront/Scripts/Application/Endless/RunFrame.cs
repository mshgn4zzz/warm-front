using System;
using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public readonly struct RunFrame
    {
        private readonly HangarProgress _progress;
        private readonly GlideState _glide;

        public RunFrame(RunPhase phase, HangarProgress progress, GlideState glide = default,
            float distance = 0f, int runCoins = 0, float lift = 0f)
        {
            Phase = phase;
            _progress = progress;
            _glide = glide;
            Distance = distance;
            RunCoins = runCoins;
            Lift01 = Math.Clamp(lift, 0f, 1f);
        }

        public RunPhase Phase { get; }
        public float Distance { get; }
        public float BestDistance => _progress.BestDistance;
        public float Speed => _glide.Speed;
        public float Altitude => _glide.Position.Y;
        public float VerticalSpeed => _glide.Velocity.Y;
        public float Lift01 { get; }
        public float Stall01 => _glide.Stall01;
        public bool IsSpinning => _glide.IsSpinning;
        public bool IsFolded => _glide.IsFolded;
        public int Coins => _progress.Coins;
        public int RunCoins { get; }
        public bool IsRecovering => _glide.IsRecovering;
    }
}
