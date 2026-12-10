using System;
using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public class EndlessRun
    {
        private readonly HangarProgress _progress;
        private float _lift;

        public EndlessRun(HangarProgress progress)
        {
            _progress = progress;
        }

        public float Distance { get; private set; }
        public int Coins { get; private set; }
        public bool IsFinished { get; private set; }
        public GlideState State { get; private set; }

        public void RecordFlight(GlideState state, float lift)
        {
            State = state;
            _lift = lift;
            Distance = Math.Max(Distance, state.Position.Z);
        }

        public void ReceivePickups(int coins)
        {
            Coins += coins;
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
            return new RunFrame(phase, _progress, State, Distance, Coins, _lift);
        }
    }
}
