using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static Mesh CreateRecordPennant()
        {
            const float Surface = LandscapeMesh.Pennant;
            const int Columns = 6;
            const int Rows = 4;
            const float Square = 2.64f;
            LandscapeMesh mesh = new LandscapeMesh();
            Color ink = new Color32(20, 39, 68, 255);
            Color ivory = new Color32(255, 246, 212, 255);
            Color gold = new Color32(255, 178, 24, 255);
            AddBox(mesh, Vector3.down * 120f, new Vector3(0.7f, 245f, 0.7f), ink, PostalSurface);
            AddDrum(mesh, Vector3.up * 2.4f, 1.24f, 0.36f, 2.3f, gold, PostalSurface);
            for (int column = 0; column < Columns; column++)
            {
                float x = column * Square;
                for (int row = 0; row < Rows; row++)
                {
                    Color tile = ink;
                    if ((column + row) % 2 == 0)
                    {
                        tile = ivory;
                    }

                    Vector3 corner = new Vector3(x, -row * Square, -0.07f);
                    Vector3 edge = corner + Vector3.right * Square;
                    Vector3 down = Vector3.down * Square;
                    mesh.AddTwoSidedQuad(corner, edge, edge + down, corner + down, tile, Surface);
                }

                for (int edge = 0; edge <= 1; edge++)
                {
                    Vector3 a = new Vector3(x, 0.73f - (Rows * Square + 0.73f) * edge, -0.06f);
                    Vector3 b = a + Vector3.right * Square;
                    Vector3 strip = Vector3.down * 0.73f;
                    mesh.AddTwoSidedQuad(a, b, b + strip, a + strip, gold, Surface);
                }
            }

            return mesh.CreateMesh("Personal best flag");
        }

        private void AddPostalStation(LandscapeMesh land)
        {
            Color ink = new Color32(17, 44, 64, 255);
            Color paper = new Color32(255, 242, 207, 255);
            Color red = new Color32(220, 49, 37, 255);
            Color glass = new Color32(66, 153, 183, 255);
            Color light = new Color32(255, 209, 94, 255);
            Vector3 route = _layout.GetRoute(_start + LandscapeLayout.ChunkLength);
            float side = Mathf.Sign(_layout.Sample(_chunk, 1871) - 0.5f);
            if (_biome.IsFault)
            {
                side = Mathf.Sign(route.x - _layout.GetFaultPass(_chunk).x);
            }

            float x = route.x + side * 89f;
            float z = route.z - 7f;
            float ground = Mathf.Max(ReadSurface(x, z), 0f);
            float height = Mathf.Max(37f, route.y - ground - 20f);
            Vector3 basePoint = new Vector3(x, ground, z);
            Vector3 roof = basePoint + Vector3.up * height;
            AddDrum(land, basePoint + Vector3.down * 11f, 19.5f, 14f, 30f, ink);
            AddDrum(land, basePoint + Vector3.up * (height * 0.5f), 11f, 7.4f, height, paper);
            AddDrum(land, basePoint + Vector3.up * (height * 0.45f), 10.1f, 9.2f, height * 0.22f, red);
            AddDrum(land, roof, 8.7f, 13f, 4.5f, ink);
            AddDrum(land, roof + Vector3.up * 2.7f, 13.1f, 13.1f, 1.6f, red);
            AddDrum(land, roof + Vector3.up * 7f, 10.8f, 11.4f, 7.5f, glass);
            AddDrum(land, roof + Vector3.up * 11.4f, 13f, 12.7f, 2.2f, paper);
            AddDrum(land, roof + Vector3.up * 15f, 11.7f, 5f, 6f, red);
            AddDrum(land, roof + Vector3.up * 19.2f, 2.3f, 2.1f, 3f, light, LandscapeMesh.Lamp);
            for (int bar = -1; bar <= 1; bar++)
            {
                Vector3 edge = roof + new Vector3(bar * 6f, 7f, -9.48f);
                AddBox(land, edge, new Vector3(0.94f, 7.6f, 0.87f), ink, PostalSurface);
            }

            Vector3 pole = roof + new Vector3(-side * 9f, 11.5f, -4f);
            AddBox(land, pole + Vector3.up * 9f, new Vector3(0.75f, 19f, 0.75f), ink, PostalSurface);
            AddWindsock(land, pole + Vector3.up * 17f, -side, paper, red);
        }

        private static void AddWindsock(LandscapeMesh land, Vector3 start, float side, Color white, Color red)
        {
            Vector3 center = start;
            for (int section = 0; section < 5; section++)
            {
                Color paint = red;
                if (section % 2 == 1)
                {
                    paint = white;
                }

                float radius = 3.2f - 0.33f * section;
                Vector3 next = center + new Vector3(side * 4f, -0.5f - 0.25f * section, 0.9f);
                for (int facet = 0; facet < 6; facet++)
                {
                    Vector3 a = Quaternion.AngleAxis(facet * 60f, Vector3.right) * Vector3.up;
                    Vector3 b = Quaternion.AngleAxis((facet + 1) * 60f, Vector3.right) * Vector3.up;
                    land.AddTwoSidedQuad(center + a * radius, center + b * radius, next + b * (radius - 0.33f),
                        next + a * (radius - 0.33f), paint, PostalSurface);
                }

                center = next;
            }
        }
    }
}
