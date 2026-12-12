using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public readonly struct GliderSweep
    {
        private const float BodyRadius = 0.79f;
        private const float BodyHalfLength = 2.14f;
        private const float WingRadius = 0.41f;

        private readonly Vector3 _forward;
        private readonly Vector3 _leftBefore;
        private readonly Vector3 _left;
        private readonly Vector3 _rightBefore;
        private readonly Vector3 _right;

        public GliderSweep(Vector3 start, Vector3 end, Vector3 forward, Vector3 leftBefore, Vector3 left,
            Vector3 rightBefore, Vector3 right)
        {
            Start = start;
            Position = end;
            _forward = forward;
            _leftBefore = leftBefore;
            _left = left;
            _rightBefore = rightBefore;
            _right = right;
        }

        public Vector3 Start { get; }
        public Vector3 Position { get; }

        public bool IsTouching(Vector3 previous, Vector3 point, Quaternion rotation, Vector3 halfSize)
        {
            Quaternion inverse = Quaternion.Inverse(rotation);
            Vector3 start = inverse * (Start - previous);
            Vector3 end = inverse * (Position - point);
            Vector3 nose = inverse * _forward * BodyHalfLength;
            Vector3 body = halfSize + Vector3.one * BodyRadius;
            if (IsCrossing(start - nose, end + nose, body) || IsCrossing(start + nose, end + nose, body) ||
                IsCrossing(end - nose, end + nose, body))
            {
                return true;
            }

            Vector3 wing = halfSize + new Vector3(WingRadius, WingRadius, 0.86f);
            return IsTouchingWing(start, end, inverse * (_leftBefore - previous), inverse * (_left - point), wing) ||
                IsTouchingWing(start, end, inverse * (_rightBefore - previous), inverse * (_right - point), wing);
        }

        private static bool IsTouchingWing(Vector3 start, Vector3 end, Vector3 first, Vector3 last, Vector3 size)
        {
            return IsCrossing(end, last, size) || IsCrossing(first, last, size) ||
                IsCrossing((start + end) * 0.5f, (first + last) * 0.5f, size) || IsCrossing(start, first, size);
        }

        private static bool IsCrossing(Vector3 a, Vector3 b, Vector3 size)
        {
            Vector3 delta = b - a;
            float enter = 0f;
            float exit = 1f;
            return TryClipAxis(a.x, delta.x, size.x, ref enter, ref exit) &&
                TryClipAxis(a.y, delta.y, size.y, ref enter, ref exit) &&
                TryClipAxis(a.z, delta.z, size.z, ref enter, ref exit);
        }

        private static bool TryClipAxis(float origin, float delta, float edge, ref float enter, ref float exit)
        {
            if (Mathf.Abs(delta) < 0.00001f)
            {
                return Mathf.Abs(origin) <= edge;
            }

            float midpoint = -origin / delta;
            float extent = edge / Mathf.Abs(delta);
            enter = Mathf.Max(enter, midpoint - extent);
            exit = Mathf.Min(exit, midpoint + extent);
            return exit >= enter;
        }
    }
}
