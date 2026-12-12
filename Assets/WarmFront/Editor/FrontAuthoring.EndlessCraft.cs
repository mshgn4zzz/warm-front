using UnityEditor;
using UnityEngine;
using WarmFront.Endless.Unity;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private const float FoldHeight = 0.1f;
        private const float PaperNose = 1.43f;
        private const float FoldEnd = -0.8f;

        private static void AddPaperGlider(Transform parent, string name, string color, string shadow,
            float phase, float span, float lane, float scale)
        {
            Material paper = CreateMaterial(name, "WarmFront/Paper Fold");
            Material fold = CreateMaterial(name + " fold", "WarmFront/Paper Fold");
            Color pigment = Swatch(color);
            Color shade = Swatch(shadow);
            paper.SetColor("_BaseColor", pigment);
            paper.SetColor("_ShadeColor", shade);
            paper.SetFloat("_Stripe", 1f);
            fold.SetColor("_BaseColor", Color.Lerp(shade, pigment, 0.56f));
            fold.SetColor("_ShadeColor", shade);
            Transform plane = CreateGroup(name, parent, new Vector3(lane, 0f, 4.4f));
            plane.localScale = Vector3.one * scale;
            Vector3[] spine =
            {
                new Vector3(0f, FoldHeight, PaperNose), new Vector3(0f, -0.39f, -0.67f),
                new Vector3(0f, -0.16f, -1.02f), new Vector3(0f, FoldHeight, FoldEnd)
            };

            CreateModel("Port crease", plane, Vector3.zero,
                MakeSurface("Paper Port Crease", spine, Vector3.left), fold);
            CreateModel("Starboard crease", plane, Vector3.zero,
                MakeSurface("Paper Starboard Crease", spine, Vector3.right), fold);
            Transform left = AddPaperWing(plane, -1f, "Port", paper, fold);
            Transform right = AddPaperWing(plane, 1f, "Starboard", paper, fold);
            Material vapor = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Art/Materials/Vapor Wake.mat");
            if (vapor == null)
            {
                throw new System.InvalidOperationException("The paper glider vapor material is missing.");
            }

            plane.gameObject.AddComponent<PaperFlight>().SetUp(left, right, vapor, phase, span, lane);
        }

        private static Transform AddPaperWing(Transform plane, float side, string label, Material paper,
            Material fold)
        {
            Transform wing = CreateGroup(label + " paper hinge", plane, Vector3.up * FoldHeight);
            Vector3[] sheet = ReflectAcrossSpine(new[]
            {
                new Vector3(0f, 0f, PaperNose), new Vector3(1.02f, 0.04f, -0.63f),
                new Vector3(0.20f, 0f, -0.80f), new Vector3(0f, 0f, FoldEnd)
            }, side);

            CreateModel("Paper top", wing, Vector3.zero,
                MakeSurface("Paper " + label + " Top", sheet, Vector3.up), paper);
            CreateModel("Paper underside", wing, Vector3.zero,
                MakeSurface("Paper " + label + " Back", sheet, Vector3.down), fold);
            return wing;
        }
    }
}
