using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public static class FlightTokenMesh
    {
        private const int Sides = 28;
        private const float OuterRadius = 2.56f;
        private const float EdgeDepth = 0.30f;
        private const float RimDepth = 0.51f;
        private const float FaceDepth = 0.43f;
        private const float RimOuterRadius = 2.36f;
        private const float RimInnerRadius = 1.99f;
        private const float FaceRadius = 1.83f;
        private const float ReliefDepth = 0.13f;

        public static Mesh Create()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Vector2[] rim = BuildRim();
            Color edge = new Color32(143, 89, 49, 255);
            Color grooves = new Color32(172, 115, 59, 255);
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
                    Place(rim[next], OuterRadius, EdgeDepth, 1), surface, LandscapeMesh.Cloud);
            }

            AddSide(mesh, rim, 1);
            AddSide(mesh, rim, -1);
            return mesh.CreateMesh("Beveled flight token");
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
            Color bevel = new Color32(227, 151, 65, 255);
            Color highlight = new Color32(255, 215, 121, 255);
            Color groove = new Color32(198, 129, 58, 255);
            Color face = new Color32(245, 188, 94, 255);
            Color fan = new Color32(249, 198, 105, 255);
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

                mesh.AddQuad(rimA, edgeA, edgeB, rimB, bevel, LandscapeMesh.Cloud);
                mesh.AddQuad(innerA, rimA, rimB, innerB, highlight, LandscapeMesh.Cloud);
                mesh.AddQuad(faceA, innerA, innerB, faceB, groove, LandscapeMesh.Cloud);

                Color fill = face;
                if (index >= 2 && index < 12)
                {
                    fill = fan;
                }

                mesh.AddTriangle(center, faceA, faceB, fill, LandscapeMesh.Cloud);
            }

            AddStamp(mesh, side);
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
            Color top = new Color32(128, 77, 41, 255);
            Color bevel = new Color32(255, 226, 142, 255);
            float raised = FaceDepth + ReliefDepth;
            for (int index = 0; index < outline.Length; index++)
            {
                Vector2 a = outline[index];
                Vector2 b = outline[(index + 1) % outline.Length];
                mesh.AddQuad(Place(a, 0.94f, raised, side), Place(a, 1f, FaceDepth, side),
                    Place(b, 1f, FaceDepth, side), Place(b, 0.94f, raised, side), bevel, LandscapeMesh.Cloud);
            }

            for (int index = 0; index < triangles.Length; index += 3)
            {
                mesh.AddTriangle(Place(outline[triangles[index]], 0.94f, raised, side),
                    Place(outline[triangles[index + 1]], 0.94f, raised, side),
                    Place(outline[triangles[index + 2]], 0.94f, raised, side), top, LandscapeMesh.Cloud);
            }
        }

        private static Vector3 Place(Vector2 direction, float radius, float depth, int side)
        {
            return new Vector3(direction.x * radius * side, direction.y * radius, depth * side);
        }
    }
}
