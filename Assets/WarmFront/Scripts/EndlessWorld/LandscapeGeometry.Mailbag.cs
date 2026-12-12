using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static Mesh CreateMailbag()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color body = new Color32(255, 158, 19, 255);
            Color brass = new Color32(255, 238, 128, 255);
            Color trim = new Color32(150, 65, 26, 255);
            Color leather = new Color32(85, 39, 20, 255);
            Color red = new Color32(243, 43, 26, 255);
            Color ink = new Color32(34, 30, 43, 255);
            Color paper = new Color32(255, 251, 233, 255);
            AddPaperStack(mesh, Vector3.zero, 2.98f, 1.94f, 2.26f, body, trim);
            AddBox(mesh, new Vector3(0f, 1.95f, 0f), new Vector3(5.36f, 0.12f, 1.91f), ink, PostalSurface);
            AddBox(mesh, new Vector3(0f, 1.9f, -1.13f), new Vector3(5.96f, 0.32f, 0.32f), trim, PostalSurface);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 2.23f;
                AddBox(mesh, new Vector3(x, 0f, -0.14f), new Vector3(0.39f, 4.12f, 2.72f),
                    leather, PostalSurface);
                AddBox(mesh, new Vector3(x, -0.73f, -1.55f), new Vector3(0.71f, 0.73f, 0.21f),
                    brass, PostalSurface);
                AddBox(mesh, new Vector3(x, -0.73f, -1.67f), new Vector3(0.37f, 0.31f, 0.12f),
                    trim, PostalSurface);
                Vector3 root = new Vector3(side * 2.99f, 1.16f, 0f);
                Vector3 end = root + new Vector3(side * 1.64f, -0.82f, -1.32f);
                Vector3 lower = root + Vector3.down * 0.61f;
                mesh.AddTwoSidedQuad(root, end, end + Vector3.down * 0.78f, lower, red, PostalSurface);
            }

            Vector3 center = new Vector3(0f, 0.02f, -1.53f);
            AddBox(mesh, center, new Vector3(3.12f, 2.17f, 0.23f), ink, PostalSurface);
            AddBox(mesh, center + Vector3.back * 0.12f, new Vector3(2.75f, 1.8f, 0.15f), paper, PostalSurface);
            Vector3 left = center + new Vector3(-1.43f, 0.88f, -0.23f);
            Vector3 right = center + new Vector3(1.43f, 0.88f, -0.23f);
            Vector3 tip = center + new Vector3(0f, -0.59f, -0.26f);
            mesh.AddTriangle(left, right, tip, ink, PostalSurface);
            mesh.AddTriangle(left + Vector3.back * 0.06f, right + Vector3.back * 0.06f,
                tip + new Vector3(0f, 0.43f, -0.08f), paper, PostalSurface);
            AddRoundel(mesh, center + new Vector3(0f, -0.28f, -0.36f), 0.35f, red);
            return mesh.CreateMesh("Courier mailbag");
        }

        public static Mesh CreateSatchelLid()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color gold = new Color32(255, 216, 39, 255);
            Color leather = new Color32(101, 48, 23, 255);
            AddBox(mesh, new Vector3(0f, 0.15f, -1.27f), new Vector3(6.11f, 0.44f, 2.65f), gold, PostalSurface);
            AddBox(mesh, new Vector3(0f, -0.28f, -2.44f), new Vector3(6.05f, 0.76f, 0.35f), gold, PostalSurface);
            AddBox(mesh, new Vector3(0f, 0.47f, -1.35f), new Vector3(2.78f, 0.38f, 0.63f), leather, PostalSurface);
            return mesh.CreateMesh("Satchel hinge");
        }

        public static Mesh CreateTowLine()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color ink = new Color32(24, 33, 54, 255);
            Color sun = new Color32(255, 212, 46, 255);
            AddDrum(mesh, Vector3.up * 0.5f, 0.107f, 0.107f, 1f, ink, PostalSurface);
            for (int index = 0; index < 3; index++)
            {
                float length = 0.075f + 0.084f * index;
                AddDrum(mesh, Vector3.up * length, 0.134f, 0.134f, 0.039f, sun, PostalSurface);
            }

            return mesh.CreateMesh("Courier harness");
        }
    }
}
