using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        private const float SummitWidth = 65f;

        public static void AddSnowFlurries(LandscapeGeometry section, LandscapeMesh sky, WeatherMesh particles)
        {
            Color frost = new Color32(246, 254, 255, 255);
            Color powder = new Color32(154, 230, 255, 255);
            section.AddDrifts(particles, 195, frost, powder, 0.58f, 0.77f);
        }

        public static void AddPetals(LandscapeGeometry section, LandscapeMesh sky, WeatherMesh particles)
        {
            Color rose = new Color32(255, 94, 139, 255);
            Color ivory = new Color32(255, 230, 213, 255);
            section.AddDrifts(particles, 176, rose, ivory, 1.06f, 0.51f);
        }

        public static void AddVolcanicPlume(LandscapeGeometry section, LandscapeMesh sky,
            WeatherMesh particles)
        {
            Vector3 summit = section.GetSummit();
            Color ash = new Color32(83, 68, 109, 255);
            Color rim = new Color32(190, 130, 127, 255);
            Color lit = new Color32(255, 159, 97, 255);
            for (int i = 0; i < 5; i++)
            {
                float scale = 9f + i * 4.1f;
                Vector3 center = summit + new Vector3(i * i * 3.6f, 1f + i * 9f, i * 3f);
                for (int lobe = -1; lobe <= 1; lobe++)
                {
                    int key = 1460 + 3 * i + lobe;
                    Vector3 size = new Vector3(1f, 1.17f - 0.41f * Mathf.Abs(lobe), 0.86f) * scale;
                    Vector3 shift = new Vector3(lobe * 0.76f, section.Sample(key, 1464) * 0.27f, 0f) * scale;
                    Color warm = Color.Lerp(lit, ash, i * 0.35f);
                    section.AddRock(sky, center + shift, size, warm, Color.Lerp(warm, ash, 0.74f), rim,
                        key, LandscapeMesh.Vapor);
                }
            }

            Color sparks = new Color32(255, 137, 40, 255);
            Color hot = new Color32(255, 246, 139, 255);
            for (int i = 0; i < 76; i++)
            {
                float width = Mathf.Lerp(0.37f, 1.24f, section.Sample(i, 1491));
                Vector3 offset = new Vector3(Mathf.Lerp(-22f, 35f, section.Sample(i, 1492)),
                    Mathf.Lerp(2f, 51f, section.Sample(i, 1493)), Mathf.Lerp(-23f, 7f, section.Sample(i, 1494)));
                Color color = Color.Lerp(sparks, hot, section.Sample(i, 1495));
                particles.AddSpark(summit + offset, width, color);
            }
        }

        private Vector3 GetSummit()
        {
            float z = _start + Mathf.Lerp(354f, 410f, Sample(0, 1441));
            Vector3 route = _layout.GetRoute(z);
            int side = 1;
            if (route.x > _layout.GetRoute(_start).x)
            {
                side = -1;
            }

            float x = route.x + side * 79f;
            float elevation = Mathf.Lerp(137f, 171f, Sample(0, 1442));
            return new Vector3(KeepClearOfRoute(x, z, SummitWidth, SummitWidth, side), elevation, z);
        }

        private void AddDrifts(WeatherMesh particles, int count, Color shade, Color sunlit, float size, float aspect)
        {
            for (int i = 0; i < count; i++)
            {
                float z = _start + LandscapeLayout.ChunkLength * Sample(i, 1473);
                Vector3 center = _layout.GetRoute(z);
                center.x += GetSide(i) * Mathf.Lerp(7f, 112f, Sample(i, 1475));
                center.y += Mathf.Lerp(-56f, 76f, Sample(i, 1476));
                float span = Mathf.Lerp(0.36f, 1f, Sample(i, 1477)) * size;
                Quaternion turn = Quaternion.AngleAxis(Sample(i, 1478) * 180f, Vector3.forward);
                Vector3 width = turn * Vector3.right * span;
                Vector3 height = turn * Vector3.up * span * aspect;
                Color color = Color.Lerp(shade, sunlit, Sample(i, 1479));
                particles.AddFleck(center, width, height, color);
            }
        }
    }
}
