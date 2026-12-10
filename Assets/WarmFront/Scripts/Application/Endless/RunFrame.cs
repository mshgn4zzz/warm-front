using System;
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
            float bearing = MathF.Atan2(glide.Forward.X, glide.Forward.Z) * (180f / MathF.PI);
            Heading = (bearing + 360f) % 360f;
        }

        public RunPhase Phase { get; }
        public float Distance { get; }
        public float BestDistance => _progress.BestDistance;
        public float Speed => _glide.Speed;
        public float Altitude => _glide.Position.Y;
        public float VerticalSpeed => _glide.Velocity.Y;
        public float Bank => _glide.Bank;
        public float Heading { get; }
        public float Stall01 => _glide.Stall01;
        public bool IsSpinning => _glide.IsSpinning;
        public bool IsFolded => _glide.IsFolded;
        public int Coins => _progress.Coins;
        public int RunCoins { get; }
        public int Gates { get; }
    }
}
