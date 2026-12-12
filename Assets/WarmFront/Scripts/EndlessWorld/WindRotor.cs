using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class WindRotor
    {
        public const int Count = 3;
        public const int BladeCount = 3;
        public const float Spacing = 360f / BladeCount;
        public const float Length = 37f;
        public const float HalfWidth = 2.4f;

        private const float ContactLength = Length * 0.88f;
        private const float ContactWidth = HalfWidth * 2f * 0.72f;

        private readonly Transform _rotor;
        private readonly Vector3 _center;
        private readonly float _rate;
        private readonly float _phase;

        public WindRotor(Transform rotor, Vector3 center, float phase, float rate)
        {
            _rotor = rotor;
            _center = center;
            _rotor.position = center;
            _phase = phase;
            _rate = rate;
        }

        public void Advance(float elapsed)
        {
            _rotor.localRotation = Quaternion.AngleAxis(_phase + _rate * elapsed, Vector3.forward);
        }

        public bool TryHit(Vector3 start, Vector3 end, float radius, out float fraction)
        {
            fraction = float.PositiveInfinity;
            if (Mathf.Max(start.z, end.z) < _center.z - radius - 3f ||
                Mathf.Min(start.z, end.z) > _center.z + radius + 3f)
            {
                return false;
            }

            Quaternion inverse = Quaternion.Inverse(_rotor.rotation);
            Vector3 from = inverse * (start - _center);
            Vector3 travel = inverse * (end - start);
            float distance = travel.magnitude;
            Vector3 padding = Vector3.one * (radius * 2f);
            Bounds hub = new Bounds(Vector3.zero, Vector3.one * 5f + padding);
            fraction = Sweep(hub, from, travel, distance);
            Bounds blade = new Bounds(Vector3.up * (ContactLength * 0.5f),
                new Vector3(ContactWidth, ContactLength, 0.52f) + padding);
            Quaternion next = Quaternion.AngleAxis(-Spacing, Vector3.forward);
            for (int index = 0; index < BladeCount; index++)
            {
                fraction = Mathf.Min(fraction, Sweep(blade, from, travel, distance));
                from = next * from;
                travel = next * travel;
            }

            return fraction <= 1f;
        }

        private static float Sweep(Bounds bounds, Vector3 from, Vector3 travel, float distance)
        {
            if (bounds.Contains(from))
            {
                return 0f;
            }

            if (distance > 0.0001f && bounds.IntersectRay(new Ray(from, travel), out float hit))
            {
                return hit / distance;
            }

            return float.PositiveInfinity;
        }
    }
}
