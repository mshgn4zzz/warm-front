using UnityEngine;
using WarmFront.Endless.Unity;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private GliderDisplay BuildEndlessCraft(Transform parent)
        {
            Transform craft = BuildGlider(parent, out Transform leftWing, out Transform rightWing);
            Material ivory = CreatePaint("Canvas Ivory", "fffae8", "a0b7bc", 0.30f);
            Material ink = CreatePaint("Sap Blue Underside", "405a7a", "10283f", 0.38f);
            Material glass = CreatePaint("Canopy Glass", "52d2e0", "121e36", 0.88f);
            Material alloy = CreatePaint("Upgrade Brushed Alloy", "dceef4", "4d6680", 0.64f);

            RequirePanel(craft, "Ivory fuselage").sharedMaterial = ivory;
            RequirePanel(craft, "Canopy").sharedMaterial = glass;
            RequirePanel(leftWing, "Wing envelope").sharedMaterial = ivory;
            RequirePanel(rightWing, "Wing envelope").sharedMaterial = ivory;
            RequirePanel(leftWing, "Wing underside").sharedMaterial = ink;
            RequirePanel(rightWing, "Wing underside").sharedMaterial = ink;
            RequirePanel(leftWing, "Reset alignment stripe").sharedMaterial = ink;
            RequirePanel(rightWing, "Reset alignment stripe").sharedMaterial = ink;

            Material[] liveries =
            {
                CreatePaint("Endless Azure", "22bbdd", "136492", 0.58f),
                CreatePaint("Endless Coral", "fa5d4d", "881c39", 0.56f),
                CreatePaint("Endless Mint", "34d39a", "006459", 0.54f),
                CreatePaint("Endless Citrus", "ffc83c", "a45d14", 0.57f),
                CreatePaint("Endless Iris", "9d68f6", "452486", 0.59f)
            };

            MeshRenderer[] paint =
            {
                RequirePanel(leftWing, "Painted wingtip"), RequirePanel(rightWing, "Painted wingtip"),
                RequirePanel(craft, "Port tail fin"), RequirePanel(craft, "Starboard tail fin")
            };

            GameObject[] glideParts = AddParts("Profile fairing", leftWing, rightWing, alloy, 4.65f, 1.1f, 0.50f);
            GameObject[] controlParts = AddParts("Control servo", craft, craft, alloy, 0.36f, 0.56f, 0.27f);
            GameObject[] wingParts = AddParts("Wing latch", leftWing, rightWing, ink, 0.86f, 0.18f, 0.22f);
            TrailRenderer[] trails = craft.GetComponentsInChildren<TrailRenderer>();

            GliderDisplay display = craft.gameObject.AddComponent<GliderDisplay>();
            display.SetUp(leftWing, rightWing, paint, liveries, glideParts, controlParts, wingParts, trails);
            return display;
        }

        private static GameObject[] AddParts(string name, Transform left, Transform right, Material material,
            float span, float length, float height)
        {
            GameObject[] parts = new GameObject[6];
            Mesh mesh = MakeSurface(name, new[]
            {
                new Vector3(-0.15f, 0f, -0.47f), new Vector3(0.15f, 0f, -0.47f),
                new Vector3(0.21f, 0f, 0.23f), new Vector3(-0.10f, 0f, 0.43f)
            }, Vector3.up);

            for (int index = 0; index < parts.Length / 2; index++)
            {
                float chord = -1.02f + index * 0.55f;
                string tier = name + " " + (index + 1);
                Transform port = CreateGroup(tier, left, new Vector3(-span, height, chord));
                Transform starboard = CreateGroup(tier, right, new Vector3(span, height, chord));
                MeshRenderer first = CreateModel("Port", port, Vector3.zero, mesh, material);
                MeshRenderer second = CreateModel("Starboard", starboard, Vector3.zero, mesh, material);
                first.transform.localScale = new Vector3(1f, 1f, length);
                second.transform.localScale = first.transform.localScale;
                parts[index * 2] = port.gameObject;
                parts[index * 2 + 1] = starboard.gameObject;
            }

            return parts;
        }

        private static MeshRenderer RequirePanel(Transform craft, string name)
        {
            return craft.Find(name).GetComponent<MeshRenderer>();
        }

        private static void AddPaperGlider(Transform parent, string name, string color, string shadow,
            float phase, float span, float lane, float scale)
        {
            Material paper = CreateMaterial(name, "WarmFront/Paper Fold");
            Material fold = CreateMaterial(name + " fold", "WarmFront/Paper Fold");
            Color pigment = Swatch(color);
            Color shade = Swatch(shadow);
            paper.SetColor("_BaseColor", pigment);
            paper.SetColor("_ShadeColor", shade);
            fold.SetColor("_BaseColor", Color.Lerp(shade, pigment, 0.56f));
            fold.SetColor("_ShadeColor", shade);
            Transform plane = CreateGroup(name, parent, new Vector3(lane, 0f, 4.4f));
            plane.localScale = Vector3.one * scale;
            Vector3[] spine =
            {
                new Vector3(0f, 0.09f, 1.45f), new Vector3(0f, -0.39f, -0.67f),
                new Vector3(0f, -0.16f, -1.02f), new Vector3(0f, 0.10f, -0.82f)
            };

            CreateModel("Port crease", plane, Vector3.left * 0.006f,
                MakeSurface("Paper Port Crease", spine, Vector3.left), fold);
            CreateModel("Starboard crease", plane, Vector3.right * 0.006f,
                MakeSurface("Paper Starboard Crease", spine, Vector3.right), fold);
            Transform left = AddPaperWing(plane, -1f, "Port", paper, fold);
            Transform right = AddPaperWing(plane, 1f, "Starboard", paper, fold);
            plane.gameObject.AddComponent<PaperFlight>().SetUp(left, right, phase, span, lane);
        }

        private static Transform AddPaperWing(Transform plane, float side, string label, Material paper,
            Material fold)
        {
            Transform wing = CreateGroup(label + " paper hinge", plane, new Vector3(side * 0.009f, 0.1f, 0f));
            Vector3[] sheet = ReflectAcrossSpine(new[]
            {
                new Vector3(0f, 0f, 1.43f), new Vector3(1.02f, 0.04f, -0.63f),
                new Vector3(0.20f, 0f, -0.80f), new Vector3(0f, -0.06f, -0.70f)
            }, side);

            CreateModel("Paper top", wing, Vector3.zero,
                MakeSurface("Paper " + label + " Top", sheet, Vector3.up), paper);
            CreateModel("Paper underside", wing, Vector3.down * 0.007f,
                MakeSurface("Paper " + label + " Back", sheet, Vector3.down), fold);
            return wing;
        }
    }
}
