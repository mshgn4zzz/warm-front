using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public static class GroundProfiles
    {
        public static float ReadFields(float clearance, float broad, float detail)
        {
            return 7f + broad * 25f + detail * 9f;
        }

        public static float ReadGlacier(float clearance, float broad, float detail)
        {
            float valley = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(34f, 240f, clearance));
            return 20f + detail * 15f + valley * (broad * 115f + 32f);
        }

        public static float ReadMesa(float clearance, float broad, float detail)
        {
            return 8f + Mathf.Abs(0.5f - broad) * 63f + detail * 17f;
        }

        public static float ReadSea(float clearance, float broad, float detail)
        {
            return -14f + detail * 3f;
        }

        public static float ReadCanyon(float clearance, float broad, float detail)
        {
            float slope = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(50f, 350f, clearance));
            return 5f + detail * 9f + slope * (broad * 152f + 41f);
        }

        public static float ReadRiver(float clearance, float broad, float detail)
        {
            float bank = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(28f, 88f, clearance));
            float hills = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(88f, 368f, clearance));
            return Mathf.Lerp(-9f, 12f + detail * 13f + hills * (broad * 141f + 31f), bank);
        }

        public static Color ShadeFields(float height, float sample, float patch)
        {
            Color sage = new Color32(150, 195, 72, 255);
            if (patch > 0.69f)
            {
                return Color.Lerp(sage, new Color32(255, 181, 39, 255), sample * 0.45f + 0.40f);
            }

            return Color.Lerp(new Color32(28, 147, 94, 255), sage, sample);
        }

        public static Color ShadeIce(float height, float sample, float patch)
        {
            return Color.Lerp(new Color32(92, 176, 213, 255), new Color32(236, 252, 255, 255), sample);
        }

        public static Color ShadeSand(float height, float sample, float patch)
        {
            return Color.Lerp(new Color32(234, 88, 42, 255), new Color32(255, 208, 112, 255), sample);
        }

        public static Color ShadeSeabed(float height, float sample, float patch)
        {
            return Color.Lerp(new Color32(39, 114, 132, 255), new Color32(67, 161, 159, 255), sample);
        }

        public static Color ShadeCanyon(float height, float sample, float patch)
        {
            Color canyon = Color.Lerp(new Color32(34, 157, 125, 255), new Color32(149, 187, 130, 255), sample);
            float elevation = Mathf.InverseLerp(30f, 165f, height);
            return Color.Lerp(canyon, new Color32(224, 138, 104, 255), elevation);
        }

        public static Color ShadeRiver(float height, float sample, float patch)
        {
            Color leaves = Color.Lerp(new Color32(58, 130, 127, 255), new Color32(166, 205, 127, 255), sample);
            float beach = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 19f, height));
            return Color.Lerp(leaves, new Color32(254, 211, 165, 255), beach);
        }
    }
}
