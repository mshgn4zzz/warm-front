using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static void AddCalderaScenery(LandscapeGeometry section, LandscapeMesh land)
        {
            Color basalt = new Color32(39, 38, 72, 255);
            Color rock = new Color32(77, 61, 93, 255);
            Color ember = new Color32(255, 81, 29, 255);
            section.AddNeedles(land, basalt, rock, new Color32(155, 74, 69, 255));
            Vector3 summit = section.GetSummit();
            Vector3 foot = new Vector3(summit.x, -6f, summit.z);
            section.AddCone(land, foot, SummitWidth, summit.y - foot.y, 8);
            for (int i = 0; i < 8; i++)
            {
                float z = section._start + Mathf.Lerp(68f, 372f, section.Sample(i, 1392));
                int side = GetSide(i);
                float width = Mathf.Lerp(66f, 156f, section.Sample(i, 1393));
                float height = Mathf.Lerp(85f, 264f, section.Sample(i, 1395));
                float across = Mathf.Lerp(140f, 421f, section.Sample(i, 1394));
                float x = section._layout.GetRoute(z).x + side * across;
                x = section.KeepClearOfRoute(x, z, width, width, side);
                Vector3 center = new Vector3(x, -6f, z);
                section.AddCone(land, center, width, height, i);
            }

            for (int i = 0; i < 22; i++)
            {
                int side = GetSide(i);
                float z = section._start + Mathf.Lerp(26f, 424f, section.Sample(i, 1396));
                float x = section._layout.GetRoute(z).x + side * Mathf.Lerp(60f, 145f, section.Sample(i, 1397));
                Vector3 center = new Vector3(x, 0.05f, z);
                float width = Mathf.Lerp(10f, 26f, section.Sample(i, 1400));
                float height = Mathf.Lerp(14f, 104f, section.Sample(i, 1399));
                AddDrum(land, center + Vector3.up * (height * 0.5f), width, width * 0.84f, height, basalt);
                AddDrum(land, center + Vector3.up * height, width * 0.85f, width * 0.83f, 3f, ember,
                    LandscapeMesh.Lava);
                AddDrum(land, center + Vector3.up * (height + 5.2f), width * 0.91f, width * 0.87f, 7.6f, rock);
                AddSurf(land, center, width * 0.92f, width * 0.92f, new Color32(166, 207, 220, 255));
            }
        }

        private void AddCone(LandscapeMesh land, Vector3 center, float width, float height, int index)
        {
            int first = land.VertexCount;
            Color obsidian = new Color32(39, 37, 74, 255);
            Color slate = new Color32(92, 63, 84, 255);
            Color red = new Color32(189, 48, 34, 255);
            Color lava = new Color32(255, 92, 20, 255);
            Color honey = new Color32(255, 195, 59, 255);
            const int Sides = 10;
            const float Angle = 360f / Sides;
            Vector3 peak = center + Vector3.up * height;
            Vector3 low = center + Vector3.up * (height * 0.31f);
            Vector3 high = center + Vector3.up * (height * 0.74f);
            for (int slice = 0; slice < Sides; slice++)
            {
                int key = index * Sides + slice;
                Vector3 a = Quaternion.Euler(0f, -slice * Angle, 0f) * Vector3.right * width;
                Vector3 b = Quaternion.Euler(0f, -(slice + 1) * Angle, 0f) * Vector3.right * width;
                Vector3 edgeA = peak + a * 0.165f - Vector3.up * (Sample(key, 1426) * 5.7f);
                int next = index * Sides + (slice + 1) % Sides;
                Vector3 edgeB = peak + b * 0.165f - Vector3.up * (Sample(next, 1426) * 5.7f);
                Vector3 rimA = edgeA + a * 0.032f - Vector3.up * 3.8f;
                Vector3 rimB = edgeB + b * 0.032f - Vector3.up * 3.8f;
                Color rock = Color.Lerp(obsidian, slate, Sample(key, 1420));
                land.AddQuad(center + a, low + a * 0.63f, low + b * 0.63f, center + b, rock, LandscapeMesh.Stone);
                land.AddQuad(low + a * 0.63f, high + a * 0.34f, high + b * 0.34f, low + b * 0.63f,
                    Color.Lerp(rock, red, 0.46f), LandscapeMesh.Stone);
                land.AddQuad(high + a * 0.34f, rimA, rimB, high + b * 0.34f, red, LandscapeMesh.Stone);
                land.AddQuad(rimA, edgeA, edgeB, rimB, lava, LandscapeMesh.Lava);
                land.AddTriangle(edgeA, peak - Vector3.up * 5f, edgeB, honey, LandscapeMesh.Lava);
                if (slice % 3 != 1 && Sample(key, 1422) < 0.46f)
                {
                    continue;
                }

                Vector3 from = Vector3.Lerp(rimA, rimB, 0.52f) + (a + b) * 0.003f;
                Vector3 bend = high + Vector3.Lerp(a, b, Sample(key, 1423)) * 0.356f;
                Vector3 split = low + Vector3.Lerp(a, b, Sample(key, 1424)) * 0.65f;
                Vector3 pool = center + Vector3.Lerp(a, b, 0.62f) * 1.02f;
                Vector3 stream = (b - a).normalized * Mathf.Lerp(1.05f, 2.8f, Sample(key, 1425));
                Vector3 neck = stream * 0.54f;
                land.AddQuad(bend - stream, from - neck, from + neck, bend + stream, honey, LandscapeMesh.Lava);
                land.AddQuad(split - neck, bend - stream, bend + stream, split + neck, lava, LandscapeMesh.Lava);
                land.AddTriangle(split - neck, split + neck, pool, lava, LandscapeMesh.Lava);
            }

            land.MarkObstacle(first);
        }
    }
}
