using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public readonly struct ThermalVolume
    {
        public const float RadiusX = 44f;
        public const float RadiusZ = 61f;
        public const float Height = CeilingOffset - FloorOffset;

        private const float InletWidth = 0.4f;
        private const float InletStrength = 0.66f;
        private const float InletRise = 12f;
        private const float FloorOffset = -74f;
        private const float FullLiftFloorOffset = -39f;
        private const float FullLiftCeilingOffset = 46f;
        private const float CeilingOffset = 120f;

        public ThermalVolume(Vector3 center)
        {
            Center = center;
        }

        public Vector3 Center { get; }

        public float Floor => Center.y + FloorOffset;
        public float Ceiling => Center.y + CeilingOffset;

        public float ReadStrength(Vector3 position)
        {
            float across = (position.x - Center.x) / RadiusX;
            float along = (position.z - Center.z) / RadiusZ;
            float distance = Mathf.Sqrt(across * across + along * along);
            float main = (1f - Mathf.SmoothStep(0f, 1f, distance)) * ReadVerticalStrength(position.y);
            if (position.y >= Center.y + FullLiftFloorOffset || distance >= InletWidth)
            {
                return main;
            }

            float inlet = Mathf.SmoothStep(0f, InletStrength, position.y / InletRise);
            float falloff = Mathf.SmoothStep(1f, 0f, distance / InletWidth);
            return Mathf.Max(main, inlet * falloff);
        }

        public float ReadVerticalStrength(float height)
        {
            float floor = Mathf.InverseLerp(Floor, Center.y + FullLiftFloorOffset, height);
            float ceiling = Mathf.InverseLerp(Ceiling, Center.y + FullLiftCeilingOffset, height);
            return floor * ceiling;
        }
    }
}
