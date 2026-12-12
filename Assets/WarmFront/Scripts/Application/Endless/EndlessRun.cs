using System;
using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public class EndlessRun
    {
        private readonly HangarProgress _progress;
        private CoinStreak _streak;

        public EndlessRun(HangarProgress progress)
        {
            _progress = progress;
        }

        public float Distance { get; private set; }
        public float Boost => _streak.Strength;
        public int PickupChain => _streak.Chain;
        public int Coins { get; private set; }
        public bool IsFinished { get; private set; }
        public bool IsNewRecord { get; private set; }
        public GlideState State { get; private set; }

        public void RecordFlight(GlideState state)
        {
            State = state;
            Distance = Math.Max(Distance, state.Position.Z);
        }

        public void ReceivePickups(int coins, float seconds)
        {
            _streak = _streak.Advance(coins, seconds);
            Coins += coins;
        }

        public void Finish()
        {
            if (IsFinished)
            {
                return;
            }

            IsFinished = true;
            IsNewRecord = Distance > _progress.BestDistance;
            _progress.CompleteRun(Coins, Distance);
        }

        public RunFrame GetFrame(RunPhase phase, bool isFoldRequested = false)
        {
            return new RunFrame(phase, _progress, State, Distance, Coins, _streak, isFoldRequested, IsNewRecord);
        }
    }
}
