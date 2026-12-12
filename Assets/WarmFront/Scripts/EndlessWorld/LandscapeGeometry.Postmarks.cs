using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static Mesh CreatePaperFleck(int index)
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color color = new Color32(255, 75, 35, 255);
            if (index == 1)
            {
                color = new Color32(44, 170, 246, 255);
            }
            else if (index == 2)
            {
                color = new Color32(255, 242, 188, 255);
            }

            Vector3 left = Vector3.left * 0.19f;
            Vector3 top = new Vector3(0.11f, 0.48f, 0.16f);
            Vector3 bottom = new Vector3(-0.15f, -0.48f, 0.22f);
            mesh.AddTwoSidedQuad(left, -left, top - left, top + left, color, PostalSurface);
            mesh.AddTwoSidedQuad(-left, left, bottom + left, bottom - left, color, PostalSurface);
            return mesh.CreateMesh("Airmail confetti");
        }

        public static Mesh CreateSealGlint()
        {
            LandscapeMesh mesh = new LandscapeMesh();
            Color gold = new Color32(255, 210, 41, 255);
            Color white = new Color32(255, 251, 213, 255);
            for (int i = 0; i < 4; i++)
            {
                Quaternion angle = Quaternion.AngleAxis(90f * i, Vector3.forward);
                Vector3 tip = angle * Vector3.up;
                Vector3 corner = angle * new Vector3(0.16f, 0.17f, 0f);
                Vector3 basePoint = angle * Vector3.right;
                mesh.AddTwoSidedQuad(Vector3.zero, tip, corner, basePoint, gold, PostalSurface);
                Vector3 inset = Vector3.back * 0.025f;
                mesh.AddTwoSidedQuad(inset, inset + tip * 0.64f, inset + corner * 0.75f, inset + basePoint * 0.64f,
                    white, PostalSurface);
            }

            return mesh.CreateMesh("Postage glint");
        }

        private static Color ReadParcelColor(ParcelKind kind)
        {
            switch (kind)
            {
                case ParcelKind.Urgent:
                    return new Color32(255, 111, 6, 255);

                case ParcelKind.Fragile:
                    return new Color32(16, 173, 166, 255);

                case ParcelKind.Registered:
                    return new Color32(96, 61, 193, 255);

                case ParcelKind.Golden:
                    return new Color32(255, 183, 15, 255);

                default:
                    return new Color32(243, 52, 33, 255);
            }
        }

        private static void AddParcelMark(LandscapeMesh mesh, ParcelKind kind, Vector3 seal)
        {
            if (kind == ParcelKind.Standard)
            {
                return;
            }

            Color ivory = new Color32(255, 247, 215, 255);
            Color accent = ReadParcelColor(kind);
            Vector3 point = seal + Vector3.back * 0.33f;
            AddRoundel(mesh, point, 1.36f, new Color32(32, 32, 66, 255));
            AddRoundel(mesh, point + Vector3.back * 0.06f, 1.16f, accent);
            point.z -= 0.15f;
            Vector3 top = point + Vector3.up * 0.75f;
            Vector3 left = point + Vector3.left * 0.62f;
            Vector3 right = point + Vector3.right * 0.62f;
            Vector3 bottom = point - Vector3.up * 0.75f;
            switch (kind)
            {
                case ParcelKind.Urgent:
                    mesh.AddTwoSidedQuad(left, top, top + Vector3.right * 0.48f, point, ivory, PostalSurface);
                    mesh.AddTwoSidedQuad(right, bottom, bottom - Vector3.right * 0.48f, point, ivory, PostalSurface);
                    break;

                case ParcelKind.Fragile:
                    mesh.AddTwoSidedQuad(left + Vector3.up * 0.69f, right + Vector3.up * 0.69f,
                        point + Vector3.right * 0.28f, point - Vector3.right * 0.28f, ivory, PostalSurface);
                    AddBox(mesh, point + Vector3.down * 0.28f, new Vector3(0.24f, 0.68f, 0.08f), ivory, PostalSurface);
                    AddBox(mesh, bottom, new Vector3(0.91f, 0.23f, 0.08f), ivory, PostalSurface);
                    break;

                case ParcelKind.Registered:
                    AddBox(mesh, point, new Vector3(1.33f, 1.12f, 0.09f), ivory, PostalSurface);
                    AddRoundel(mesh, point + Vector3.back * 0.08f, 0.36f, accent);
                    break;

                case ParcelKind.Golden:
                    mesh.AddTwoSidedQuad(left, top, right, bottom, new Color32(97, 39, 114, 255), PostalSurface);
                    break;
            }
        }
    }
}
