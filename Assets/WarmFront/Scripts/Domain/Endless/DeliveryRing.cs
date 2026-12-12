using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public readonly struct DeliveryRing
    {
        public const float Radius = 18f;
        public const float RevealDistance = 388f;

        public DeliveryRing(Vector3 center)
        {
            Center = center;
        }

        public Vector3 Center { get; }

        public bool IsCrossed(Vector3 from, Vector3 to)
        {
            if (from.Z >= Center.Z || to.Z < Center.Z)
            {
                return false;
            }

            float time = (Center.Z - from.Z) / (to.Z - from.Z);
            Vector3 offset = Vector3.Lerp(from, to, time) - Center;
            return offset.X * offset.X + offset.Y * offset.Y <= Radius * Radius;
        }
    }
}
