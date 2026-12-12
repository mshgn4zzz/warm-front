using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static Mesh CreateGull()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color pearl = new Color32(255, 246, 223, 255);
            Color ash = new Color32(111, 152, 174, 255);
            Color slate = new Color32(24, 37, 59, 255);
            Color beak = new Color32(255, 148, 29, 255);
            AddSection(mesh, -1.02f, 0.08f, 0.04f, -0.07f, 0.39f, 0.39f, ash);
            AddSection(mesh, -0.07f, 0.39f, 0.39f, 0.64f, 0.23f, 0.25f, pearl);
            AddSection(mesh, 0.64f, 0.23f, 0.25f, 0.96f, 0.22f, 0.22f, pearl);
            AddSection(mesh, 0.96f, 0.22f, 0.22f, 1.37f, 0.018f, 0.04f, beak);
            mesh.AddTwoSidedQuad(new Vector3(-0.15f, 0.03f, -0.6f), new Vector3(-0.53f, 0.2f, -1.46f),
                new Vector3(0.53f, 0.2f, -1.46f), new Vector3(0.15f, 0.03f, -0.6f), pearl, PostalSurface);
            for (int side = -1; side <= 1; side += 2)
            {
                AddBox(mesh, new Vector3(side * 0.21f, 0.068f, 0.84f), new Vector3(0.06f, 0.1f, 0.12f),
                    slate, PostalSurface);
                Vector3 root = new Vector3(0.20f * side, 0.17f, 0.32f);
                Vector3 baseEdge = new Vector3(0.22f * side, 0.11f, -0.53f);
                Vector3 elbow = new Vector3(1.37f * side, 0.56f, 0.49f);
                Vector3 trailing = new Vector3(1.49f * side, 0.39f, -0.38f);
                Vector3 wrist = new Vector3(2.26f * side, 0.23f, 0.08f);
                Vector3 edge = new Vector3(2.29f * side, 0.08f, -0.55f);
                Vector3 tip = new Vector3(3.13f * side, -0.06f, -0.68f);
                mesh.AddTwoSidedQuad(root, elbow, trailing, baseEdge, pearl, LandscapeMesh.Gull);
                mesh.AddTwoSidedQuad(elbow, wrist, edge, trailing, ash, LandscapeMesh.Gull);
                mesh.AddTwoSidedQuad(wrist, tip, tip + Vector3.back * 0.12f, edge, slate, LandscapeMesh.Gull);
                mesh.AddTwoSidedQuad(trailing, edge, edge + Vector3.back * 0.17f,
                    trailing + Vector3.back * 0.19f, pearl, LandscapeMesh.Gull);
            }

            Mesh gull = mesh.CreateMesh("Coastal swift");
            Bounds bounds = gull.bounds;
            bounds.Expand(new Vector3(0f, 3.5f, 0f));
            gull.bounds = bounds;
            return gull;
        }

        public static Mesh CreateWingVortex()
        {
            const int Segments = 16;
            LandscapeMesh mesh = new LandscapeMesh();
            for (int ribbon = 0; ribbon < 2; ribbon++)
            {
                Color color = new Color32(252, 248, 205, 255);
                if (ribbon == 1)
                {
                    color = new Color32(119, 252, 226, 255);
                }

                Vector3 edge = Vector3.zero;
                Vector3 previous = edge;
                for (int index = 0; index <= Segments; index++)
                {
                    float t = index / (float)Segments;
                    float arc = Mathf.PI * (1.51f * t + ribbon);
                    float radius = 0.19f + 1.49f * t;
                    Vector3 middle = new Vector3(2.94f + t * 5.36f, 0.43f + t * 1.14f, t * 16f);
                    Vector3 normal = new Vector3(Mathf.Cos(arc), Mathf.Sin(arc), 0f);
                    Vector3 next = middle + normal * radius;
                    float width = Mathf.Sin(t * Mathf.PI) * 0.42f;
                    Vector3 tip = next + Vector3.up * width;
                    if (index > 0)
                    {
                        mesh.AddTwoSidedQuad(previous, edge, tip, next, color, LandscapeMesh.Focal);
                    }

                    previous = next;
                    edge = tip;
                }
            }

            return mesh.CreateMesh("Wingtip slipstream");
        }

        public static Mesh CreateFeather()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color warm = new Color32(255, 245, 207, 255);
            Color cool = new Color32(163, 209, 218, 255);
            Color tip = new Color32(24, 39, 62, 255);
            for (int side = -1; side <= 1; side += 2)
            {
                Color face = warm;
                if (side > 0)
                {
                    face = cool;
                }

                Vector3 baseEdge = new Vector3(0.18f * side, -0.55f, 0.12f);
                Vector3 edge = new Vector3(0.29f * side, 0.21f, 0.08f);
                Vector3 ridge = Vector3.up * 0.29f;
                mesh.AddTwoSidedQuad(Vector3.down * 0.82f, baseEdge, edge, ridge, face, PostalSurface);
                mesh.AddTwoSidedQuad(ridge, edge, new Vector3(0.11f * side, 0.67f, 0.08f),
                    new Vector3(0f, 0.79f, 0.13f), tip, PostalSurface);
            }

            return mesh.CreateMesh("Loose feather");
        }
    }
}
