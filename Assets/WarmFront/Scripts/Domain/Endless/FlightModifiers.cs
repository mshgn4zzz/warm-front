using System;

namespace WarmFront.Domain.Endless
{
    public readonly struct FlightModifiers
    {
        private readonly float _mass;
        private readonly float _lift;
        private readonly float _drag;
        private readonly float _roll;
        private readonly float _pitch;
        private readonly float _fold;

        public FlightModifiers(float mass = 1f, float lift = 1f, float drag = 1f,
            float roll = 1f, float pitch = 1f, float fold = 1f)
        {
            _mass = RequirePositive(mass, nameof(mass));
            _lift = RequirePositive(lift, nameof(lift));
            _drag = RequirePositive(drag, nameof(drag));
            _roll = RequirePositive(roll, nameof(roll));
            _pitch = RequirePositive(pitch, nameof(pitch));
            _fold = RequirePositive(fold, nameof(fold));
        }

        public float Mass => ReadFactor(_mass);
        public float Lift => ReadFactor(_lift);
        public float Drag => ReadFactor(_drag);
        public float Roll => ReadFactor(_roll);
        public float Pitch => ReadFactor(_pitch);
        public float Fold => ReadFactor(_fold);

        private static float ReadFactor(float factor)
        {
            if (factor == 0f)
            {
                return 1f;
            }

            return factor;
        }

        private static float RequirePositive(float factor, string parameter)
        {
            if (float.IsFinite(factor) == false || factor <= 0f)
            {
                throw new ArgumentOutOfRangeException(parameter, "A flight modifier must be finite and positive.");
            }

            return factor;
        }
    }
}
