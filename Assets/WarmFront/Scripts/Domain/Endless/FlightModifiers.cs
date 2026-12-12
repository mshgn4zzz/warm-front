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
        private readonly float _lateral;
        private readonly float _inertia;
        private readonly float _foldedDrag;

        public FlightModifiers(float mass = 1f, float lift = 1f, float drag = 1f,
            float roll = 1f, float pitch = 1f, float fold = 1f, float lateral = 1f, float inertia = 1f,
            float foldedDrag = 1f)
        {
            _mass = RequirePositive(mass, nameof(mass));
            _lift = RequirePositive(lift, nameof(lift));
            _drag = RequirePositive(drag, nameof(drag));
            _roll = RequirePositive(roll, nameof(roll));
            _pitch = RequirePositive(pitch, nameof(pitch));
            _fold = RequirePositive(fold, nameof(fold));
            _lateral = RequirePositive(lateral, nameof(lateral));
            _inertia = RequirePositive(inertia, nameof(inertia));
            _foldedDrag = RequirePositive(foldedDrag, nameof(foldedDrag));
        }

        public float Mass => ReadFactor(_mass);
        public float Lift => ReadFactor(_lift);
        public float Drag => ReadFactor(_drag);
        public float Roll => ReadFactor(_roll);
        public float Pitch => ReadFactor(_pitch);
        public float Fold => ReadFactor(_fold);
        public float Lateral => ReadFactor(_lateral);
        public float Inertia => ReadFactor(_inertia);
        public float FoldedDrag => ReadFactor(_foldedDrag);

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
