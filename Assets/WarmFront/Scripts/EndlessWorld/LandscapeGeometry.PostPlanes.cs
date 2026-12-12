using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static Mesh CreateFloatplane()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color sun = new Color32(255, 184, 12, 255);
            Color ember = new Color32(218, 73, 24, 255);
            Color ivory = new Color32(255, 246, 207, 255);
            Color sea = new Color32(2, 114, 132, 255);
            Color glass = new Color32(105, 212, 216, 255);
            Color ink = new Color32(23, 41, 58, 255);
            AddSection(mesh, -6.7f, 0.21f, 0.19f, -5.3f, 0.39f, 0.32f, sea);
            AddSection(mesh, -5.3f, 0.39f, 0.32f, -3.2f, 0.76f, 0.71f, sun);
            AddSection(mesh, -3.2f, 0.76f, 0.71f, -2.78f, 0.81f, 0.78f, ivory);
            AddSection(mesh, -2.78f, 0.81f, 0.78f, -1.3f, 1.28f, 1.15f, sea);
            AddSection(mesh, -1.3f, 1.28f, 1.15f, 2.2f, 1.25f, 1.15f, sun);
            AddSection(mesh, 2.2f, 1.25f, 1.15f, 2.65f, 1.21f, 1.05f, ivory);
            AddSection(mesh, 2.65f, 1.21f, 1.05f, 3.24f, 0.93f, 0.9f, sea);
            AddSection(mesh, 3.24f, 0.93f, 0.9f, 3.77f, 0.12f, 0.11f, ink);
            AddBox(mesh, new Vector3(0f, 1.22f, 0.46f), new Vector3(2.42f, 1.46f, 3.3f), ink, PostalSurface);
            AddBox(mesh, new Vector3(0f, 1.39f, 0.52f), new Vector3(2.5f, 0.96f, 2.91f), glass, PostalSurface);
            AddBox(mesh, new Vector3(0f, 1.46f, 0.71f), new Vector3(2.55f, 1.08f, 0.19f), ink, PostalSurface);
            AddBox(mesh, new Vector3(0f, 1.17f, -5.53f), new Vector3(0.31f, 2.5f, 1.72f), sea, PostalSurface);
            AddBox(mesh, new Vector3(0f, 2.27f, -5.53f), new Vector3(0.35f, 0.51f, 1.79f), sun, PostalSurface);
            for (int side = -1; side <= 1; side += 2)
            {
                AddPostalWing(mesh, side, 1.84f, 0.56f, 9.65f, sun, sea);
                AddPostalWing(mesh, side, 0f, -5.38f, 3.56f, sea, ivory);
                AddSpar(mesh, new Vector3(side, -0.5f, 0f), new Vector3(side * 5.57f, 2.1f, 0f), 0.17f, ink);
                Vector3 foot = new Vector3(side * 2.11f, -2.49f, 0.38f);
                for (int index = -1; index <= 1; index += 2)
                {
                    Vector3 brace = new Vector3(0.94f * side, -0.59f, 1.27f * index);
                    AddSpar(mesh, brace, foot + Vector3.forward * index * 1.9f, 0.25f, ink);
                }

                AddBox(mesh, foot, new Vector3(1.13f, 0.96f, 6.77f), sea, PostalSurface);
                AddBox(mesh, foot + Vector3.up * 0.29f, new Vector3(1.17f, 0.32f, 6.82f), ivory, PostalSurface);
                AddBox(mesh, foot + Vector3.back * 3.25f, new Vector3(1.19f, 0.89f, 0.43f), ember, PostalSurface);
                Vector3 nose = foot + Vector3.forward * 3.42f;
                Vector3 bow = nose + new Vector3(0f, 0.72f, 1.34f);
                Vector3 beam = Vector3.right * 0.57f;
                mesh.AddTwoSidedQuad(nose + beam, nose - beam, bow - beam * 0.46f, bow + beam * 0.46f,
                    sun, PostalSurface);
                AddSpar(mesh, nose, bow, 0.88f, sea);
            }

            return mesh.CreateMesh("Sunfish postal floatplane");
        }

        public static Mesh CreateSportCourier()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color cobalt = new Color32(25, 82, 212, 255);
            Color flame = new Color32(255, 84, 36, 255);
            Color white = new Color32(255, 250, 222, 255);
            Color glass = new Color32(38, 200, 231, 255);
            Color ink = new Color32(16, 29, 68, 255);
            AddSection(mesh, -6.4f, 0.15f, 0.12f, -3.52f, 0.47f, 0.46f, ink);
            AddSection(mesh, -3.52f, 0.47f, 0.46f, -2.93f, 0.67f, 0.62f, white);
            AddSection(mesh, -2.93f, 0.67f, 0.62f, 1.35f, 1.03f, 0.93f, cobalt);
            AddSection(mesh, 1.35f, 1.03f, 0.93f, 2.94f, 0.87f, 0.79f, flame);
            AddSection(mesh, 2.94f, 0.87f, 0.79f, 3.27f, 0.75f, 0.73f, white);
            AddSection(mesh, 3.27f, 0.75f, 0.73f, 4.77f, 0.05f, 0.05f, cobalt);
            AddDrum(mesh, new Vector3(0f, 1.02f, 0.34f), 0.83f, 0.52f, 0.8f, glass, PostalSurface);
            AddDrum(mesh, new Vector3(0f, 1.46f, 0.34f), 0.55f, 0.22f, 0.27f, ink, PostalSurface);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 root = new Vector3(side * 0.48f, -0.1f, 1.72f);
                Vector3 edge = new Vector3(side * 7.61f, 0.52f, -1.37f);
                AddSweepStrip(mesh, root, edge, 0f, 0.56f, cobalt);
                AddSweepStrip(mesh, root, edge, 0.56f, 0.66f, white);
                AddSweepStrip(mesh, root, edge, 0.66f, 0.82f, flame);
                AddSweepStrip(mesh, root, edge, 0.82f, 0.9f, white);
                AddSweepStrip(mesh, root, edge, 0.9f, 1f, cobalt);
                Vector3 tip = edge + new Vector3(side * 0.4f, 1.45f, -0.6f);
                mesh.AddTwoSidedQuad(edge, tip, tip + Vector3.back * 0.45f, edge + Vector3.back * 0.98f,
                    flame, PostalSurface);
                Vector3 fin = new Vector3(0f, 0.07f, -4.18f);
                Vector3 end = new Vector3(side * 2.71f, 1.77f, -5.42f);
                mesh.AddTwoSidedQuad(fin, end, end + Vector3.back, fin + Vector3.back * 1.44f, white, PostalSurface);
                Vector3 cap = end + new Vector3(side * 0.56f, 0.32f, -0.23f);
                mesh.AddTwoSidedQuad(end, cap, cap + Vector3.back * 0.8f, end + Vector3.back, flame, PostalSurface);
            }

            return mesh.CreateMesh("Blue racing courier");
        }

        public static Mesh CreatePilotArm()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color leather = new Color32(117, 49, 25, 255);
            Color cuff = new Color32(255, 190, 43, 255);
            Color glove = new Color32(255, 245, 212, 255);
            AddDrum(mesh, Vector3.up * 0.51f, 0.19f, 0.16f, 1.08f, leather, PostalSurface);
            AddDrum(mesh, Vector3.up * 1.12f, 0.22f, 0.22f, 0.24f, cuff, PostalSurface);
            AddBox(mesh, Vector3.up * 1.54f, new Vector3(0.51f, 0.65f, 0.26f), glove, PostalSurface);
            AddBox(mesh, new Vector3(-0.31f, 1.41f, 0f), new Vector3(0.23f, 0.35f, 0.25f), glove, PostalSurface);
            return mesh.CreateMesh("Courier salute");
        }

        private static void AddSweepStrip(LandscapeMesh mesh, Vector3 root, Vector3 edge, float a, float b, Color paint)
        {
            Vector3 near = Vector3.Lerp(root, edge, a);
            Vector3 far = Vector3.Lerp(root, edge, b);
            Vector3 rise = Vector3.up * 0.21f;
            Vector3 tail = far + Vector3.back * Mathf.Lerp(3.71f, 0.98f, b);
            Vector3 inner = near + Vector3.back * Mathf.Lerp(3.71f, 0.98f, a);
            mesh.AddTwoSidedQuad(near, far, tail + rise, inner + rise, paint, PostalSurface);
            mesh.AddTwoSidedQuad(near, inner, tail, far, paint * 0.77f, PostalSurface);
            mesh.AddTwoSidedQuad(inner, inner + rise, tail + rise, tail, paint * 0.63f, PostalSurface);
        }
    }
}
