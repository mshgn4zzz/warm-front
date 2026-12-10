using System.Numerics;

namespace WarmFront.Domain
{
    public readonly struct FlightState
    {
        public FlightState(Vector3 position, Vector3 velocity, float wingFold, float bank, float pitch)
        {
            Position = position;
            Velocity = velocity;
            WingFold = wingFold;
            Bank = bank;
            Pitch = pitch;
        }

        public Vector3 Position { get; }
        public Vector3 Velocity { get; }
        public float WingFold { get; }
        public float Bank { get; }
        public float Pitch { get; }
        public float Speed => Velocity.Z;
        public bool IsFolded => WingFold >= 0.75f;
    }
}
