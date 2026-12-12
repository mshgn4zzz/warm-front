using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static void AddRiverScenery(LandscapeGeometry section, LandscapeMesh land)
        {
            section.AddRiverBridge(land);
            section.AddGardens(land);
            section.AddPagodas(land);
        }

        private void AddGardens(LandscapeMesh land)
        {
            Color bark = new Color32(86, 56, 76, 255);
            Color rose = new Color32(226, 64, 106, 255);
            Color pink = new Color32(255, 139, 165, 255);
            Color blush = new Color32(255, 219, 211, 255);
            for (int i = 0; i < 50; i++)
            {
                int side = GetSide(i);
                float z = _start + 18f + (i / 2) * 16.9f + Sample(i, 1320) * 10f;
                float distance = Mathf.Lerp(72f, 245f, Sample(i, 1321));
                float x = _layout.GetRoute(z).x + side * distance;
                float y = _layout.GetHeight(x, z);
                float size = Mathf.Lerp(7f, 20f, Sample(i, 1322));
                Vector3 root = new Vector3(x, y - 4f, z);
                AddBox(land, root + Vector3.up * (size * 0.63f), new Vector3(size * 0.22f, size * 1.4f,
                    size * 0.21f), bark);
                Color shade = Color.Lerp(rose, pink, Sample(i, 1326) * 0.66f);
                Color bloom = Color.Lerp(pink, blush, Sample(i, 1327));
                Vector3 crown = root + Vector3.up * (size * 0.91f);
                AddRock(land, crown, new Vector3(size, size * 1.24f, size), shade, bloom, blush, i + 218);
                if (i % 3 != 0)
                {
                    Vector3 branch = crown + new Vector3(-side * 0.76f, -0.15f, 0.02f) * size;
                    AddRock(land, branch, Vector3.one * (size * 0.65f), shade, bloom, blush, i + 330);
                }
            }
        }

        private void AddRiverBridge(LandscapeMesh land)
        {
            float z = _start + Mathf.Lerp(185f, 304f, Sample(0, 1337));
            Vector3 center = new Vector3(_layout.GetRoute(z).x, 0f, z);
            Color lacquer = new Color32(223, 40, 35, 255);
            Color charcoal = new Color32(40, 50, 67, 255);
            Color amber = new Color32(255, 205, 103, 255);
            const int Segments = 16;
            for (int i = 0; i < Segments; i++)
            {
                float a = i * 2f / Segments - 1f;
                float b = (i + 1) * 2f / Segments - 1f;
                Vector3 left = center + new Vector3(a * 116f, 32f - a * a * 16f, 0f);
                Vector3 right = center + new Vector3(b * 116f, 32f - b * b * 16f, 0f);
                Vector3 span = Vector3.forward * 7f;
                land.AddQuad(left - span, left + span, right + span, right - span, charcoal, LandscapeMesh.Stone);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 start = left + span * side;
                    Vector3 end = right + span * side;
                    Vector3 apron = Vector3.down * 4f;
                    Vector3 rail = Vector3.up * 3f;
                    land.AddTwoSidedQuad(start, end, end + apron, start + apron, lacquer, LandscapeMesh.Stone);
                    land.AddTwoSidedQuad(start + rail, end + rail, end + rail * 0.6f, start + rail * 0.6f,
                        lacquer, LandscapeMesh.Stone);
                    AddBox(land, start + Vector3.up, new Vector3(1.7f, 8f, 1.7f), lacquer);
                    if (i % 4 == 2)
                    {
                        AddBox(land, new Vector3(start.x, start.y * 0.5f, start.z),
                            new Vector3(3.2f, start.y, 3.2f), lacquer);
                        AddBox(land, start + Vector3.up * 6f, new Vector3(3.8f, 4f, 3.8f), amber, LandscapeMesh.Lamp);
                    }
                }
            }
        }

        private void AddPagodas(LandscapeMesh land)
        {
            Color ink = new Color32(24, 55, 74, 255);
            Color tile = new Color32(28, 99, 110, 255);
            Color pillars = new Color32(209, 43, 36, 255);
            Color paper = new Color32(255, 220, 159, 255);
            Color gold = new Color32(255, 184, 54, 255);
            for (int i = 0; i < 4; i++)
            {
                float z = _start + 68f + i * 104f + Sample(i, 1341) * 40f;
                float x = _layout.GetRoute(z).x + GetSide(i) * Mathf.Lerp(110f, 262f, Sample(i, 1340));
                Vector3 center = new Vector3(x, _layout.GetHeight(x, z), z);
                int floors = 3 + Mathf.FloorToInt(Sample(i, 1343) * 3f);
                AddBox(land, center + Vector3.down * 5f, new Vector3(49f, 22f, 48f), ink);
                for (int floor = 0; floor < floors; floor++)
                {
                    float width = 29f - floor * 3f;
                    Vector3 level = center + Vector3.up * (17f + floor * 22f);
                    AddBox(land, level, new Vector3(width, 23f, width), pillars);
                    AddBox(land, level, new Vector3(width + 0.6f, 9f, width + 0.6f), paper, LandscapeMesh.Lamp);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 trim = new Vector3(width * side * 0.44f, 0f, -width * 0.51f);
                        AddBox(land, level + trim, new Vector3(2f, 20f, 2f), pillars);
                    }

                    Vector3 roof = level + Vector3.up * 8f;
                    float radius = width * 0.86f;
                    for (int face = 0; face < 4; face++)
                    {
                        Quaternion turn = Quaternion.Euler(0f, face * 90f, 0f);
                        Vector3 a = turn * new Vector3(-radius, 0f, -radius);
                        Vector3 b = turn * new Vector3(radius, 0f, -radius);
                        Vector3 ridge = roof + Vector3.up * 9f;
                        Vector3 middle = roof + (a + b) * 0.5f;
                        Vector3 bend = roof + Vector3.up * 4f;
                        land.AddQuad(bend + a, ridge + a * 0.41f, ridge + (a + b) * 0.205f, middle,
                            tile, LandscapeMesh.Stone);
                        land.AddQuad(middle, ridge + (a + b) * 0.205f, ridge + b * 0.41f, bend + b,
                            ink, LandscapeMesh.Stone);
                        land.AddTriangle(bend + a, middle, roof, ink, LandscapeMesh.Stone);
                        land.AddTriangle(middle, bend + b, roof, ink, LandscapeMesh.Stone);
                        AddBox(land, bend + a, Vector3.one * 2.4f, gold, LandscapeMesh.Lamp);
                    }
                }

                Vector3 pinnacle = center + Vector3.up * (16f + 22f * floors);
                AddBox(land, pinnacle - Vector3.up * 4f, new Vector3(15f, 3f, 15f), tile);
                AddDrum(land, pinnacle, 3.5f, 0.48f, 25f, gold);
            }
        }
    }
}
