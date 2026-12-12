namespace WarmFront.Application.Endless
{
    public readonly struct DispatchFrame
    {
        public DispatchFrame(PostalFlight flight, int remaining, DispatchSignal signal, int gap)
        {
            Signal = signal;
            IsDaily = flight.Route.IsDaily;
            Day = flight.Route.Day;
            Destination = flight.Destination;
            Remaining = remaining;
            Express = flight.Express;
            Delivered = flight.Delivered;
            Gap = gap;
            RouteBest = flight.RouteBest;
            Reward = flight.LastReward;
            IsCaught = flight.Chase.IsCaught;
            IsTraceReward = flight.IsTraceReward;
        }

        public DispatchSignal Signal { get; }
        public bool IsDaily { get; }
        public int Day { get; }
        public int Destination { get; }
        public int Remaining { get; }
        public int Express { get; }
        public int Delivered { get; }
        public int Gap { get; }
        public int RouteBest { get; }
        public int Reward { get; }
        public bool IsCaught { get; }
        public bool IsTraceReward { get; }
    }
}
