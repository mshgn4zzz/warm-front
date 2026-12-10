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

        private Transform BuildGlider(Transform world, out Transform leftWing, out Transform rightWing)
        {
            Material ivory = CreatePaint("Canvas Ivory", "fff2ca", "809f99", 0.21f);
            Material coral = CreatePaint("Alpine Vermilion", "ee7f60", "91485b", 0.18f);
            Material canopy = CreatePaint("Canopy Glass", "4f9495", "203f4b", 0.92f);
            Material seam = CreatePaint("Servo Housing", "5a8886", "284a50", 0.1f);
            Material trace = CreateMaterial("Vapor Wake", "Warm Front/Wing Trace");
            trace.SetColor("_BaseColor", Swatch("f8f2d6"));

            Transform craft = CreateGroup("Kestrel • Touring Glider", world, new Vector3(0f, 46f, 0f));
            Mesh fuselage = Loft("Fuselage", new[]
            {
                new Vector4(0.04f, 0.06f, 0.19f, -4.25f),
                new Vector4(0.23f, 0.25f, 0.15f, -2.72f),
                new Vector4(0.46f, 0.42f, 0.04f, -1.08f),
                new Vector4(0.63f, 0.46f, 0.03f, 0.25f),
                new Vector4(0.52f, 0.39f, 0.10f, 1.55f),
                new Vector4(0.32f, 0.24f, 0.09f, 2.47f),
                new Vector4(0.055f, 0.06f, 0.06f, 3.03f)
            });
            CreateModel("Ivory fuselage", craft, Vector3.zero, fuselage, ivory);

            Mesh glazing = Loft("Swept Canopy", new[]
            {
                new Vector4(0.05f, 0.03f, 0.39f, -0.74f),
                new Vector4(0.4f, 0.22f, 0.48f, -0.24f),
                new Vector4(0.42f, 0.32f, 0.46f, 0.57f),
                new Vector4(0.34f, 0.21f, 0.42f, 1.29f),
                new Vector4(0.04f, 0.02f, 0.37f, 1.94f)
            });
            CreateModel("Canopy", craft, Vector3.zero, glazing, canopy);
            leftWing = BuildWing(craft, "Port", -1f, ivory, coral, seam, trace);
            rightWing = BuildWing(craft, "Starboard", 1f, ivory, coral, seam, trace);

            Vector3[] fin =
            {
                new Vector3(0f, 0.21f, -2.37f), new Vector3(0.04f, 1.54f, -3.50f),
                new Vector3(0.02f, 1.61f, -4.14f), new Vector3(0f, 0.20f, -4.27f)
            };
            CreateModel("Port tail fin", craft, Vector3.zero, MakeSurface("Port Fin", fin, Vector3.left), coral);
            CreateModel("Starboard tail fin", craft, Vector3.zero, MakeSurface("Starboard Fin", fin, Vector3.right), coral);

            Vector3[] stabilizer =
            {
                new Vector3(0f, 0.18f, -3.04f), new Vector3(1.64f, 0.30f, -3.75f),
                new Vector3(1.84f, 0.43f, -4.13f), new Vector3(0f, 0.18f, -4.28f)
            };
            Vector3[] port = ReflectAcrossSpine(stabilizer, -1f);
            CreateModel("Port stabilizer", craft, Vector3.zero, MakeSurface("Port Tail", port, Vector3.up), ivory);
            CreateModel("Starboard stabilizer", craft, Vector3.zero,
                MakeSurface("Starboard Tail", stabilizer, Vector3.up), ivory);
            return craft;
        }

        private Transform BuildWing(Transform craft, string label, float side,
            Material ivory, Material coral, Material seam, Material air)
        {
            Transform hinge = CreateGroup(label + " Wing Hinge", craft, new Vector3(side * 0.53f, -0.06f, -0.13f));
            Vector3[] border =
            {
                new Vector3(0f, 0f, 1.16f), new Vector3(0f, 0f, -1.52f),
                new Vector3(2.07f, 0.14f, -1.70f), new Vector3(5.35f, 0.47f, -1.11f),
                new Vector3(5.49f, 0.51f, -0.78f), new Vector3(4.22f, 0.39f, -0.05f),
                new Vector3(2.12f, 0.14f, 0.64f)
            };
            Vector3[] sideBorder = ReflectAcrossSpine(border, side);
            Mesh upper = MakeSurface(label + " Wing upper", sideBorder, Vector3.up);
            Mesh lower = MakeSurface(label + " Wing lower", sideBorder, Vector3.down);
            CreateModel("Wing envelope", hinge, Vector3.zero, upper, ivory);
            CreateModel("Wing underside", hinge, new Vector3(0f, -0.068f, 0f), lower, seam);

            Vector3[] trim =
            {
                new Vector3(4.03f, 0.392f, -0.12f), new Vector3(3.43f, 0.315f, -1.46f),
                new Vector3(5.35f, 0.489f, -1.11f), new Vector3(5.49f, 0.529f, -0.78f),
                new Vector3(4.22f, 0.409f, -0.06f)
            };
            Mesh panel = MakeSurface(label + " Coral Trim", ReflectAcrossSpine(trim, side), Vector3.up);
            CreateModel("Painted wingtip", hinge, Vector3.zero, panel, coral);

            Vector3[] band =
            {
                new Vector3(1.70f, 0.124f, 0.74f), new Vector3(1.40f, 0.106f, -1.61f),
                new Vector3(1.56f, 0.118f, -1.62f), new Vector3(1.87f, 0.139f, 0.70f)
            };
            Mesh line = MakeSurface(label + " Hinge Band", ReflectAcrossSpine(band, side), Vector3.up);
            CreateModel("Reset alignment stripe", hinge, Vector3.up * 0.019f, line, seam);

            Transform tip = CreateGroup("Condensation filament", hinge, new Vector3(side * 5.32f, 0.49f, -1.13f));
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
