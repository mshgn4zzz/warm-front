using System;
using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public class EndlessRun
    {
        public const int CoinsPerBoost = 3;
        private const float BoostSeconds = 3f;

        private readonly HangarProgress _progress;

        private float _lift;
        private float _boostTime;
        private string _region;

        public EndlessRun(HangarProgress progress)
        {
            _progress = progress;
        }

        public float Distance { get; private set; }
        public float Boost => _boostTime / BoostSeconds;
        public int Coins { get; private set; }
        public bool IsFinished { get; private set; }
        public GlideState State { get; private set; }

        public void RecordFlight(GlideState state, float lift, string region)
        {
            State = state;
            _region = region;
            _lift = lift;
            Distance = Math.Max(Distance, state.Position.Z);
        }

        public void ReceivePickups(int coins, float seconds)
        {
            _boostTime = Math.Max(0f, _boostTime - seconds);
            int previous = Coins / CoinsPerBoost;
            Coins += coins;
            if (Coins / CoinsPerBoost > previous)
            {
                _boostTime = BoostSeconds;
            }
        }

        public void Finish()
        {
            if (IsFinished)
            {
                return;
            }

            IsFinished = true;
            _progress.CompleteRun(Coins, Distance);
        }

        public RunFrame GetFrame(RunPhase phase)
        {
            return new RunFrame(phase, _progress, State, Distance, Coins, _lift, Boost, _region);
        }
    }
}
