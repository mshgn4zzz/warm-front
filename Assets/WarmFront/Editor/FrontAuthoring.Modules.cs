using UnityEngine;
using WarmFront.Endless.Unity;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private static GameObject BuildWingModule(string name, Vector4[] profile, float span, float chord, float sweep)
        {
            const float PivotOffset = 0.66f;
            for (int i = 0; i < profile.Length; i++)
            {
                profile[i].z += PivotOffset;
                profile[i].w += PivotOffset;
            }

            Transform module = new GameObject(name + " wing").transform;
            module.localScale = new Vector3(span, 1f, chord);
            Material coat = CreatePaint("Fleet primer", "47bdd7", "245a77", 0.51f);
            Material trace = CreateMaterial("Vapor Wake", "Warm Front/Wing Trace");
            trace.SetColor("_BaseColor", Swatch("f8f2d6"));

            Transform port = BuildWing(module, name, "Port", -1f, profile, coat, trace, out Transform tipPort);
            Transform starboard = BuildWing(module, name, "Starboard", 1f, profile, coat, trace,
                out Transform tipStarboard);
            MeshRenderer[] paint = module.GetComponentsInChildren<MeshRenderer>();
            WingMounts mounts = module.gameObject.AddComponent<WingMounts>();
            mounts.SetUp(port, starboard, tipPort, tipStarboard, paint, module.GetComponentsInChildren<TrailRenderer>(),
                sweep);
            mounts.Pose(0f, Vector2.zero, false);
            return SaveFleetPrefab(module, "Wing " + name);
        }

        private static GameObject BuildCanopy(string name, Vector4[] rings, string light, string dark, int sides,
            params int[] hoops)
        {
            Transform module = new GameObject(name + " cockpit").transform;
            Material glaze = CreatePaint("Cockpit " + name, light, dark, 0.87f);
            glaze.SetFloat("_Glass", 1f);
            CreateModel("Canopy glass", module, Vector3.zero, Loft(name + " canopy", rings, sides), glaze);
            Material trim = CreatePaint("Canopy frame", "294358", "0e1e33", 0.46f);

            Vector4[] sill = new Vector4[rings.Length];
            for (int i = 0; i < rings.Length; i++)
            {
                Vector4 ring = rings[i];
                sill[i] = new Vector4(ring.x + 0.039f, 0.071f, ring.z - 0.029f, ring.w);
            }

            CreateModel("Cockpit sill", module, Vector3.zero, Loft(name + " sill", sill, 12), trim);
            foreach (int index in hoops)
            {
                if (index <= 0 || index >= rings.Length - 1)
                {
                    throw new System.ArgumentOutOfRangeException(nameof(hoops));
                }

                Vector4 ring = rings[index];
                ring.x += 0.022f;
                ring.y += 0.034f;
                Vector4 tangent = (rings[index + 1] - rings[index - 1]).normalized * 0.042f;
                string band = name + " arch " + index;
                Mesh hoop = Loft(band, new[] { ring - tangent, ring + tangent }, sides);
                CreateModel(band, module, Vector3.zero, hoop, trim);
            }

            return SaveFleetPrefab(module, "Canopy " + name);
        }
    }
}
