using System;
using System.Numerics;

namespace WarmFront.Domain
{
    public readonly struct RouteGate
    {
        public RouteGate(Vector3 center, float halfWidth, float halfHeight)
        {
            if (float.IsFinite(halfWidth) == false || float.IsFinite(halfHeight) == false
                || halfWidth <= 0f || halfHeight <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(halfWidth));
            }

            Center = center;
            HalfWidth = halfWidth;
            HalfHeight = halfHeight;
        }

        public Vector3 Center { get; }
        public float HalfWidth { get; }
        public float HalfHeight { get; }

        public bool Contains(Vector3 point)
        {
            return MathF.Abs(point.X - Center.X) <= HalfWidth && MathF.Abs(point.Y - Center.Y) <= HalfHeight;
        }
    }
}
