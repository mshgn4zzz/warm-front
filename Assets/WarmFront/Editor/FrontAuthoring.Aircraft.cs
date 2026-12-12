using System.Collections.Generic;
using UnityEngine;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private static void AddCanopyFrame(Transform parent, string name, Vector4 ring, Material trim)
        {
            ring.x += 0.029f;
            ring.y += 0.03f;
            Vector4 depth = new Vector4(0f, 0f, 0f, 0.043f);
            Mesh band = Loft(name + " hoop", new[] { ring - depth, ring + depth });
            CreateModel("Canopy hoop", parent, Vector3.zero, band, trim);
        }

        private static void AddFloats(Transform root, Material ink, Material paint, List<MeshRenderer> finish)
        {
            Vector4[] profile =
            {
                new Vector4(0.06f, 0.06f, -0.73f, -2.71f), new Vector4(0.21f, 0.23f, -0.83f, -1.15f),
                new Vector4(0.28f, 0.28f, -0.89f, 0.96f), new Vector4(0.2f, 0.2f, -0.77f, 2.13f),
                new Vector4(0.01f, 0.01f, -0.56f, 2.84f)
            };
            Mesh pontoon = Loft("Puffin pontoon", profile);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 pivot = Vector3.right * (side * 1.19f);
                finish.Add(CreateModel("Float " + side, root, pivot, pontoon, paint));
                for (int brace = -1; brace <= 1; brace += 2)
                {
                    Vector3[] strut =
                    {
                        new Vector3(0.34f, -0.12f, -0.12f), new Vector3(1.2f, -0.85f, -0.12f),
                        new Vector3(1.2f, -0.85f, 0.12f), new Vector3(0.34f, -0.12f, 0.12f)
                    };
                    string part = "Puffin brace " + side;
                    Vector3 at = Vector3.forward * brace * 1.05f;
                    Vector3[] panel = ReflectAcrossSpine(strut, side);
                    CreateModel(part, root, at, MakeSurface(part, panel, Vector3.up), ink);
                    CreateModel(part + " under", root, at, MakeSurface(part + " under", panel, Vector3.down), ink);
                }
            }
        }

        private static void AddTwinBooms(Transform root, Material ink, Material paint, List<MeshRenderer> finish)
        {
            Vector4[] profile =
            {
                new Vector4(0.06f, 0.09f, 0.32f, -4.58f), new Vector4(0.14f, 0.18f, 0.23f, -3.2f),
                new Vector4(0.25f, 0.26f, 0.09f, -0.3f), new Vector4(0.22f, 0.23f, 0.1f, 0.68f),
                new Vector4(0.01f, 0.01f, 0.1f, 1.15f)
            };
            Mesh boom = Loft("Orca boom", profile);
            Vector3[] fin =
            {
                new Vector3(0f, 0.25f, -2.95f), new Vector3(0.21f, 1.55f, -3.78f),
                new Vector3(0.22f, 1.62f, -4.46f), new Vector3(0f, 0.28f, -4.42f)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 pivot = Vector3.right * (side * 1.65f);
                CreateModel("Boom " + side, root, pivot, boom, ink);
                Vector3[] profileSide = ReflectAcrossSpine(fin, side);
                for (int face = -1; face <= 1; face += 2)
                {
                    string label = "Orca fin " + side + " " + face;
                    Mesh mesh = MakeSurface(label, profileSide, Vector3.right * face);
                    finish.Add(CreateModel(label, root, pivot, mesh, paint));
                }
            }

            Vector3[] tail =
            {
                new Vector3(-2.01f, 0.4f, -3.74f), new Vector3(2.01f, 0.4f, -3.74f),
                new Vector3(2.01f, 0.4f, -4.47f), new Vector3(-2.01f, 0.4f, -4.47f)
            };
            AddStabilizer(root, "Orca", 1f, tail, ink);
        }

        private static void AddForeplanes(Transform root, Material paint, List<MeshRenderer> finish)
        {
            Vector3[] fin =
            {
                new Vector3(0.18f, 0.02f, 2.96f), new Vector3(1.86f, 0.36f, 2.16f),
                new Vector3(1.98f, 0.38f, 1.92f), new Vector3(0.18f, 0.02f, 1.95f)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                string name = "Kite foreplane " + side;
                Vector3[] profile = ReflectAcrossSpine(fin, side);
                finish.Add(CreateModel(name, root, Vector3.zero, MakeSurface(name, profile, Vector3.up), paint));
                finish.Add(CreateModel(name + " under", root, Vector3.down * 0.04f,
                    MakeSurface(name + " under", profile, Vector3.down), paint));
            }
        }

        private static Vector4[] ReadOrcaProfile()
        {
            return new[]
            {
                new Vector4(0.03f, 0.03f, 0.13f, -2.31f), new Vector4(0.66f, 0.44f, 0f, -1.02f),
                new Vector4(0.86f, 0.57f, 0f, 0.45f), new Vector4(0.66f, 0.46f, 0.06f, 1.65f),
                new Vector4(0.39f, 0.32f, 0.09f, 2.39f), new Vector4(0.035f, 0.04f, 0.13f, 2.78f)
            };
        }

        private static Vector4[] ReadKiteProfile()
        {
            return new[]
            {
                new Vector4(0.1f, 0.1f, 0.07f, -3.92f), new Vector4(0.68f, 0.32f, 0f, -2.14f),
                new Vector4(0.75f, 0.45f, 0f, -0.43f), new Vector4(0.55f, 0.38f, 0.08f, 0.88f),
                new Vector4(0.32f, 0.22f, 0.03f, 2.41f), new Vector4(0.025f, 0.03f, 0.02f, 4.1f)
            };
        }
    }
}
