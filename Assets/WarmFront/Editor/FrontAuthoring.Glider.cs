using UnityEngine;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private const int LoftSides = 20;

        private static Material CreatePaint(string name, string light, string shadow, float sheen)
        {
            Material material = CreateMaterial(name, "Warm Front/Glider Paint");
            material.SetColor("_BaseColor", Swatch(light));
            material.SetColor("_ShadeColor", Swatch(shadow));
            material.SetFloat("_Sheen", sheen);
            return material;
        }

        private static Mesh Loft(string name, Vector4[] rings)
        {
            Vector3[] vertices = new Vector3[rings.Length * LoftSides];
            int[] indices = new int[(rings.Length - 1) * LoftSides * 6];
            for (int ring = 0; ring < rings.Length; ring++)
            {
                Vector4 profile = rings[ring];
                for (int side = 0; side < LoftSides; side++)
                {
                    float angle = Mathf.PI * 2f * side / LoftSides;
                    vertices[ring * LoftSides + side] = new Vector3(
                        Mathf.Cos(angle) * profile.x, profile.z + Mathf.Sin(angle) * profile.y, profile.w);
                }
            }

            int index = 0;
            for (int ring = 0; ring < rings.Length - 1; ring++)
            {
                for (int side = 0; side < LoftSides; side++)
                {
                    int start = ring * LoftSides + side;
                    int next = ring * LoftSides + (side + 1) % LoftSides;
                    indices[index++] = start;
                    indices[index++] = next;
                    indices[index++] = next + LoftSides;
                    indices[index++] = start;
                    indices[index++] = next + LoftSides;
                    indices[index++] = start + LoftSides;
                }
            }

            Mesh mesh = new()
            {
                name = name,
                vertices = vertices,
                triangles = indices
            };

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveCraftMesh(mesh, name);
        }

        private static Mesh MakeSurface(string name, Vector3[] vertices, Vector3 normal)
        {
            int[] indices = new int[(vertices.Length - 2) * 3];
            bool isReverse = Vector3.Dot(Vector3.Cross(vertices[1] - vertices[0], vertices[2] - vertices[0]), normal) < 0f;
            for (int index = 0; index < vertices.Length - 2; index++)
            {
                int first = index + 1;
                int second = index + 2;
                if (isReverse)
                {
                    first = index + 2;
                    second = index + 1;
                }

                indices[index * 3] = 0;
                indices[index * 3 + 1] = first;
                indices[index * 3 + 2] = second;
            }

            Mesh mesh = new()
            {
                name = name,
                vertices = vertices,
                triangles = indices
            };

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveCraftMesh(mesh, name);
        }

        private static Vector3[] ReflectAcrossSpine(Vector3[] vertices, float side)
        {
            Vector3[] result = new Vector3[vertices.Length];
            for (int index = 0; index < vertices.Length; index++)
            {
                Vector3 point = vertices[index];
                result[index] = new Vector3(point.x * side, point.y, point.z);
            }

            return result;
        }

        private static Vector4[] WingSections(string name)
        {
            switch (name)
            {
                case "Thermal":
                    return new[]
                    {
                        new Vector4(0f, 0f, 1.08f, -1.03f), new Vector4(2.6f, 0.1f, 0.94f, -0.81f),
                        new Vector4(2.88f, 0.14f, 0.93f, -0.77f), new Vector4(4.4f, 0.34f, 0.77f, -0.73f),
                        new Vector4(5.41f, 0.59f, 0.46f, -0.72f), new Vector4(5.78f, 1.13f, -0.02f, -0.71f)
                    };

                case "Sprint":
                    return new[]
                    {
                        new Vector4(0f, 0f, 1.52f, -1.32f), new Vector4(1.34f, 0.2f, 0.96f, -1.68f),
                        new Vector4(1.65f, 0.25f, 0.83f, -1.76f), new Vector4(2.15f, 0.31f, 0.62f, -1.89f),
                        new Vector4(4.62f, 0.32f, -0.43f, -2.35f), new Vector4(5.35f, 0.2f, -1.39f, -2.51f)
                    };

                case "Ray":
                    return new[]
                    {
                        new Vector4(0f, 0f, 1.47f, -3.2f), new Vector4(1.85f, 0.09f, 0.53f, -2.96f),
                        new Vector4(2.27f, 0.11f, 0.32f, -2.91f), new Vector4(2.61f, 0.15f, 0.15f, -2.87f),
                        new Vector4(5.43f, 0.34f, -1.73f, -2.48f), new Vector4(5.61f, 0.91f, -2.17f, -2.47f)
                    };

                case "Sickle":
                    return new[]
                    {
                        new Vector4(0f, 0f, 0.75f, -1.76f), new Vector4(2.04f, 0.07f, 1.38f, -0.61f),
                        new Vector4(2.49f, 0.08f, 1.52f, -0.35f), new Vector4(3.21f, 0.14f, 1.76f, 0.05f),
                        new Vector4(4.85f, 0.34f, 2.21f, 1.13f), new Vector4(5.28f, 0.79f, 2.45f, 1.91f)
                    };

                case "Gull":
                    return new[]
                    {
                        new Vector4(0f, 0f, 1.01f, -1.36f), new Vector4(1.77f, 0.83f, 1.4f, -0.66f),
                        new Vector4(2.12f, 0.89f, 1.46f, -0.5f), new Vector4(3.43f, 0.44f, 0.96f, -0.59f),
                        new Vector4(4.96f, 0.07f, 0.41f, -0.76f), new Vector4(5.56f, 0.27f, -0.28f, -0.91f)
                    };

                default:
                    return new[]
                    {
                        new Vector4(0f, 0f, 1.24f, -1.42f), new Vector4(1.67f, 0.21f, 0.91f, -1.55f),
                        new Vector4(1.93f, 0.24f, 0.85f, -1.57f), new Vector4(3.31f, 0.38f, 0.42f, -1.28f),
                        new Vector4(5.23f, 0.54f, -0.04f, -0.99f), new Vector4(5.48f, 0.91f, -0.41f, -0.97f)
                    };
            }
        }

        private static Mesh WingSkin(string name, Vector4[] sections, float side, int first, int last)
        {
            const int Points = 4;
            int count = last - first + 1;
            Vector3[] vertices = new Vector3[count * Points];
            for (int i = 0; i < count; i++)
            {
                Vector4 section = sections[first + i];
                float chord = section.z - section.w;
                float arch = Mathf.Min(0.13f, chord * 0.09f);
                Vector3 leading = new Vector3(section.x * side, section.y, section.z);
                Vector3 trailing = new Vector3(leading.x, leading.y, section.w);
                Vector3 spar = Vector3.Lerp(leading, trailing, 0.35f);
                int start = i * Points;
                vertices[start] = leading;
                vertices[start + 1] = spar + Vector3.up * arch;
                vertices[start + 2] = trailing;
                vertices[start + 3] = spar - Vector3.up * arch * 0.62f;
            }

            int[] indices = new int[(count - 1) * Points * 6 + 12];
            int cursor = 0;
            for (int section = 0; section < count - 1; section++)
            {
                for (int n = 0; n < Points; n++)
                {
                    int a = section * Points + n;
                    int b = section * Points + (n + 1) % Points;
                    indices[cursor++] = a;
                    indices[cursor++] = a + Points;
                    indices[cursor++] = b + Points;
                    indices[cursor++] = a;
                    indices[cursor++] = b + Points;
                    indices[cursor++] = b;
                }
            }

            int tip = vertices.Length - Points;
            int[] ends = { 0, 1, 2, 0, 2, 3, tip, tip + 2, tip + 1, tip, tip + 3, tip + 2 };
            ends.CopyTo(indices, cursor);
            if (side < 0f)
            {
                System.Array.Reverse(indices);
            }

            Mesh mesh = new Mesh { name = name, vertices = vertices, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveCraftMesh(mesh, name);
        }

        private static Transform BuildWing(Transform craft, string name, string label, float side,
            Material ivory, Material coral, Material seam, Material air)
        {
            Transform hinge = CreateGroup(label + " Wing Hinge", craft, new Vector3(side * 0.53f, -0.06f, -0.13f));
            Vector4[] profile = WingSections(name);
            string key = name + " " + label;
            int edge = profile.Length - 1;
            CreateModel("Wing envelope", hinge, Vector3.zero, WingSkin(key + " root", profile, side, 0, 1), ivory);
            CreateModel("Inboard stripe", hinge, Vector3.zero, WingSkin(key + " stripe", profile, side, 1, 2), seam);
            CreateModel("Mid panel", hinge, Vector3.zero, WingSkin(key + " middle", profile, side, 2, 3), ivory);
            CreateModel("Painted wingtip", hinge, Vector3.zero, WingSkin(key + " tip", profile, side, 3, edge), coral);
            Vector4 end = profile[edge];
            Transform tip = CreateGroup("Condensation filament", hinge, new Vector3(side * end.x, end.y, end.w));
            TrailRenderer trail = tip.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = air;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.time = 0.85f;
            trail.minVertexDistance = 0.16f;
            trail.widthMultiplier = 0.31f;
            trail.widthCurve = AnimationCurve.Linear(0f, 0.13f, 1f, 0.8f);
            trail.startColor = new Color(1f, 1f, 1f, 0.51f);
            trail.endColor = new Color(1f, 1f, 1f, 0f);
            trail.emitting = false;
            return hinge;
        }
    }
}
