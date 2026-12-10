using System;
using System.Numerics;

namespace WarmFront.Domain
{
    public readonly struct ThermalVolume
    {
        public ThermalVolume(Vector3 center, Vector3 halfExtents, float strength)
        {
            if (halfExtents.X <= 0f || halfExtents.Y <= 0f || halfExtents.Z <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(halfExtents));
            }

            Center = center;
            HalfExtents = halfExtents;
            Strength = Math.Clamp(strength, 0f, 1f);
        }

        public Vector3 Center { get; }
        public Vector3 HalfExtents { get; }
        public float Strength { get; }

        public float Sample(Vector3 position)
        {
            Vector3 local = Vector3.Abs(position - Center) / HalfExtents;
            float proximity = MathF.Max(local.X, MathF.Max(local.Y, local.Z));
            float fade = Math.Clamp((1f - proximity) * 4f, 0f, 1f);
            return Strength * fade * fade * (3f - 2f * fade);
        }
    }
}
