using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static Mesh CreatePostBalloon()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color berry = new Color32(209, 34, 91, 255);
            Color rose = new Color32(250, 85, 109, 255);
            Color yellow = new Color32(255, 202, 44, 255);
            Color cream = new Color32(255, 245, 208, 255);
            Color plum = new Color32(73, 29, 72, 255);
            const int Gores = 16;
            for (int panel = 0; panel < Gores; panel++)
            {
                Color cloth = berry;
                if (panel % 2 == 0)
                {
                    cloth = cream;
                }
                else if (panel % 4 == 1)
                {
                    cloth = rose;
                }

                for (int row = 0; row < 12; row++)
                {
                    Color dye = cloth;
                    if (row == 1 || row == 6 || row == 10)
                    {
                        dye = yellow;
                    }
                    else if (row == 0 || row == 5 && panel % 2 == 0)
                    {
                        dye = plum;
                    }

                    for (int half = 0; half < 2; half++)
                    {
                        int index = panel * 2 + half;
                        Vector3 a = ReadBalloonPoint(index, row);
                        Vector3 b = ReadBalloonPoint(index + 1, row);
                        Vector3 c = ReadBalloonPoint(index + 1, row + 1);
                        Vector3 d = ReadBalloonPoint(index, row + 1);
                        mesh.AddTwoSidedQuad(a, b, c, d, dye, PostalSurface);
                    }
                }
            }

            AddDrum(mesh, Vector3.up * 12.43f, 1.94f, 1.19f, 0.6f, plum, PostalSurface);
            AddDrum(mesh, Vector3.down * 10.71f, 2.19f, 2.46f, 1.16f, plum, PostalSurface);
            AddDrum(mesh, Vector3.down * 12.66f, 0.39f, 1.31f, 2.5f, yellow, LandscapeMesh.Lamp);
            return mesh.CreateMesh("Rose mail balloon");
        }

        public static Mesh CreatePostAirship()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color gold = new Color32(255, 173, 25, 255);
            Color rust = new Color32(224, 71, 22, 255);
            Color sun = new Color32(255, 219, 108, 255);
            Color cream = new Color32(255, 248, 216, 255);
            Color navy = new Color32(24, 55, 87, 255);
            Color blue = new Color32(63, 180, 203, 255);
            const int Ribs = 16;
            for (int row = 0; row < 16; row++)
            {
                for (int rib = 0; rib < Ribs; rib++)
                {
                    Color cloth = gold;
                    if (rib >= 8)
                    {
                        cloth = rust;
                    }
                    else if (rib >= 2 && rib < 6)
                    {
                        cloth = sun;
                    }

                    if (rib == 0 || rib == 7 || rib == 15 || rib == 8 || row == 3 || row == 13)
                    {
                        cloth = cream;
                    }

                    if (row == 2 || row == 14 || row == 0)
                    {
                        cloth = navy;
                    }

                    Vector3 a = ReadBlimpPoint(rib, row);
                    Vector3 b = ReadBlimpPoint(rib + 1, row);
                    Vector3 c = ReadBlimpPoint(rib + 1, row + 1);
                    Vector3 d = ReadBlimpPoint(rib, row + 1);
                    mesh.AddTwoSidedQuad(a, b, c, d, cloth, PostalSurface);
                }
            }

            AddBox(mesh, new Vector3(0f, -7.01f, 0.82f), new Vector3(3.43f, 2.32f, 9.16f), navy, PostalSurface);
            AddBox(mesh, new Vector3(0f, -7.16f, 0.82f), new Vector3(3.53f, 0.93f, 9.25f), blue, PostalSurface);
            for (int index = 0; index < 4; index++)
            {
                Quaternion angle = Quaternion.AngleAxis(index * 90f, Vector3.forward);
                Vector3 root = angle * new Vector3(0f, 2.91f, -13.1f);
                Vector3 top = angle * new Vector3(0f, 9.62f, -17.32f);
                Vector3 nose = angle * new Vector3(0f, 8.44f, -12.64f);
                Vector3 tip = angle * new Vector3(0f, 4.38f, -7.79f);
                mesh.AddTwoSidedQuad(root, top, nose, tip, navy, PostalSurface);
                mesh.AddTwoSidedQuad(top, top * 1.08f, nose * 1.08f, nose, gold, PostalSurface);
                AddBox(mesh, new Vector3(0f, -7.1f, 2.93f - index * 1.74f), new Vector3(3.62f, 1.52f, 0.21f),
                    navy, PostalSurface);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                AddBox(mesh, new Vector3(side * 4.35f, -4.96f, -2.72f),
                    new Vector3(1.38f, 1.29f, 4.23f), navy, PostalSurface);
                AddBox(mesh, new Vector3(side * 4.35f, -4.96f, -4.64f),
                    new Vector3(1.48f, 1.34f, 0.51f), gold, PostalSurface);
            }

            return mesh.CreateMesh("Marigold airmail dirigible");
        }

        public static Mesh CreatePostBasket()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color linen = new Color32(247, 185, 71, 255);
            Color walnut = new Color32(94, 47, 21, 255);
            Color oak = new Color32(188, 94, 33, 255);
            Color cream = new Color32(255, 246, 202, 255);
            Color red = new Color32(222, 38, 42, 255);
            Color ink = new Color32(28, 41, 58, 255);
            AddBox(mesh, Vector3.down * 1.8f, new Vector3(5.72f, 0.46f, 3.78f), walnut, PostalSurface);
            for (int side = -1; side <= 1; side += 2)
            {
                AddBox(mesh, Vector3.right * (side * 2.79f), new Vector3(0.39f, 3.67f, 3.87f), oak, PostalSurface);
                for (int row = 0; row < 5; row++)
                {
                    Vector3 point = new Vector3(0f, -1.32f + row * 0.67f, side * 1.73f);
                    AddBox(mesh, point, new Vector3(5.6f + row * 0.12f, 0.65f, 0.36f), linen, PostalSurface);
                }

                AddBox(mesh, new Vector3(0f, 1.91f, 1.79f * side), new Vector3(6.26f, 0.63f, 0.55f),
                    walnut, PostalSurface);
                AddBox(mesh, new Vector3(2.42f * side, 0f, -1.92f), new Vector3(0.36f, 4.26f, 0.32f),
                    walnut, PostalSurface);
            }

            AddBox(mesh, Vector3.back * 2f, new Vector3(3.69f, 2.8f, 0.14f), ink, PostalSurface);
            AddBox(mesh, Vector3.back * 2.18f, new Vector3(3.29f, 2.36f, 0.11f), cream, PostalSurface);
            Vector3 seal = new Vector3(0f, -0.23f, -2.37f);
            for (int side = -1; side <= 1; side += 2)
            {
                AddSpar(mesh, seal, new Vector3(1.65f * side, 1.16f, -2.37f), 0.28f, ink);
            }

            AddRoundel(mesh, seal + Vector3.back * 0.13f, 0.52f, red);
            return mesh.CreateMesh("Mail basket");
        }

        private static Vector3 ReadBalloonPoint(int index, int row)
        {
            float t = row / 12f;
            float angle = index * Mathf.PI / 16f;
            float radius = 2.2f * (1f - t) + 10.37f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)), 0.74f);
            radius *= 0.69f + 0.51f * t;
            if (index % 2 == 1)
            {
                radius *= 1.047f;
            }

            return new Vector3(Mathf.Cos(angle) * radius, -10.26f + 22.81f * t, Mathf.Sin(angle) * radius);
        }

        private static Vector3 ReadBlimpPoint(int rib, int row)
        {
            float angle = rib * Mathf.PI / 8f;
            float radius = 0.18f + Mathf.Sin(row * Mathf.PI / 16f);
            float z = (row - 8f) * 2.09f;
            return new Vector3(Mathf.Cos(angle) * 6.29f * radius, Mathf.Sin(angle) * 5.79f * radius, z);
        }
    }
}
