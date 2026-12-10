using System;
using System.Numerics;
using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public class EndlessRun
    {
        private const int RingReward = 2;

        private readonly HangarProgress _progress;
        private readonly EndlessGlider _glider;

        public EndlessRun(HangarProgress progress, Vector3 spawn, GlideTuning tuning)
        {
            _progress = progress;
            _glider = new EndlessGlider(spawn, tuning);
        }

        public float Distance { get; private set; }
        public int Coins { get; private set; }
        public int Gates { get; private set; }
        public bool IsFinished { get; private set; }
        public GlideState State => _glider.State;

        public void Advance(GlideInput input, Vector3 wind, float lift, float seconds)
        {
            if (IsFinished)
            {
                return;
            }

            _glider.Step(input, wind, lift, seconds);
            Distance = Math.Max(Distance, State.Position.Z);
        }

        public void ReceivePickups(int coins, int gates)
        {
            Coins += coins + gates * RingReward;
            Gates += gates;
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
            return new RunFrame(phase, _progress, State, Distance, Coins, Gates);
        }
    }
}
