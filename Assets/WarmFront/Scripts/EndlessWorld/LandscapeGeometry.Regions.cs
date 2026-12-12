using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static void AddCanyonScenery(LandscapeGeometry section, LandscapeMesh land)
        {
            section.AddMountains(land);
            section.AddNeedles(land, new Color32(39, 118, 126, 255), new Color32(53, 169, 135, 255),
                new Color32(167, 211, 92, 255));
            section.AddArch(land);
            section.AddFaultPass(land);
        }

        public static void AddFieldScenery(LandscapeGeometry section, LandscapeMesh land)
        {
            section.AddGroves(land);
            section.AddHamlets(land);
        }

        public static void AddOceanScenery(LandscapeGeometry section, LandscapeMesh land)
        {
            section.AddIslands(land);
            section.AddCoast(land);
        }

        public static void AddGlacierScenery(LandscapeGeometry section, LandscapeMesh land)
        {
            section.AddGlacier(land);
        }

        public static void AddMesaScenery(LandscapeGeometry section, LandscapeMesh land)
        {
            section.AddMesa(land);
        }

        public static void AddHarborScenery(LandscapeGeometry section, LandscapeMesh land)
        {
            section.AddHarbor(land);
        }

        public static Mesh CreateRotor()
        {
            LandscapeMesh draft = new LandscapeMesh();
            Color white = new Color32(252, 249, 218, 255);
            Color red = new Color32(248, 68, 44, 255);
            for (int blade = 0; blade < WindRotor.BladeCount; blade++)
            {
                Quaternion rotation = Quaternion.AngleAxis(blade * WindRotor.Spacing, Vector3.forward);
                Vector3 root = rotation * Vector3.up * 2f;
                Vector3 shoulder = rotation * Vector3.up * (WindRotor.Length - 6f);
                Vector3 end = rotation * Vector3.up * WindRotor.Length;
                Vector3 width = rotation * Vector3.right * WindRotor.HalfWidth;
                draft.AddTwoSidedQuad(root - width, root + width, shoulder + width * 0.7f,
                    shoulder - width * 0.7f, white, LandscapeMesh.Stone);
                draft.AddTwoSidedQuad(shoulder - width * 0.7f, shoulder + width * 0.7f,
                    end + width * 0.56f, end - width * 0.56f, red, LandscapeMesh.Stone);
            }

            AddBox(draft, Vector3.zero, new Vector3(6f, 6f, 6f), white);
            return draft.CreateMesh("Wind turbine rotor");
        }

        private void AddTurbineTowers(LandscapeMesh land)
        {
            Color chalk = new Color32(252, 240, 216, 255);
            Color vermilion = new Color32(234, 68, 51, 255);
            for (int i = 0; i < WindRotor.Count; i++)
            {
                Vector3 hub = _layout.GetTurbineHub(_chunk, i);
                Vector3 basePoint = new Vector3(hub.x, 0f, hub.z + 5f);
                AddBox(land, basePoint + Vector3.up * (hub.y * 0.5f), new Vector3(5f, hub.y, 5f), chalk);
                AddBox(land, hub + Vector3.forward * 5f, new Vector3(8f, 7f, 14f), vermilion);
                AddBox(land, basePoint + Vector3.up * (hub.y - 17f), new Vector3(5.4f, 6f, 5.4f), vermilion);
            }
        }

        private void AddGlacier(LandscapeMesh land)
        {
            Color blue = new Color32(31, 70, 141, 255);
            Color turquoise = new Color32(44, 188, 208, 255);
            Color snow = new Color32(229, 253, 255, 255);
            for (int i = 0; i < 32; i++)
            {
                int side = GetSide(i);
                float z = _start + 18f + Sample(i, 600) * 414f;
                float width = 17f + Sample(i, 601) * 46f;
                float height = 66f + Sample(i, 602) * 159f;
                float x = _layout.GetRoute(z).x + side * (60f + Sample(i, 604) * 306f);
                x = KeepClearOfRoute(x, z, width, width, side);
                Vector3 foot = new Vector3(x, _layout.GetHeight(x, z) - 30f, z);
                Vector3 tip = foot + new Vector3(width * side * 0.6f, height, 0f);
                int first = land.VertexCount;
                float snowline = Mathf.Lerp(0.49f, 0.76f, Sample(i, 610));
                for (int face = 0; face < 6; face++)
                {
                    Vector3 a = foot + Polar(face, width);
                    Vector3 b = foot + Polar(face + 1, width);
                    Vector3 c = Vector3.Lerp(a, tip, snowline);
                    Vector3 d = Vector3.Lerp(b, tip, snowline);
                    Color ice = Color.Lerp(blue, turquoise, Sample(i * 6 + face, 609));
                    land.AddQuad(a, c, d, b, ice, LandscapeMesh.Stone);
                    Vector3 lip = Vector3.Lerp(c, d, 0.55f) - Vector3.up * (0.095f * height);
                    lip += (a + b - foot * 2f) * 0.06f;
                    land.AddTriangle(c, d, lip, snow, LandscapeMesh.Stone);
                    land.AddTriangle(c, tip, d, snow, LandscapeMesh.Stone);
                }

                land.MarkObstacle(first);
            }
        }

        private static Vector3 Polar(int face, float radius)
        {
            float angle = Mathf.PI * face / 3f;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        }

        private void AddMesa(LandscapeMesh land)
        {
            Color rock = new Color32(152, 59, 52, 255);
            Color clay = new Color32(222, 97, 40, 255);
            Color ochre = new Color32(255, 187, 83, 255);
            Color sand = new Color32(255, 228, 149, 255);
            for (int i = 0; i < 19; i++)
            {
                int side = GetSide(i);
                float z = _start + Mathf.Lerp(30f, 421f, Sample(i, 615));
                float size = Mathf.Lerp(21f, 81f, Sample(i, 616));
                float x = _layout.GetRoute(z).x + side * (85f + Sample(i, 617) * 304f);
                x = KeepClearOfRoute(x, z, size, size, side);
                float height = Mathf.Lerp(58f, 215f, Sample(i, 618));
                Vector3 basePoint = new Vector3(x, _layout.GetHeight(x, z) - 17f, z);
                AddRock(land, basePoint, new Vector3(size, height, size), rock, clay, ochre, 610 + i);
                Vector3 cap = basePoint + Vector3.up * (height * 0.86f);
                AddRock(land, cap, new Vector3(size * 0.8f, 23f, size * 0.76f), rock, ochre, sand, 634 + i);
            }

            AddNeedles(land, rock, ochre, sand);
            Vector3 gate = _layout.GetCrossing(_chunk);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = new Vector3(gate.x + side * 57f, 0f, gate.z);
                for (int step = 0; step < 5; step++)
                {
                    Vector3 center = foot + Vector3.up * ((step + 0.5f) * gate.y / 5f);
                    Vector3 size = new Vector3(39f - 3f * step, gate.y / 5f + 0.1f, 34f - 2f * step);
                    AddBox(land, center, size, Color.Lerp(clay, rock, step * 0.18f));
                    AddBox(land, center + Vector3.up * (size.y * 0.45f),
                        new Vector3(size.x + 1f, 2f, size.z + 1f), ochre);
                }
            }

            AddBox(land, gate, new Vector3(157f, 9f, 23f), rock);
            AddBox(land, gate + Vector3.up * 5.5f, new Vector3(162f, 3f, 26f), sand);
            AddBox(land, gate - Vector3.up * 4.5f, new Vector3(153f, 2f, 24f), ochre);
        }

        private void AddHarbor(LandscapeMesh land)
        {
            Color deep = new Color32(28, 64, 97, 255);
            Color glass = new Color32(45, 154, 174, 255);
            Color concrete = new Color32(201, 218, 210, 255);
            Color gold = new Color32(255, 191, 70, 255);
            Color red = new Color32(240, 66, 53, 255);
            for (int i = 0; i < 40; i++)
            {
                int side = GetSide(i);
                float z = _start + Mathf.Lerp(17f, 430f, Sample(i, 651));
                float x = _layout.GetRoute(z).x + side * (98f + Sample(i, 652) * 302f);
                float size = 17f + Sample(i, 653) * 24f;
                x = KeepClearOfRoute(x, z, size + 27f, size, side);
                float height = 24f + Sample(i, 654) * 179f;
                Vector3 floor = new Vector3(x, 0f, z);
                AddBox(land, floor, new Vector3(size * 1.7f, 11f, size * 1.8f), deep);
                Color facade = Color.Lerp(deep, glass, Sample(i, 655));
                AddBox(land, floor + Vector3.up * (height * 0.5f), new Vector3(size, height, size), facade);
                int floorNumber = 0;
                for (float y = 16f; y < height; y += 16f)
                {
                    AddBox(land, floor + Vector3.up * y, new Vector3(size + 0.5f, 2.5f, size + 0.5f), concrete);

                    if (Sample(i * 16 + floorNumber, 1310) > 0.43f)
                    {
                        Vector3 window = floor + new Vector3(0f, y - 5f, -size * 0.5f);
                        AddBox(land, window, new Vector3(size * 0.77f, 3f, 0.45f), gold, LandscapeMesh.Lamp);
                    }

                    floorNumber++;
                }

                AddBox(land, floor + Vector3.up * height, new Vector3(size * 0.75f, 11f, size * 0.75f), gold);
            }

            Vector3 deck = _layout.GetCrossing(_chunk);
            for (int section = -1; section <= 1; section++)
            {
                Vector3 span = deck + Vector3.right * (section * 274f);
                AddBox(land, span, new Vector3(274f, 7f, 24f), deep);
                AddBox(land, span + Vector3.up * 3.5f, new Vector3(274f, 2f, 25f), gold);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float x = deck.x + side * 64f;
                float height = deck.y + 85f;
                AddBox(land, new Vector3(x, height / 2f, deck.z), new Vector3(15f, height, 19f), red);
                AddBox(land, new Vector3(x, height, deck.z), new Vector3(17f, 5f, 21f), concrete);
                AddBox(land, new Vector3(x, height + 4f, deck.z), new Vector3(5f, 4f, 5f), gold,
                    LandscapeMesh.Lamp);
                for (int n = 1; n <= 6; n++)
                {
                    float reach = n * 25f;
                    Vector3 top = new Vector3(x, height - 7f, deck.z - 9f);
                    Vector3 end = new Vector3(x + side * reach, deck.y, top.z);
                    land.AddTwoSidedQuad(top, top + Vector3.right * 2f, end + Vector3.right * 2f, end,
                        concrete, LandscapeMesh.Stone);
                }
            }
        }
    }
}
