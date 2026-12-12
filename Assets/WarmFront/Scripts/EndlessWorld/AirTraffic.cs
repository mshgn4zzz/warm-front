using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class AirTraffic
    {
        private readonly Transform _transform;
        private readonly Vector3 _origin;
        private readonly float _phase;
        private readonly float _swing;
        private readonly float _frequency;
        private readonly Vector3 _envelope = new Vector3(10.7f, 13.1f, 10.7f);
        private readonly Vector3 _basket = new Vector3(2.5f, 1.35f, 2.1f);

        public AirTraffic(Transform target, Vector3 origin, float phase, float swing, float frequency)
        {
            _transform = target;
            _origin = origin;
            _phase = phase;
            _swing = swing;
            _frequency = frequency;
        }

        public void Advance(float elapsed)
        {
            float angle = elapsed * _frequency + _phase;
            Vector3 offset = new Vector3(Mathf.Sin(angle) * _swing, Mathf.Sin(angle * 1.24f) * 13f,
                Mathf.Cos(angle * 0.73f) * 9f);
            _transform.localPosition = _origin + offset;
            _transform.localRotation = Quaternion.Euler(0f, angle * 9f, Mathf.Sin(angle) * 4f);
        }

        public bool TryHit(Vector3 start, Vector3 end, float radius, out float fraction)
        {
            const float BasketDrop = 19.2f;
            Quaternion inverse = Quaternion.Inverse(_transform.rotation);
            Vector3 from = inverse * (start - _transform.position);
            Vector3 travel = inverse * (end - start);
            Vector3 padding = Vector3.one * radius;
            float envelope = GetHitFraction(from, travel, _envelope + padding);
            float basket = GetHitFraction(from + Vector3.up * BasketDrop, travel, _basket + padding);
            fraction = Mathf.Min(envelope, basket);
            return fraction <= 1f;
        }

        private static float GetHitFraction(Vector3 offset, Vector3 travel, Vector3 bounds)
        {
            Vector3 scale = new Vector3(1f / bounds.x, 1f / bounds.y, 1f / bounds.z);
            Vector3 localStart = Vector3.Scale(offset, scale);
            Vector3 localTravel = Vector3.Scale(travel, scale);
            float outside = localStart.sqrMagnitude - 1f;
            if (outside <= 0f)
            {
                return 0f;
            }

            float range = localTravel.sqrMagnitude;
            float angle = Vector3.Dot(localStart, localTravel);
            float discriminant = angle * angle - range * outside;
            if (range < 0.000001f || angle >= 0f || discriminant < 0f)
            {
                return float.PositiveInfinity;
            }

            return (-angle - Mathf.Sqrt(discriminant)) / range;
        }
    }
}
