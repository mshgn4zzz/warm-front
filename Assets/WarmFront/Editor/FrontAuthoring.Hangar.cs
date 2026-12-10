using UnityEngine;
using WarmFront.Endless.Unity;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private static Transform AuthorHangar(Transform parent)
        {
            Transform root = CreateGroup("Hangar bay", parent, Vector3.zero);
            PaintHangarPlane(root, "Fresh morning behind the hangar", "8cc2cb", 9.5f,
                new Vector2(-4f, -4.4f), new Vector2(4f, 4.9f));
            PaintHangarPlane(root, "Far hangar foundation", "315158", 8.8f,
                new Vector2(-4f, -5.3f), new Vector2(4f, -0.5f));

            for (int column = -2; column <= 2; column++)
            {
                float x = column * 1.31f;
                PaintHangarPlane(root, "Window mullion " + column, "315565", 8.4f,
                    new Vector2(x - 0.035f, -0.54f), new Vector2(x + 0.035f, 3.55f));
            }

            PaintHangarPlane(root, "Window cross-member", "315565", 8.2f,
                new Vector2(-3.45f, 1.27f), new Vector2(3.45f, 1.33f));
            PaintHangarPlane(root, "Hangar lintel", "263b43", 7.8f,
                new Vector2(-4.05f, 3.35f), new Vector2(4.05f, 5.2f));
            PaintHangarSide(root, -1f);
            PaintHangarSide(root, 1f);
            PaintTurntable(root);
            root.gameObject.SetActive(false);
            return root;
        }

        private static void PaintHangarPlane(Transform parent, string name, string swatch, float depth,
            Vector2 bottom, Vector2 top)
        {
            Vector3[] border =
            {
                new Vector3(bottom.x, bottom.y, depth), new Vector3(bottom.x, top.y, depth),
                new Vector3(top.x, top.y, depth), new Vector3(top.x, bottom.y, depth)
            };
            DrawHangarPanel(parent, name, swatch, border);
        }

        private static void PaintHangarSide(Transform parent, float side)
        {
            Vector3[] outline =
            {
                new Vector3(3.7f * side, 4.7f, 6.7f), new Vector3(2.07f * side, 3.35f, 7.8f),
                new Vector3(2.55f * side, 1.45f, 7.2f), new Vector3(2.48f * side, -0.65f, 7.05f),
                new Vector3(3.7f * side, -3.1f, 6.3f)
            };
            DrawHangarPanel(parent, "Hangar side " + side, "263c47", outline);
        }

        private static void PaintTurntable(Transform parent)
        {
            DrawTurntableDisc(parent, "Turntable rim", "24383d", 2.92f, 0.76f, -0.85f, 5.40f);
            DrawTurntableDisc(parent, "Turntable deck", "556d69", 2.66f, 0.60f, -0.79f, 5.25f);
            DrawTurntableDisc(parent, "Turntable markings", "c4a765", 2.16f, 0.47f, -0.75f, 5.1f);
            DrawTurntableDisc(parent, "Turntable center", "435958", 2.10f, 0.44f, -0.75f, 4.98f);
        }

        private static void DrawTurntableDisc(Transform parent, string name, string swatch, float width,
            float height, float y, float z)
        {
            Vector3[] ring = new Vector3[32];
            for (int index = 0; index < ring.Length; index++)
            {
                float angle = Mathf.PI * 2f * index / ring.Length;
                ring[index] = new Vector3(Mathf.Cos(angle) * width, y + Mathf.Sin(angle) * height, z);
            }

            DrawHangarPanel(parent, name, swatch, ring);
        }

        private static void DrawHangarPanel(Transform parent, string name, string swatch, Vector3[] vertices)
        {
            Material material = CreateMaterial("Bay " + swatch, "WarmFront/Paper Fold");
            Color color = Swatch(swatch);
            material.SetColor("_BaseColor", color);
            material.SetColor("_ShadeColor", color);
            CreateModel(name, parent, Vector3.zero, MakeSurface(name, vertices, Vector3.back), material);
        }
    }
}
