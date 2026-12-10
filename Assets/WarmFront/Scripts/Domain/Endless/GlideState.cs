using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public readonly struct GlideState
    {
        public GlideState(Vector3 position, Vector3 velocity, Vector3 forward, Vector3 up,
            float bank, float speed, float stall01, float wingFold, bool isSpinning,
            bool isRecovering = false)
        {
            Position = position;
            Velocity = velocity;
            Forward = forward;
            Up = up;
            Bank = bank;
            Speed = speed;
            Stall01 = stall01;
            WingFold = wingFold;
            IsSpinning = isSpinning;
            IsRecovering = isRecovering;
            IsFolded = wingFold >= 0.5f;
        }

        public Vector3 Position { get; }
        public Vector3 Velocity { get; }
        public Vector3 Forward { get; }
        public Vector3 Up { get; }
        public float Bank { get; }
        public float Speed { get; }
        public float Stall01 { get; }
        public float WingFold { get; }
        public bool IsSpinning { get; }
        public bool IsRecovering { get; }
        public bool IsFolded { get; }
    }
}
