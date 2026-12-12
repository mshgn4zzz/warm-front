using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public static class LandscapeAir
    {
        public static Vector3 ReadWind(Vector3 position)
        {
            float x = Mathf.Sin(position.z * 0.008f + position.y * 0.026f) * 2.7f;
            float z = 1.9f + Mathf.Cos(position.z * 0.004f - position.x * 0.039f) * 1.6f;
            return new Vector3(x, 0f, z);
        }

        public static float ReadLift(float strength)
        {
            return Mathf.Lerp(GlideEnergy.AmbientLift, 1f, strength);
        }

        public static float ReadThermalStrength(LandscapeLayout layout, Vector3 position)
        {
            int index = LandscapeLayout.GetLiftIndex(position.z);
            ThermalVolume volume = new ThermalVolume(layout.GetLiftCenter(index));
            return volume.ReadStrength(position);
        }
    }
}
