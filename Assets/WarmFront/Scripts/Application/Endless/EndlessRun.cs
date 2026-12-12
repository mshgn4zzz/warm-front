using System;
using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public class EndlessRun
    {
        private readonly HangarProgress _progress;
        private CoinStreak _streak;

        public EndlessRun(HangarProgress progress, RouteTicket ticket = default)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            _progress = progress;
            if (ticket.IsAssigned)
            {
                Post = new PostalFlight(progress.Journal, ticket);
            }
        }

        public PostalFlight Post { get; }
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

        public void AdvanceRoute(int column, float thermal, FlockPass pass, float seconds)
        {
            if (IsFinished || Post == null)
            {
                return;
            }

            Coins += Post.Advance(State, seconds, column, thermal, PickupChain, pass);
        }

        public bool TryHandoff(CourierContact contact)
        {
            if (IsFinished || Post == null || Post.TryHandoff(contact, out int reward) == false)
            {
                return false;
            }

            Coins += reward;
            return true;
        }

        public void Finish()
        {
            if (IsFinished)
            {
                return;
            }

            IsFinished = true;
            IsNewRecord = Distance > _progress.BestDistance;
            if (Post != null)
            {
                _progress.Journal.RecordDistance(Post.Route, Distance);
            }

            _progress.CompleteRun(Coins, Distance);
        }

        public RunFrame GetFrame(RunPhase phase, bool isFoldRequested = false)
        {
            DispatchFrame dispatch = default;
            if (Post != null)
            {
                dispatch = Post.ReadFrame();
            }

            return new RunFrame(phase, _progress, State, Distance, Coins, _streak, isFoldRequested, IsNewRecord,
                dispatch);
        }
    }
}
