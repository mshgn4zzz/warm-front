using WarmFront.Infrastructure;
using UnityEngine;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private const int RingSides = 48;

        private static GateDefinition[] GetGates(int course)
        {
            switch (course)
            {
                case 0:
                    return new[]
                    {
                        Gate(0, 45, 90, 37, 26), Gate(6, 39, 205, 38, 27), Gate(0, 34, 355, 39, 29),
                        Gate(10, 47, 500, 35, 29), Gate(0, 47, 650, 37, 29)
                    };

                case 1:
                    return new[]
                    {
                        Gate(0, 48, 155, 37, 27), Gate(-24, 43, 400, 36, 27), Gate(20, 50, 660, 36, 27),
                        Gate(24, 52, 930, 37, 30), Gate(-23, 41, 1210, 34, 26), Gate(-11, 46, 1480, 35, 30),
                        Gate(17, 48, 1770, 36, 29), Gate(0, 51, 2050, 37, 28)
                    };

                case 2:
                    return new[]
                    {
                        Gate(0, 57, 145, 37, 29), Gate(20, 53, 350, 34, 27), Gate(-10, 52, 640, 36, 29),
                        Gate(-31, 45, 900, 34, 29), Gate(13, 66, 1185, 39, 32), Gate(38, 59, 1440, 34, 28),
                        Gate(-15, 54, 1735, 37, 26), Gate(-25, 58, 1980, 34, 29), Gate(10, 48, 2160, 34, 28)
                    };

                default:
                    throw new System.ArgumentOutOfRangeException(nameof(course));
            }
        }

        private static GateDefinition Gate(float x, float y, float z, float width, float height)
        {
            return new GateDefinition(new Vector3(x, y, z), width, height);
        }

        private static LiftDefinition[] GetLifts(int course)
        {
            switch (course)
            {
                case 0:
                    return new[]
                    {
                        Current(9, 43, 122, 29, 34, 37, 0.8f),
                        Current(10, 43, 293, 35, 36, 59, 0.91f),
                        Current(4, 54, 556, 37, 39, 47, 0.54f)
                    };

                case 1:
                    return new[]
                    {
                        Current(-21, 43, 302, 27, 38, 49, 0.5f),
                        Current(26, 51, 701, 32, 41, 69, 0.94f),
                        Current(-23, 48, 1108, 29, 37, 41, 0.62f),
                        Current(-9, 54, 1510, 32, 39, 62, 0.9f),
                        Current(16, 51, 1871, 32, 36, 47, 0.56f)
                    };

                case 2:
                    return new[]
                    {
                        Current(27, 51, 292, 28, 35, 40, 0.61f),
                        Current(-20, 52, 657, 33, 41, 59, 0.93f),
                        Current(17, 57, 1210, 36, 45, 69, 1f),
                        Current(36, 58, 1491, 27, 38, 36, 0.54f),
                        Current(-26, 56, 1758, 33, 40, 61, 0.95f),
                        Current(-10, 56, 2004, 29, 38, 43, 0.58f)
                    };

                default:
                    throw new System.ArgumentOutOfRangeException(nameof(course));
            }
        }

        private static LiftDefinition Current(float x, float y, float z,
            float width, float height, float depth, float strength)
        {
            return new LiftDefinition(new Vector3(x, y, z), new Vector3(width, height, depth), strength);
        }

        private static Material CreateMark(string name, string color)
        {
            Material material = CreateMaterial(name, "Warm Front/Flight Mark");
            material.SetColor("_BaseColor", Swatch(color));
            return material;
        }

        private static Vector2 FindRingPoint(float angle, Vector2 extent)
        {
            float x = Mathf.Cos(angle);
            float y = Mathf.Sin(angle);
            return new Vector2(Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.43f) * extent.x,
                Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), 0.43f) * extent.y);
        }

        private static Mesh BuildRing(string name, Vector2 size, float width)
        {
            Vector3[] vertices = new Vector3[RingSides * 2];
            Color32[] colors = new Color32[vertices.Length];
            int[] indices = new int[RingSides * 6];
            for (int side = 0; side < RingSides; side++)
            {
                float angle = Mathf.PI * 2f * side / RingSides;
                Vector2 inside = FindRingPoint(angle, size);
                Vector2 outside = FindRingPoint(angle, size + Vector2.one * width);
                vertices[side * 2] = new Vector3(inside.x, inside.y, 0f);
                vertices[side * 2 + 1] = new Vector3(outside.x, outside.y, 0f);
                Color32 shade = new(243, 244, 224, 255);
                if (side % 12 < 3)
                {
                    shade = new Color32(255, 195, 141, 255);
                }

                colors[side * 2] = shade;
                colors[side * 2 + 1] = shade;
                int next = (side + 1) % RingSides * 2;
                int triangle = side * 6;
                indices[triangle] = side * 2;
                indices[triangle + 1] = side * 2 + 1;
                indices[triangle + 2] = next;
                indices[triangle + 3] = next;
                indices[triangle + 4] = side * 2 + 1;
                indices[triangle + 5] = next + 1;
            }

            Mesh mesh = new()
            {
                name = name,
                vertices = vertices,
                colors32 = colors,
                triangles = indices
            };

            mesh.RecalculateBounds();
            return SaveCraftMesh(mesh, name);
        }

        private CourseDefinition BuildCourse(Transform parent, int index, out MeshRenderer[] markers)
        {
            string[] names = { "Первый подъём", "Коралловый разлом", "Белый уступ" };
            string[] ids = { "first-ascent", "coral-cut", "white-ledge" };
            float[] heights = { 46f, 52f, 60f };
            Transform course = CreateGroup(names[index], parent, Vector3.zero);
            GateDefinition[] gates = GetGates(index);
            markers = new MeshRenderer[gates.Length];
            Material normal = CreateMark("Ivory Guide Ring", "fff0bd");
            Material finish = CreateMark("Coral Finish Line", "fb987b");

            for (int gate = 0; gate < gates.Length; gate++)
            {
                Material paint = normal;
                if (gate == gates.Length - 1)
                {
                    paint = finish;
                }

                GateDefinition data = gates[gate];
                Vector2 size = new(data.HalfWidth, data.HalfHeight);
                string name = $"Course {index + 1} Gate {gate + 1:00}";
                Mesh ring = BuildRing(name, size, 1.12f);
                markers[gate] = CreateModel(name, course, data.Center, ring, paint);
            }

            BuildCourseWorld(course, index);
            LiftDefinition[] lifts = GetLifts(index);
            BuildAirSeeds(course, lifts);
            BuildFarClouds(course, index, gates[gates.Length - 1].Center.z);
            CourseDefinition definition = course.gameObject.AddComponent<CourseDefinition>();
            definition.Configure(ids[index], names[index], new Vector3(0f, heights[index], 0f), gates,
                lifts, 104f, -7f, 132f);
            course.gameObject.SetActive(index == 0);
            return definition;
        }
    }
}
