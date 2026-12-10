using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public static class LandscapeAir
    {
        private const float ThermalWidth = 44f;
        private const float ThermalDepth = 61f;
        private const float ThermalHeight = 120f;
        private const float AmbientLift = 0.13f;

        public static Vector3 ReadWind(Vector3 position)
        {
            float x = Mathf.Sin(position.z * 0.008f + position.y * 0.026f) * 2.7f;
            float z = 1.9f + Mathf.Cos(position.z * 0.004f - position.x * 0.039f) * 1.6f;
            return new Vector3(x, 0f, z);
        }

        public static float ReadLift(LandscapeLayout layout, Vector3 position)
        {
            int index = LandscapeLayout.GetLiftIndex(position.z);
            Vector3 center = layout.GetLiftCenter(index);
            float across = (position.x - center.x) / ThermalWidth;
            float along = (position.z - center.z) / ThermalDepth;
            float distance = Mathf.Sqrt(across * across + along * along);
            float floor = Mathf.InverseLerp(center.y - 74f, center.y - 39f, position.y);
            float ceiling = Mathf.InverseLerp(center.y + ThermalHeight, center.y + 46f, position.y);
            float thermal = (1f - Mathf.SmoothStep(0f, 1f, distance)) * floor * ceiling;
            return Mathf.Lerp(AmbientLift, 1f, thermal);
        }
    }
}
