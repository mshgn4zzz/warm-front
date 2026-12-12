using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static Mesh CreatePostalRing()
        {
            const float Radius = DeliveryRing.Radius;
            LandscapeMesh mesh = new LandscapeMesh();
            Color ink = new Color32(31, 47, 74, 255);
            Color brass = new Color32(255, 158, 18, 255);
            Color light = new Color32(255, 233, 109, 255);
            Color red = new Color32(239, 53, 38, 255);
            Color paper = new Color32(255, 248, 222, 255);
            Color blue = new Color32(24, 126, 181, 255);
            AddRingBand(mesh, Radius, Radius + 2.71f, -0.83f, 0.62f, ink, ink);
            AddRingBand(mesh, Radius + 0.25f, Radius + 2.42f, 0.66f, 0.82f, light, brass);
            AddRingBand(mesh, Radius + 0.84f, Radius + 2.36f, 0.85f, 0.94f, paper, red);
            AddRingBand(mesh, Radius + 0.59f, Radius + 0.83f, 0.83f, 0.96f, ink, ink);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 shoulder = Vector3.right * (Radius + 1.42f) * side;
                AddRoundel(mesh, shoulder + Vector3.back, 2.64f, ink);
                AddRoundel(mesh, shoulder + Vector3.back * 1.12f, 2.24f, brass);
                AddRoundel(mesh, shoulder + Vector3.back * 1.24f, 1.66f, paper);
                AddRoundel(mesh, shoulder + Vector3.back * 1.36f, 0.94f, blue);
                for (int feather = 0; feather < 3; feather++)
                {
                    float reach = 9.84f - feather * 1.95f;
                    Vector3 root = shoulder + new Vector3(1.11f * side, 2.48f - 2.05f * feather, 0f);
                    Vector3 tip = root + new Vector3(side * reach, 2.6f - feather * 0.86f, 0.86f);
                    Vector3 lower = tip + new Vector3(-1.6f * side, -2f, 0f);
                    Vector3 edge = root + Vector3.down * 1.95f;
                    mesh.AddTwoSidedQuad(root, tip, lower, edge, ink, PostalSurface);
                    Vector3 a = root + new Vector3(0f, -0.25f, -0.15f);
                    Vector3 b = tip + new Vector3(-side * 0.68f, -0.42f, -0.15f);
                    Vector3 c = lower + new Vector3(-side * 0.28f, 0.17f, -0.15f);
                    Vector3 d = edge + new Vector3(0f, 0.24f, -0.15f);
                    Color enamel = light;
                    if (feather == 1)
                    {
                        enamel = brass;
                    }

                    mesh.AddTwoSidedQuad(a, b, c, d, enamel, PostalSurface);
                }
            }

            return mesh.CreateMesh("Airmail drop ring");
        }

        public static Mesh CreatePostalFlag()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color red = new Color32(222, 45, 28, 255);
            Color sun = new Color32(255, 224, 96, 255);
            Color paper = new Color32(255, 253, 215, 255);
            Color ink = new Color32(22, 38, 63, 255);
            for (int strip = 0; strip < 6; strip++)
            {
                Vector3 a = new Vector3(strip * 2.3f, 0f, 1.71f * Mathf.Sin(strip * 1.27f));
                Vector3 b = new Vector3((strip + 1) * 2.3f, 0f, 1.71f * Mathf.Sin((strip + 1) * 1.27f));
                Vector3 depth = Vector3.down * 8.6f;
                mesh.AddTwoSidedQuad(a, b, b + depth, a + depth, red, LandscapeMesh.Pennant);
            }

            Vector3 face = new Vector3(6.88f, -4.18f, -1.88f);
            AddBox(mesh, face, new Vector3(8.9f, 5.16f, 0.21f), paper, PostalSurface);
            Vector3 center = face + new Vector3(0f, -0.65f, -0.27f);
            for (int side = -1; side <= 1; side += 2)
            {
                AddSpar(mesh, face + new Vector3(side * 4.3f, 2.32f, -0.22f), center, 0.74f, ink);
            }

            AddRoundel(mesh, center + Vector3.back * 0.23f, 0.91f, sun);
            return mesh.CreateMesh("Postal confirmation flag");
        }

        public static Mesh CreateRingBeacon()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color navy = new Color32(23, 42, 65, 255);
            Color gold = new Color32(255, 194, 34, 255);
            Color paper = new Color32(255, 253, 218, 255);
            Color red = new Color32(240, 56, 32, 255);
            AddRoundel(mesh, Vector3.zero, 5.55f, navy);
            AddRoundel(mesh, Vector3.back * 0.11f, 5.12f, gold);
            AddRoundel(mesh, Vector3.back * 0.23f, 4.45f, navy);
            Vector3 face = Vector3.back * 0.41f;
            AddBox(mesh, face, new Vector3(6.43f, 4.3f, 0.24f), paper, PostalSurface);
            Vector3 center = face + new Vector3(0f, -0.61f, -0.22f);
            for (int side = -1; side <= 1; side += 2)
            {
                AddSpar(mesh, face + new Vector3(side * 3.2f, 2.09f, -0.21f), center, 0.69f, navy);
                for (int row = 0; row < 3; row++)
                {
                    Vector3 from = new Vector3(side * (4.95f - 0.64f * row), 2f - row * 1.56f, 0.06f);
                    Vector3 to = from + new Vector3(side * (5.82f - row * 0.74f), 1.18f, 0f);
                    Vector3 tip = to + new Vector3(-side * 1.02f, -1.12f, 0f);
                    mesh.AddTwoSidedQuad(from, to, tip, from + Vector3.down * 1.11f, gold, PostalSurface);
                }
            }

            AddRoundel(mesh, center + Vector3.back * 0.27f, 0.84f, red);
            return mesh.CreateMesh("Winged postmark");
        }

        private static void AddRingBand(LandscapeMesh mesh, float inner, float outer, float low, float high,
            Color fill, Color alternate)
        {
            const int Sides = 64;
            for (int index = 0; index < Sides; index++)
            {
                float angle = 360f / Sides;
                Vector3 a = Quaternion.Euler(0f, 0f, index * angle) * Vector3.up;
                Vector3 b = Quaternion.Euler(0f, 0f, (index + 1) * angle) * Vector3.up;
                Color paint = fill;
                if (index % 8 < 4)
                {
                    paint = alternate;
                }

                Vector3 u = Vector3.back * high;
                Vector3 v = Vector3.back * low;
                mesh.AddTwoSidedQuad(a * inner + u, b * inner + u, b * outer + u, a * outer + u, paint, PostalSurface);
                mesh.AddTwoSidedQuad(a * outer + u, b * outer + u, b * outer + v, a * outer + v, paint, PostalSurface);
                if (inner == DeliveryRing.Radius)
                {
                    mesh.AddTwoSidedQuad(a * inner + v, b * inner + v, b * inner + u, a * inner + u,
                        paint, PostalSurface);
                }
            }
        }
    }
}
