using System;

namespace WarmFront.Domain
{
    public readonly struct FlightControl
    {
        public FlightControl(float steering, float pitch, bool isFoldHeld)
        {
            Steering = Math.Clamp(steering, -1f, 1f);
            Pitch = Math.Clamp(pitch, -1f, 1f);
            IsFoldHeld = isFoldHeld;
        }

        public float Steering { get; }
        public float Pitch { get; }
        public bool IsFoldHeld { get; }
    }
}
