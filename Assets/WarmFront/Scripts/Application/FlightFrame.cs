namespace WarmFront.Application
{
    public readonly struct FlightFrame
    {
        public FlightFrame(FlightPhase phase, int courseIndex, string courseName, int gatesPassed, int gateCount,
            float seconds, float bestSeconds, float speed, float altitude, float lift, bool isFolded, bool isNewBest,
            float timeDelta, float targetX, float targetY)
        {
            Phase = phase;
            CourseIndex = courseIndex;
            CourseName = courseName;
            GatesPassed = gatesPassed;
            GateCount = gateCount;
            Seconds = seconds;
            BestSeconds = bestSeconds;
            Speed = speed;
            Altitude = altitude;
            Lift = lift;
            IsFolded = isFolded;
            IsNewBest = isNewBest;
            TimeDelta = timeDelta;
            TargetX = targetX;
            TargetY = targetY;
        }

        public FlightPhase Phase { get; }
        public int CourseIndex { get; }
        public string CourseName { get; }
        public int GatesPassed { get; }
        public int GateCount { get; }
        public float Seconds { get; }
        public float BestSeconds { get; }
        public float Speed { get; }
        public float Altitude { get; }
        public float Lift { get; }
        public bool IsFolded { get; }
        public bool IsNewBest { get; }
        public float TimeDelta { get; }
        public float TargetX { get; }
        public float TargetY { get; }
    }
}
