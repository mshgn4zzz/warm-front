using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public readonly struct GlideState
    {
        public GlideState(Vector3 position, Vector3 velocity, Vector3 forward, Vector3 up,
            float bank, float speed, float wingFold, FlightPressure pressure = default)
        {
            Position = position;
            Velocity = velocity;
            Forward = forward;
            Up = up;
            Bank = bank;
            Speed = speed;
            WingFold = wingFold;
            Pressure = pressure;
            IsFolded = wingFold >= 0.5f;
        }

        public Vector3 Position { get; }
        public Vector3 Velocity { get; }
        public Vector3 Forward { get; }
        public Vector3 Up { get; }
        public float Bank { get; }
        public float Speed { get; }
        public float WingFold { get; }
        public FlightPressure Pressure { get; }
        public bool IsFolded { get; }
    }
}
