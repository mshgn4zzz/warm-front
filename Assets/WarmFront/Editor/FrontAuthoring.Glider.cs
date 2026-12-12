using UnityEngine;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private static Material CreatePaint(string name, string light, string shadow, float sheen)
        {
            Material material = CreateMaterial(name, "Warm Front/Glider Paint");
            material.SetColor("_BaseColor", Swatch(light));
            material.SetColor("_ShadeColor", Swatch(shadow));
            material.SetFloat("_Sheen", sheen);
            return material;
        }

        private static Mesh Loft(string name, Vector4[] rings, int sides = 24)
        {
            return SaveCraftMesh(FlightSurfaces.CreateHull(name, rings, sides), name);
        }

        private static Mesh MakeFin(string name, Vector3[] perimeter, Vector3 facing)
        {
            return SaveCraftMesh(FlightSurfaces.CreateFin(name, perimeter, facing), name);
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

        private static Transform BuildWing(Transform craft, string name, string label, float side,
            Vector4[] profile, Material coat, Material air, out Transform tip)
        {
            Transform hinge = CreateGroup(label + " Wing Hinge", craft, new Vector3(side * 0.45f, -0.04f, -0.79f));
            string key = name + " " + label + " airfoil";
            Mesh wing = FlightSurfaces.CreateWing(key, profile, side);
            CreateModel(label + " airfoil", hinge, Vector3.zero, SaveCraftMesh(wing, key), coat);
            Vector4 end = profile[profile.Length - 1];
            tip = CreateGroup(label + " filament", hinge, new Vector3(side * end.x, end.y, end.w));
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
