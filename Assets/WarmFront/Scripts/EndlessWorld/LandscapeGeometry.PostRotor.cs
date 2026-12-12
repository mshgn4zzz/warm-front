using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static Mesh CreatePostHelicopter()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color jade = new Color32(23, 164, 112, 255);
            Color forest = new Color32(6, 79, 76, 255);
            Color cream = new Color32(250, 248, 216, 255);
            Color ink = new Color32(24, 42, 63, 255);
            Color gold = new Color32(255, 193, 21, 255);
            Color glass = new Color32(79, 194, 211, 255);
            AddSection(mesh, -8.34f, 0.21f, 0.25f, -6.68f, 0.38f, 0.35f, gold);
            AddSection(mesh, -6.68f, 0.38f, 0.35f, -6.3f, 0.42f, 0.42f, ink);
            AddSection(mesh, -6.3f, 0.42f, 0.42f, -2.7f, 0.81f, 0.98f, jade);
            AddSection(mesh, -2.7f, 0.81f, 0.98f, -1.84f, 1.59f, 1.59f, cream);
            AddSection(mesh, -1.84f, 1.59f, 1.59f, 0.66f, 1.92f, 1.81f, jade);
            AddSection(mesh, 0.66f, 1.92f, 1.81f, 1.14f, 1.96f, 1.89f, ink);
            AddSection(mesh, 1.14f, 1.96f, 1.89f, 2.64f, 1.73f, 1.5f, glass);
            AddSection(mesh, 2.64f, 1.73f, 1.5f, 3.32f, 1.19f, 0.96f, glass);
            AddSection(mesh, 3.32f, 1.19f, 0.96f, 3.69f, 0.42f, 0.38f, forest);
            AddDrum(mesh, Vector3.up * 1.82f, 1.32f, 0.92f, 0.93f, forest, PostalSurface);
            AddDrum(mesh, Vector3.up * 2.44f, 0.31f, 0.31f, 1.39f, ink, PostalSurface);
            AddDrum(mesh, Vector3.up * 3.29f, 0.67f, 0.32f, 0.48f, gold, PostalSurface);
            Vector3 fin = Vector3.back * 8.07f;
            AddBox(mesh, fin + Vector3.up * 0.87f, new Vector3(0.35f, 3.61f, 0.81f), forest, PostalSurface);
            AddBox(mesh, fin + Vector3.up * 2.66f, new Vector3(0.37f, 0.45f, 0.84f), gold, PostalSurface);
            for (int side = -1; side <= 1; side += 2)
            {
                AddBox(mesh, new Vector3(1.74f * side, 0.33f, -0.5f), new Vector3(0.2f, 1.2f, 1.79f),
                    ink, PostalSurface);
                AddBox(mesh, new Vector3(1.84f * side, 0.33f, -0.5f), new Vector3(0.15f, 0.94f, 1.48f),
                    glass, PostalSurface);
                AddBox(mesh, new Vector3(0.88f * side, 1.49f, -1.48f), new Vector3(0.68f, 0.54f, 1.82f),
                    ink, PostalSurface);
                AddBox(mesh, new Vector3(1.22f * side, 0.51f, -6.22f), new Vector3(2.42f, 0.12f, 0.89f),
                    jade, PostalSurface);
                Vector3 foot = new Vector3(side * 1.94f, -2.49f, 0.15f);
                AddBox(mesh, foot, new Vector3(0.29f, 0.28f, 5.37f), ink, PostalSurface);
                AddSpar(mesh, foot + Vector3.forward * 2.63f, foot + new Vector3(0f, 0.52f, 3.33f), 0.27f, gold);
                for (int strut = -1; strut <= 1; strut += 2)
                {
                    Vector3 brace = new Vector3(0.89f * side, -0.93f, strut * 1.19f);
                    AddSpar(mesh, brace, foot + Vector3.forward * (strut * 1.39f), 0.27f, cream);
                }
            }

            return mesh.CreateMesh("Emerald post helicopter");
        }

        public static Mesh CreatePostRotor()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color ink = new Color32(21, 38, 57, 255);
            Color sun = new Color32(255, 180, 27, 255);
            for (int blade = 0; blade < 4; blade++)
            {
                Quaternion angle = Quaternion.Euler(0f, 90f * blade, 0f);
                Vector3 head = angle * Vector3.forward;
                Vector3 edge = angle * Vector3.right * 0.31f;
                Vector3 split = head * 7.59f;
                Vector3 tip = head * 8.49f;
                mesh.AddTwoSidedQuad(-edge, split - edge, split + edge, edge, ink, PostalSurface);
                mesh.AddTwoSidedQuad(split - edge, tip - edge, tip + edge, split + edge, sun, PostalSurface);
            }

            return mesh.CreateMesh("Postal rotor");
        }
    }
}
