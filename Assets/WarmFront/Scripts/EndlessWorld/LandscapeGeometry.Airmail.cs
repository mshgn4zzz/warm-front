using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        private const float PostalSurface = LandscapeMesh.Focal;

        public static Mesh CreateCourier()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color red = new Color32(226, 44, 37, 255);
            Color dark = new Color32(101, 20, 33, 255);
            Color navy = new Color32(16, 35, 57, 255);
            Color cream = new Color32(255, 241, 193, 255);
            Color brass = new Color32(255, 166, 35, 255);
            AddSection(mesh, -5.3f, 0.32f, 0.38f, -4.1f, 0.42f, 0.44f, dark);
            AddSection(mesh, -4.1f, 0.42f, 0.44f, -2.6f, 0.71f, 0.74f, cream);
            AddSection(mesh, -2.6f, 0.71f, 0.74f, 0.9f, 1.21f, 1.24f, red);
            AddSection(mesh, 0.9f, 1.21f, 1.24f, 2.4f, 1.16f, 1.14f, red);
            AddSection(mesh, 2.4f, 1.16f, 1.14f, 2.77f, 1.14f, 1.11f, brass);
            AddSection(mesh, 2.77f, 1.14f, 1.11f, 3.1f, 0.87f, 0.87f, navy);
            AddSection(mesh, 3.1f, 0.87f, 0.87f, 3.64f, 0.08f, 0.08f, cream);
            AddDrum(mesh, new Vector3(0f, 0.98f, -0.8f), 0.81f, 0.48f, 0.72f, navy, PostalSurface);
            AddDrum(mesh, new Vector3(0f, 1.42f, -0.81f), 0.48f, 0.27f, 0.21f, brass, PostalSurface);
            for (int side = -1; side <= 1; side += 2)
            {
                AddPostalWing(mesh, side, -0.67f, 0.23f, 7.28f, red, cream);
                AddPostalWing(mesh, side, 1.94f, 1.0f, 8.18f, red, cream);
                for (int bar = -1; bar <= 1; bar += 2)
                {
                    Vector3 lower = new Vector3(side * 5.18f, -0.63f, 0.62f * bar);
                    Vector3 upper = lower + new Vector3(side * 0.73f, 2.61f, 0.73f);
                    AddSpar(mesh, lower, upper, 0.17f, navy);
                    AddSpar(mesh, new Vector3(side * 0.68f, 0.52f, 0.74f * bar + 0.6f),
                        new Vector3(side * 1.78f, 1.91f, 0.74f * bar + 0.75f), 0.13f, navy);
                }

                AddSpar(mesh, new Vector3(0f, -0.78f, 1.73f),
                    new Vector3(1.02f * side, -1.8f, 1.35f), 0.22f, dark);
                AddBox(mesh, new Vector3(1.02f * side, -1.87f, 1.41f), new Vector3(0.39f, 0.75f, 0.84f),
                    navy, PostalSurface);
                Vector3 fin = new Vector3(0f, 0.23f, -4.53f);
                mesh.AddTwoSidedQuad(fin + Vector3.back * 0.74f, fin + new Vector3(3.13f * side, 0.2f, -0.62f),
                    fin + new Vector3(2.72f * side, 0.23f, 0.31f), fin + Vector3.forward * 1.6f,
                    red, PostalSurface);
            }

            AddBox(mesh, new Vector3(0f, 1.1f, -4.75f), new Vector3(0.34f, 1.94f, 1.24f), red, PostalSurface);
            AddBox(mesh, new Vector3(0f, 1.61f, -4.75f), new Vector3(0.36f, 0.35f, 1.28f), cream, PostalSurface);
            mesh.AddTwoSidedQuad(new Vector3(0f, 0.06f, -4.2f), new Vector3(0f, 2.06f, -4.2f),
                new Vector3(0f, 0.64f, -2.57f), new Vector3(0f, 0.13f, -2.38f), red, PostalSurface);
            Vector3 face = new Vector3(0f, 1.64f, -1.32f);
            AddDrum(mesh, face, 0.47f, 0.54f, 0.72f, dark, PostalSurface);
            AddDrum(mesh, face + Vector3.up * 0.39f, 0.61f, 0.29f, 0.42f, brass, PostalSurface);
            AddBox(mesh, face + Vector3.up * 0.12f, new Vector3(1.13f, 0.19f, 1.18f), navy, PostalSurface);
            AddBox(mesh, face + Vector3.down * 0.39f, new Vector3(1.34f, 0.26f, 0.98f), cream, PostalSurface);
            return mesh.CreateMesh("Red post biplane");
        }

        public static Mesh CreatePropeller()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color oak = new Color32(70, 32, 24, 255);
            Color tip = new Color32(255, 183, 41, 255);
            AddBox(mesh, Vector3.zero, new Vector3(0.27f, 4.7f, 0.16f), oak, PostalSurface);
            for (int end = -1; end <= 1; end += 2)
            {
                AddBox(mesh, Vector3.up * (2.37f * end), new Vector3(0.28f, 0.38f, 0.17f), tip, PostalSurface);
            }

            return mesh.CreateMesh("Courier propeller");
        }

        private static void AddRoundel(LandscapeMesh mesh, Vector3 center, float radius, Color color)
        {
            const int Sides = 16;
            Vector3 previous = center + Vector3.right * radius;
            for (int index = 1; index <= Sides; index++)
            {
                float angle = -index * Mathf.PI * 2f / Sides;
                Vector3 edge = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                mesh.AddTriangle(center, previous, edge, color, PostalSurface);
                previous = edge;
            }
        }

        private static void AddSection(LandscapeMesh mesh, float rear, float radius, float height, float fore,
            float nextRadius, float nextHeight, Color paint)
        {
            const int Sides = 12;
            for (int index = 0; index < Sides; index++)
            {
                float start = index * Mathf.PI * 2f / Sides;
                float end = (index + 1) * Mathf.PI * 2f / Sides;
                Vector3 a = new Vector3(Mathf.Cos(start) * radius, Mathf.Sin(start) * height, rear);
                Vector3 b = new Vector3(Mathf.Cos(end) * radius, Mathf.Sin(end) * height, rear);
                Vector3 c = new Vector3(Mathf.Cos(end) * nextRadius, Mathf.Sin(end) * nextHeight, fore);
                Vector3 d = new Vector3(Mathf.Cos(start) * nextRadius, Mathf.Sin(start) * nextHeight, fore);
                mesh.AddQuad(a, b, c, d, paint, PostalSurface);
            }
        }

        private static void AddPostalWing(LandscapeMesh mesh, int side, float y, float z, float length,
            Color red, Color cream)
        {
            Vector3 root = new Vector3(0f, y, z);
            AddWingPanel(mesh, root, side, length, 0f, 0.68f, red);
            AddWingPanel(mesh, root, side, length, 0.68f, 0.81f, cream);
            AddWingPanel(mesh, root, side, length, 0.81f, 0.91f, red);
            AddWingPanel(mesh, root, side, length, 0.91f, 1f, cream);
        }

        private static void AddWingPanel(LandscapeMesh mesh, Vector3 root, float side, float span,
            float from, float to, Color paint)
        {
            Vector3 center = root + new Vector3(side * span, 0.14f, -0.29f) * from;
            Vector3 edge = root + new Vector3(side * span, 0.14f, -0.29f) * to;
            Vector3 a = center + Vector3.forward * (1.35f - 0.52f * from * from);
            Vector3 b = center - Vector3.forward * (1.38f - 0.48f * from * from);
            Vector3 c = edge - Vector3.forward * (1.38f - 0.48f * to * to);
            Vector3 d = edge + Vector3.forward * (1.35f - 0.52f * to * to);
            Vector3 rise = Vector3.up * 0.35f;
            mesh.AddTwoSidedQuad(a, b + rise, c + rise, d, paint, PostalSurface);
            mesh.AddTwoSidedQuad(b, c, c + rise, b + rise, paint, PostalSurface);
            mesh.AddTwoSidedQuad(a, b, c, d, paint * 0.8f, PostalSurface);
            if (to == 1f)
            {
                mesh.AddTwoSidedQuad(d, c, c + rise, d + Vector3.up * 0.12f, paint, PostalSurface);
            }
        }

        private static void AddSpar(LandscapeMesh mesh, Vector3 start, Vector3 end, float width, Color color)
        {
            Vector3 edge = Vector3.right * width * 0.5f;
            Vector3 depth = Vector3.forward * width * 0.5f;
            mesh.AddTwoSidedQuad(start - edge, start + edge, end + edge, end - edge, color, PostalSurface);
            mesh.AddTwoSidedQuad(start - depth, start + depth, end + depth, end - depth, color, PostalSurface);
        }
    }
}
