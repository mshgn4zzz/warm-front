using System;
using System.Collections.Generic;
using UnityEngine;
using WarmFront.Domain.Endless;
using WarmFront.Endless.Unity;
using WarmFront.EndlessWorld;
using Object = UnityEngine.Object;

namespace WarmFront.Editor.QA
{
    public static class FleetArtworkChecks
    {
        private const int FoldSteps = 20;

        public static void Validate(FleetCatalogAsset catalog)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            HashSet<Texture> liveries = new HashSet<Texture>();
            HashSet<Texture> markings = new HashSet<Texture>();
            foreach (FleetPartAsset entry in catalog.Parts)
            {
                Sprite sprite = Resources.Load<Sprite>("WarmFrontFleet/Profiles/" + entry.Id);
                Require(sprite != null, "Missing preview for " + entry.Id);
                switch (entry.Slot)
                {
                    case PartSlot.Coating:
                        ValidateFinish(entry, liveries);
                        break;

                    case PartSlot.Airframe:
                        AirframeMounts mounts = entry.Model.GetComponent<AirframeMounts>();
                        Require(mounts.Markings != null && markings.Add(mounts.Markings),
                            "Missing or duplicate airframe insignia on " + entry.Id);
                        ValidatePrint(entry.Model.transform.Find("Fuselage"), false);
                        break;

                    case PartSlot.Wing:
                        ValidateSweep(entry);
                        break;

                    case PartSlot.Canopy:
                        MeshRenderer glass = entry.Model.transform.Find("Canopy glass").GetComponent<MeshRenderer>();
                        Require(glass.sharedMaterial.GetFloat("_Glass") > 0f, "Missing glass on " + entry.Id);
                        break;
                }
            }

            Debug.Log($"Verified {catalog.Parts.Count} previews, artwork, glazing and folded wing clearance.");
        }

        private static void ValidateFinish(FleetPartAsset part, HashSet<Texture> prints)
        {
            Material paint = part.Paint;
            Require(paint != null && paint.GetFloat("_Printed") > 0f, "Missing print on " + part.Id);
            Texture texture = paint.GetTexture("_Livery");
            Require(texture != null && prints.Add(texture), "Missing or duplicate print on " + part.Id);
        }

        private static void ValidatePrint(Transform panel, bool isWing)
        {
            Require(panel != null, "Missing painted aircraft surface.");
            Mesh mesh = panel.GetComponent<MeshFilter>().sharedMesh;
            List<Vector3> mapping = new List<Vector3>();
            mesh.GetUVs(0, mapping);
            Require(mapping.Count == mesh.vertexCount && mapping.Count != 0, "Missing UV data on " + mesh.name);
            foreach (Vector3 sample in mapping)
            {
                bool isInWingBand = sample.y >= 0.39f && Mathf.Abs(sample.z) > 0.99f;
                Require(isWing == isInWingBand && sample.x >= 0f && sample.x <= 1f,
                    "Out-of-band print mapping on " + mesh.name);
            }
        }

        private static void ValidateSweep(FleetPartAsset part)
        {
            GameObject model = Object.Instantiate(part.Model);
            model.SetActive(false);

            try
            {
                WingMounts mounts = model.GetComponent<WingMounts>();
                MeshFilter starboard = ReadFoil(model, "Starboard Wing Hinge");
                MeshFilter port = ReadFoil(model, "Port Wing Hinge");
                Vector3[] rightSide = starboard.sharedMesh.vertices;
                Vector3[] leftSide = port.sharedMesh.vertices;
                for (int level = 0; level <= GlideTuning.MaximumLevel; level++)
                {
                    mounts.ApplySpan(1f + level * 0.05f, model.transform);
                    for (int step = 0; step <= FoldSteps; step++)
                    {
                        mounts.Pose((float)step / FoldSteps, Vector2.zero, false);
                        CheckClearance(starboard, rightSide, 1f, step == FoldSteps);
                        CheckClearance(port, leftSide, -1f, step == FoldSteps);
                    }
                }
            }
            finally
            {
                Object.Destroy(model);
            }
        }

        private static MeshFilter ReadFoil(GameObject model, string name)
        {
            Transform hinge = model.transform.Find(name);
            Require(hinge != null, "Missing " + name + " in " + model.name);
            MeshFilter foil = hinge.GetComponentInChildren<MeshFilter>(true);
            Require(foil != null && foil.sharedMesh != null, "Missing airfoil in " + model.name);
            ValidatePrint(foil.transform, true);
            return foil;
        }

        private static void CheckClearance(MeshFilter foil, Vector3[] points, float side, bool isFolded)
        {
            Matrix4x4 toWorld = foil.transform.localToWorldMatrix;
            foreach (Vector3 point in points)
            {
                float lateral = toWorld.MultiplyPoint3x4(point).x * side;
                if (lateral <= 0f || isFolded && lateral >= LandscapeLayout.FaultHalfWidth)
                {
                    throw new InvalidOperationException("Wing sweep exceeds clearance on " + foil.sharedMesh.name);
                }
            }
        }

        private static void Require(bool isValid, string message)
        {
            if (isValid == false)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
