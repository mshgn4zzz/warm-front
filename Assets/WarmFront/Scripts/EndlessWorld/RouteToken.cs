using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public readonly struct RouteToken
    {
        private readonly Vector3 _center;
        private readonly Vector3 _normal;
        private readonly float _radius;

        public RouteToken(Vector3 center, Vector3 normal, float radius, bool isGate, int firstIndex, int indexCount)
        {
            _center = center;
            _normal = normal;
            _radius = radius;
            IsGate = isGate;
            FirstIndex = firstIndex;
            IndexCount = indexCount;
        }

        public Vector3 Center => _center;
        public bool IsGate { get; }
        public int FirstIndex { get; }
        public int IndexCount { get; }

        public bool Contains(Vector3 start, Vector3 end)
        {
            Vector3 travel = end - start;
            if (IsGate)
            {
                float distance = Vector3.Dot(_center - start, _normal);
                float crossing = Vector3.Dot(travel, _normal);
                if (Mathf.Abs(crossing) < 0.0001f)
                {
                    return false;
                }

                float fraction = distance / crossing;
                if (fraction < 0f || fraction > 1f)
                {
                    return false;
                }

                return (_center - start - travel * fraction).sqrMagnitude <= _radius * _radius;
            }

            float distanceAlongPath = Vector3.Dot(_center - start, travel);
            float closest = Mathf.Clamp01(distanceAlongPath / Mathf.Max(travel.sqrMagnitude, 0.0001f));
            return (_center - start - travel * closest).sqrMagnitude <= _radius * _radius;
        }
    }
}
