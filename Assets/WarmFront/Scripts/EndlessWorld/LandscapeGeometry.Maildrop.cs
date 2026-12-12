using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static Mesh CreateLetter(ParcelKind kind)
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color paper = new Color32(255, 246, 209, 255);
            Color ivory = new Color32(255, 251, 228, 255);
            Color ochre = new Color32(205, 157, 88, 255);
            Color crease = new Color32(112, 63, 40, 255);
            Color scarlet = ReadParcelColor(kind);
            Color blue = new Color32(21, 86, 148, 255);
            Color ink = new Color32(22, 38, 63, 255);
            Color brass = new Color32(255, 201, 49, 255);

            if (kind == ParcelKind.Golden)
            {
                ivory = new Color32(255, 222, 90, 255);
                paper = new Color32(255, 185, 29, 255);
                blue = new Color32(95, 39, 114, 255);
                scarlet = blue;
            }

            AddPaperStack(mesh, new Vector3(0f, 0f, 1.05f), 5.18f, 3.2f, 0.39f, ochre, ivory);
            AddPaperStack(mesh, new Vector3(-0.15f, 0.15f, 0.47f), 5.02f, 3.13f, 0.78f, paper, ochre);
            AddPaperStack(mesh, new Vector3(0.09f, 0.11f, -0.02f), 5.14f, 3.14f, 0.38f, ochre, ivory);
            AddPaperStack(mesh, new Vector3(0f, 0f, -0.48f), 5.2f, 3.2f, 0.59f, paper, ochre);
            AddPaperStack(mesh, new Vector3(0f, 0f, -0.88f), 5.25f, 3.26f, 0.42f, ivory, blue);

            for (int side = -1; side <= 1; side += 2)
            {
                AddLetterEdge(mesh, side, scarlet, blue);
                Vector3 seam = new Vector3(side * 5.15f, -2.57f, -1.12f);
                Vector3 crown = new Vector3(side * 5.15f, 2.67f, -1.12f);
                Vector3 valley = new Vector3(0f, 0.43f, -1.28f);
                mesh.AddTwoSidedQuad(crown, seam, valley, valley + Vector3.up * 0.2f, paper, PostalSurface);
                AddSpar(mesh, seam, valley, 0.15f, ochre);

                float band = side * 3.93f;
                AddBox(mesh, new Vector3(band, 0f, 0.04f), new Vector3(0.51f, 6.7f, 2.64f), crease, PostalSurface);
                AddBox(mesh, new Vector3(band, 0f, 0.04f), new Vector3(0.32f, 6.8f, 2.72f), ochre, PostalSurface);
                AddBox(mesh, new Vector3(band, 2.64f, -1.36f), new Vector3(0.63f, 0.5f, 0.25f), brass, PostalSurface);
            }

            Vector3 left = new Vector3(-5.18f, 2.59f, -1.14f);
            Vector3 right = new Vector3(5.18f, 2.59f, -1.14f);
            Vector3 tip = new Vector3(0f, -1.72f, -1.57f);
            mesh.AddTriangle(left, right, tip, ink, PostalSurface);
            mesh.AddTriangle(left + Vector3.back * 0.07f, right + Vector3.back * 0.07f,
                tip + new Vector3(0f, 0.59f, -0.12f), ivory, PostalSurface);
            Vector3 seal = new Vector3(0f, -0.69f, -1.73f);
            AddRoundel(mesh, seal, 1.23f, crease);
            AddRoundel(mesh, seal + Vector3.back * 0.07f, 1.08f, scarlet);
            AddRoundel(mesh, seal + Vector3.back * 0.14f, 0.76f, brass);
            AddRoundel(mesh, seal + Vector3.back * 0.22f, 0.47f, scarlet);
            AddParcelMark(mesh, kind, seal);
            AddBox(mesh, new Vector3(-2.51f, 1.85f, 1.29f), new Vector3(1.37f, 1.61f, 0.09f), blue, PostalSurface);
            for (int line = 0; line < 3; line++)
            {
                Vector3 center = new Vector3(0.35f, 0.31f - 0.62f * line, 1.28f);
                AddBox(mesh, center, new Vector3(4.4f, 0.17f, 0.12f), ink, PostalSurface);
            }

            return mesh.CreateMesh("Express envelope");
        }

        public static Mesh CreateParachute(ParcelKind kind)
        {
            const int Panels = 12;
            const int Rows = 4;
            LandscapeMesh mesh = new LandscapeMesh();
            Color cream = new Color32(255, 245, 207, 255);
            Color red = ReadParcelColor(kind);
            Color hem = red * 0.58f;
            if (kind == ParcelKind.Golden)
            {
                cream = new Color32(91, 39, 121, 255);
            }

            Color line = new Color32(43, 42, 52, 255);
            for (int panel = 0; panel < Panels; panel++)
            {
                Color cloth = cream;
                if (panel % 2 == 0)
                {
                    cloth = red;
                }

                for (int strip = 0; strip < 2; strip++)
                {
                    float start = (panel + 0.5f * strip) * Mathf.PI * 2f / Panels;
                    float end = start + Mathf.PI / Panels;
                    float a = strip;
                    float b = 1 - strip;
                    for (int row = 0; row < Rows; row++)
                    {
                        float t = (float)row / Rows;
                        float next = (row + 1f) / Rows;
                        Vector3 upper = ReadSilkPoint(start, t, a);
                        Vector3 lower = ReadSilkPoint(start, next, a);
                        Vector3 far = ReadSilkPoint(end, next, b);
                        Vector3 back = ReadSilkPoint(end, t, b);
                        mesh.AddQuad(upper, back, far, lower, cloth, PostalSurface);
                        mesh.AddQuad(upper, lower, far, back, cloth * 0.55f, PostalSurface);
                        if (row == Rows - 1)
                        {
                            Vector3 cuff = Vector3.up * 0.2f;
                            mesh.AddTwoSidedQuad(lower, far, far - cuff, lower - cuff, hem, PostalSurface);
                        }
                    }

                    if (strip == 0)
                    {
                        Vector3 rim = ReadSilkPoint(start, 1f, 0f);
                        Vector3 harness = new Vector3(Mathf.Sign(rim.x) * 3.75f, -6.68f, 0f);
                        AddSpar(mesh, rim, harness, 0.061f, line);
                    }
                }
            }

            AddDrum(mesh, Vector3.up * 4.77f, 1.07f, 0.48f, 0.54f, hem, PostalSurface);
            return mesh.CreateMesh("Silk mail parachute");
        }

        private static Vector3 ReadSilkPoint(float angle, float row, float billow)
        {
            float arc = row * Mathf.PI * 0.5f;
            float radius = 0.63f + (6.63f + billow * 0.44f) * Mathf.Sin(arc);
            float rise = 4.77f * Mathf.Cos(arc) + billow * (0.32f - 0.91f * row * row);
            return new Vector3(radius * Mathf.Cos(angle), rise, radius * Mathf.Sin(angle));
        }

        private static void AddLetterEdge(LandscapeMesh mesh, int side, Color red, Color blue)
        {
            for (int stripe = 0; stripe < 9; stripe++)
            {
                Color color = blue;
                if (stripe % 2 == 0)
                {
                    color = red;
                }

                float x = -4.95f + stripe * 1.11f;
                Vector3 a = new Vector3(x, 2.6f * side, -1.12f);
                Vector3 b = new Vector3(x + 0.31f, 3.23f * side, -1.12f);
                Vector3 width = Vector3.right * 0.68f;
                mesh.AddTwoSidedQuad(a, b, b + width, a + width, color, PostalSurface);
            }
        }

        private static void AddPaperStack(LandscapeMesh mesh, Vector3 center, float x, float y, float depth,
            Color face, Color edge)
        {
            const float Radius = 0.32f;
            Vector3 previous = Vector3.zero;
            for (int corner = 0; corner <= 8; corner++)
            {
                float angle = corner * 0.25f * Mathf.PI + 0.125f * Mathf.PI;
                float px = Mathf.Sign(Mathf.Cos(angle)) * (x - Radius);
                float py = Mathf.Sign(Mathf.Sin(angle)) * (y - Radius);
                if (corner % 4 == 0 || corner % 4 == 3)
                {
                    px += Mathf.Sign(px) * Radius;
                }
                else
                {
                    py += Mathf.Sign(py) * Radius;
                }

                Vector3 point = new Vector3(px, py, 0f);
                if (corner > 0)
                {
                    Vector3 front = center + Vector3.back * (depth * 0.5f);
                    Vector3 back = center + Vector3.forward * (depth * 0.5f);
                    mesh.AddTriangle(front, front + point, front + previous, face, PostalSurface);
                    mesh.AddTriangle(back, back + previous, back + point, face, PostalSurface);
                    mesh.AddQuad(front + previous, front + point, back + point, back + previous, edge, PostalSurface);
                }

                previous = point;
            }
        }
    }
}
