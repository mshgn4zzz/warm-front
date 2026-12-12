using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public static class FlightTokenMesh
    {
        private const float Edge = 0f;
        private const float Face = 1f;
        private const float Stamp = 2f;
        private const float Spark = 3f;
        private const float Ink = 4f;
        private const int Sides = 32;
        private const float OuterRadius = 2.56f;
        private const float EdgeDepth = 0.32f;
        private const float RimDepth = 0.51f;
        private const float FaceDepth = 0.43f;
        private const float RimOuterRadius = 2.43f;
        private const float RimInnerRadius = 2.20f;
        private const float FaceRadius = 2.055f;
        private const float ReliefDepth = 0.13f;

        public static Mesh Create()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Vector2[] rim = BuildRim();
            Color edge = new Color32(225, 148, 42, 255);
            Color grooves = new Color32(241, 168, 54, 255);
            for (int index = 0; index < rim.Length; index++)
            {
                int next = (index + 1) % rim.Length;
                Color surface = edge;
                if (index % 2 == 0)
                {
                    surface = grooves;
                }

                mesh.AddQuad(Place(rim[index], OuterRadius, EdgeDepth, 1),
                    Place(rim[index], OuterRadius, -EdgeDepth, 1),
                    Place(rim[next], OuterRadius, -EdgeDepth, 1),
                    Place(rim[next], OuterRadius, EdgeDepth, 1), surface, Edge);
            }

            AddSide(mesh, rim, 1);
            AddSide(mesh, rim, -1);
            AddContour(mesh, rim);
            return mesh.CreateMesh("Beveled flight token");
        }

        public static Mesh CreateGleam()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color ivory = new Color32(255, 253, 188, 255);
            Color amber = new Color32(255, 183, 15, 255);
            for (int ray = 0; ray < 4; ray++)
            {
                Quaternion turn = Quaternion.AngleAxis(90f * ray, Vector3.forward);
                Vector3 point = turn * Vector3.up;
                Vector3 a = turn * new Vector3(-0.19f, 0.19f, 0f);
                Vector3 b = turn * new Vector3(0.19f, 0.19f, 0f);
                mesh.AddTriangle(a, point, b, amber, Spark);
                mesh.AddTriangle(a, b, Vector3.zero, ivory, Spark);
            }

            return mesh.CreateMesh("Mint glint");
        }

        private static void AddContour(LandscapeMesh mesh, Vector2[] rim)
        {
            Color line = new Color32(66, 39, 38, 255);
            for (int index = 0; index < rim.Length; index++)
            {
                Vector2 a = rim[index];
                Vector2 b = rim[(index + 1) % rim.Length];
                Vector3 edge = new Vector3(a.x, a.y, 0f) * OuterRadius;
                Vector3 next = new Vector3(b.x, b.y, 0f) * OuterRadius;
                Vector3 thickness = Vector3.forward * EdgeDepth;
                mesh.AddQuad(edge - thickness, edge + thickness, next + thickness, next - thickness, line, Ink);
                mesh.AddTriangle(thickness, next + thickness, edge + thickness, line, Ink);
                mesh.AddTriangle(-thickness, edge - thickness, next - thickness, line, Ink);
            }
        }

        private static Vector2[] BuildRim()
        {
            Vector2[] rim = new Vector2[Sides];
            for (int index = 0; index < rim.Length; index++)
            {
                float angle = index * (2f * Mathf.PI / Sides);
                rim[index] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }

            return rim;
        }

        private static void AddSide(LandscapeMesh mesh, Vector2[] rim, int side)
        {
            AddStamp(mesh, side);
            Color bevel = new Color32(201, 111, 24, 255);
            Color highlight = new Color32(255, 251, 195, 255);
            Color groove = new Color32(111, 55, 17, 255);
            Color face = new Color32(255, 210, 15, 255);
            Color fan = new Color32(255, 235, 65, 255);
            Vector3 center = new Vector3(0f, 0f, FaceDepth * side);
            for (int index = 0; index < rim.Length; index++)
            {
                Vector2 a = rim[index];
                Vector2 b = rim[(index + 1) % rim.Length];
                Vector3 edgeA = Place(a, OuterRadius, EdgeDepth, side);
                Vector3 edgeB = Place(b, OuterRadius, EdgeDepth, side);
                Vector3 rimA = Place(a, RimOuterRadius, RimDepth, side);
                Vector3 rimB = Place(b, RimOuterRadius, RimDepth, side);
                Vector3 innerA = Place(a, RimInnerRadius, RimDepth, side);
                Vector3 innerB = Place(b, RimInnerRadius, RimDepth, side);
                Vector3 faceA = Place(a, FaceRadius, FaceDepth, side);
                Vector3 faceB = Place(b, FaceRadius, FaceDepth, side);

                mesh.AddQuad(rimA, edgeA, edgeB, rimB, bevel, Edge);
                mesh.AddQuad(innerA, rimA, rimB, innerB, highlight, Edge);
                mesh.AddQuad(faceA, innerA, innerB, faceB, groove, Edge);

                Color fill = face;
                if (index >= 2 && index < 12)
                {
                    fill = fan;
                }

                mesh.AddTriangle(center, faceA, faceB, fill, Face);
            }
        }

        private static void AddStamp(LandscapeMesh mesh, int side)
        {
            Vector2[] outline =
            {
                new Vector2(0f, 1.42f), new Vector2(-0.21f, 0.45f), new Vector2(-1.43f, -0.17f),
                new Vector2(-1.42f, -0.45f), new Vector2(-0.22f, -0.28f), new Vector2(-0.17f, -0.74f),
                new Vector2(-0.59f, -1.03f), new Vector2(-0.59f, -1.19f), new Vector2(-0.11f, -1.045f),
                new Vector2(0f, -1.23f), new Vector2(0.11f, -1.045f), new Vector2(0.59f, -1.19f),
                new Vector2(0.59f, -1.03f), new Vector2(0.17f, -0.74f), new Vector2(0.22f, -0.28f),
                new Vector2(1.42f, -0.45f), new Vector2(1.43f, -0.17f), new Vector2(0.21f, 0.45f)
            };
            int[] triangles =
            {
                17, 0, 1, 17, 1, 2, 17, 2, 3, 17, 3, 4,
                17, 4, 5, 5, 6, 7, 5, 7, 8, 17, 5, 8,
                17, 8, 9, 17, 9, 10, 10, 11, 12, 10, 12, 13,
                17, 10, 13, 17, 13, 14, 17, 14, 15, 15, 16, 17
            };
            Color top = new Color32(27, 38, 55, 255);
            Color bevel = new Color32(255, 240, 150, 255);
            for (int index = 0; index < outline.Length; index++)
            {
                outline[index] *= 1.1f;
            }

            float raised = FaceDepth + ReliefDepth;
            for (int index = 0; index < outline.Length; index++)
            {
                Vector2 a = outline[index];
                Vector2 b = outline[(index + 1) % outline.Length];
                mesh.AddQuad(Place(a, 0.94f, raised, side), Place(a, 1f, FaceDepth, side),
                    Place(b, 1f, FaceDepth, side), Place(b, 0.94f, raised, side), bevel, Edge);
            }

            for (int index = 0; index < triangles.Length; index += 3)
            {
                mesh.AddTriangle(Place(outline[triangles[index]], 0.94f, raised, side),
                    Place(outline[triangles[index + 1]], 0.94f, raised, side),
                    Place(outline[triangles[index + 2]], 0.94f, raised, side), top, Stamp);
            }
        }

        private static Vector3 Place(Vector2 direction, float radius, float depth, int side)
        {
            return new Vector3(direction.x * radius * side, direction.y * radius, depth * side);
        }
    }
}
