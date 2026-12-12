using UnityEngine;
using WarmFront.Endless.Unity;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private static GameObject BuildKestrel()
        {
            AirframeDraft draft = CreateBody("Kestrel", ReadKestrelProfile());
            AddUprightTail(draft, 1.58f, 0.27f, 1.73f);
            return SaveBody(draft, 0f, new Vector2(0f, -0.02f));
        }

        private static GameObject BuildSwift()
        {
            AirframeDraft draft = CreateBody("Swift", ReadSwiftProfile());
            AddSweptTail(draft, 1.76f, 1.12f);
            return SaveBody(draft, 0.2f, new Vector2(-0.041f, 0.15f));
        }

        private static GameObject BuildAlbatross()
        {
            AirframeDraft draft = CreateBody("Albatross", ReadAlbatrossProfile());
            AddUprightTail(draft, 2.12f, 1.96f, 2.19f);
            return SaveBody(draft, -0.16f, new Vector2(0.085f, -0.22f));
        }

        private static GameObject BuildPuffin()
        {
            AirframeDraft draft = CreateBody("Puffin", ReadPuffinProfile());
            AddFloats(draft);
            AddUprightTail(draft, 1.7f, 0.72f, 1.87f);
            return SaveBody(draft, 0.13f, new Vector2(0.036f, -0.02f));
        }

        private static GameObject BuildOrca()
        {
            AirframeDraft draft = CreateBody("Orca", ReadOrcaProfile());
            AddTwinBooms(draft);
            return SaveBody(draft, 0f, new Vector2(0.079f, 0.19f));
        }

        private static GameObject BuildKite()
        {
            AirframeDraft draft = CreateBody("Kite", ReadKiteProfile());
            Vector3[] foreplane =
            {
                new Vector3(0.12f, 0.02f, 2.96f), new Vector3(1.86f, 0.36f, 2.16f),
                new Vector3(1.98f, 0.38f, 1.92f), new Vector3(0.12f, 0.02f, 1.95f)
            };

            AddPair(draft, "foreplane", foreplane);
            AddSweptTail(draft, 1.25f, 1.55f);
            return SaveBody(draft, -0.55f, new Vector2(-0.036f, -0.17f));
        }

        private static AirframeDraft CreateBody(string name, Vector4[] outline)
        {
            Material trim = CreatePaint("Fleet underside", "395b70", "0b253d", 0.34f);
            Material coat = CreatePaint("Fleet primer", "47bdd7", "245a77", 0.51f);
            AirframeDraft draft = new AirframeDraft(name, outline[0].w, coat, trim);
            Mesh shell = Loft(name + " fuselage", outline);
            draft.Panels.Add(CreateModel("Fuselage", draft.Root, Vector3.zero, shell, coat));
            return draft;
        }

        private static GameObject SaveBody(AirframeDraft draft, float wingOffset, Vector2 canopyOffset)
        {
            Vector4[] fairing =
            {
                new Vector4(0.27f, 0.11f, -0.035f, -1.64f), new Vector4(0.57f, 0.15f, -0.015f, -1.24f),
                new Vector4(0.75f, 0.206f, -0.014f, -0.53f), new Vector4(0.67f, 0.19f, -0.035f, 0.25f),
                new Vector4(0.38f, 0.11f, -0.037f, 0.83f)
            };

            Mesh joint = Loft("Wing fairing", fairing);
            Vector3 hinge = Vector3.forward * wingOffset;
            CreateModel("Shoulder fairing", draft.Root, hinge, joint, draft.Trim);
            Transform wing = CreateGroup("Wing socket", draft.Root, hinge);
            Vector3 cabin = new Vector3(0f, canopyOffset.x, canopyOffset.y);
            Transform canopy = CreateGroup("Cockpit socket", draft.Root, cabin);
            AirframeMounts mounts = draft.Root.gameObject.AddComponent<AirframeMounts>();
            mounts.SetUp(wing, canopy, draft.Panels.ToArray(), LoadArtwork(draft.Name));
            return SaveFleetPrefab(draft.Root, "Airframe " + draft.Name);
        }

        private static void AddUprightTail(AirframeDraft draft, float height, float shelf, float span)
        {
            float tail = draft.Tail;
            Vector3[] fin =
            {
                new Vector3(0f, 0.14f, tail + 1.9f), new Vector3(0f, height * 0.9f, tail + 0.74f),
                new Vector3(0f, height, tail + 0.1f), new Vector3(0f, 0.18f, tail)
            };

            Mesh crest = MakeFin(draft.Name + " rudder", fin, Vector3.right);
            draft.Panels.Add(CreateModel("Tail fin", draft.Root, Vector3.zero, crest, draft.Coat));
            Vector3[] stabilizer =
            {
                new Vector3(0f, shelf, tail + 1.04f), new Vector3(span, shelf + 0.04f, tail + 0.47f),
                new Vector3(span + 0.19f, shelf + 0.07f, tail + 0.13f), new Vector3(0f, shelf, tail)
            };

            AddPair(draft, "stabilizer", stabilizer);
        }

        private static void AddSweptTail(AirframeDraft draft, float span, float height)
        {
            float tail = draft.Tail;
            Vector3[] rudder =
            {
                new Vector3(0.06f, 0.11f, tail + 1.35f), new Vector3(span * 0.89f, height * 0.91f, tail + 0.22f),
                new Vector3(span, height, tail - 0.42f), new Vector3(0.03f, 0.15f, tail - 0.04f)
            };

            AddPair(draft, "swept rudder", rudder);
        }

        private static void AddPair(AirframeDraft draft, string label, Vector3[] perimeter)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                string name = draft.Name + " " + label + " " + side;
                Mesh surface = MakeFin(name, ReflectAcrossSpine(perimeter, side), Vector3.up);
                draft.Panels.Add(CreateModel(name, draft.Root, Vector3.zero, surface, draft.Coat));
            }
        }

        private static void AddFloats(AirframeDraft draft)
        {
            Vector4[] profile =
            {
                new Vector4(0.06f, 0.06f, -0.91f, -2.71f), new Vector4(0.21f, 0.23f, -1f, -1.15f),
                new Vector4(0.31f, 0.31f, -1.06f, 0.96f), new Vector4(0.22f, 0.21f, -0.94f, 2.13f),
                new Vector4(0.03f, 0.04f, -0.71f, 2.84f)
            };

            Mesh pontoon = Loft("Puffin pontoon", profile);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 pivot = Vector3.right * (side * 1.19f);
                draft.Panels.Add(CreateModel("Float " + side, draft.Root, pivot, pontoon, draft.Coat));
                Vector3[] strut =
                {
                    new Vector3(0.29f, -0.08f, 0.14f), new Vector3(1.2f, -1.03f, 0.07f),
                    new Vector3(1.2f, -1.03f, -0.17f), new Vector3(0.29f, -0.08f, -0.17f)
                };

                string part = "Puffin brace " + side;
                Mesh brace = MakeFin(part, ReflectAcrossSpine(strut, side), Vector3.up);
                CreateModel(part + " aft", draft.Root, Vector3.back * 1.05f, brace, draft.Trim);
                CreateModel(part + " forward", draft.Root, Vector3.forward * 1.05f, brace, draft.Trim);
            }
        }

        private static void AddTwinBooms(AirframeDraft draft)
        {
            Vector4[] profile =
            {
                new Vector4(0.06f, 0.09f, 0.32f, -4.58f), new Vector4(0.14f, 0.18f, 0.23f, -3.2f),
                new Vector4(0.25f, 0.26f, 0.09f, -0.3f), new Vector4(0.22f, 0.23f, 0.1f, 0.68f),
                new Vector4(0.02f, 0.02f, 0.1f, 1.15f)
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
                CreateModel("Boom " + side, draft.Root, pivot, boom, draft.Trim);
                string label = "Orca fin " + side;
                Mesh mesh = MakeFin(label, ReflectAcrossSpine(fin, side), Vector3.right);
                draft.Panels.Add(CreateModel(label, draft.Root, pivot, mesh, draft.Coat));
            }

            Vector3[] tail =
            {
                new Vector3(-2.01f, 0.4f, -3.74f), new Vector3(2.01f, 0.4f, -3.74f),
                new Vector3(2.01f, 0.4f, -4.47f), new Vector3(-2.01f, 0.4f, -4.47f)
            };

            Mesh brace = MakeFin("Orca stabilizer", tail, Vector3.up);
            draft.Panels.Add(CreateModel("Stabilizer", draft.Root, Vector3.zero, brace, draft.Coat));
            Vector3[] spar =
            {
                new Vector3(-1.65f, -0.075f, 0.48f), new Vector3(1.65f, -0.075f, 0.48f),
                new Vector3(1.65f, -0.075f, -0.58f), new Vector3(-1.65f, -0.075f, -0.58f)
            };

            CreateModel("Cross spar", draft.Root, Vector3.zero, MakeFin("Orca spar", spar, Vector3.up), draft.Trim);
        }

        private static Vector4[] ReadPuffinProfile()
        {
            return new[]
            {
                new Vector4(0.08f, 0.09f, 0.21f, -3.8f), new Vector4(0.26f, 0.27f, 0.12f, -2.4f),
                new Vector4(0.55f, 0.39f, 0.02f, -1.14f), new Vector4(0.73f, 0.55f, -0.02f, 0.35f),
                new Vector4(0.66f, 0.47f, 0.015f, 1.5f), new Vector4(0.4f, 0.29f, 0.04f, 2.33f),
                new Vector4(0.055f, 0.065f, 0.07f, 2.87f)
            };
        }

        private static Vector4[] ReadKestrelProfile()
        {
            return new[]
            {
                new Vector4(0.04f, 0.06f, 0.19f, -4.25f), new Vector4(0.23f, 0.25f, 0.15f, -2.72f),
                new Vector4(0.46f, 0.42f, 0.04f, -1.08f), new Vector4(0.63f, 0.46f, 0.03f, 0.25f),
                new Vector4(0.52f, 0.39f, 0.10f, 1.55f), new Vector4(0.32f, 0.24f, 0.09f, 2.47f),
                new Vector4(0.055f, 0.06f, 0.06f, 3.03f)
            };
        }

        private static Vector4[] ReadSwiftProfile()
        {
            return new[]
            {
                new Vector4(0.04f, 0.05f, 0.13f, -3.60f), new Vector4(0.15f, 0.17f, 0.10f, -2.63f),
                new Vector4(0.38f, 0.30f, 0.02f, -1.12f), new Vector4(0.52f, 0.38f, 0.07f, 0.38f),
                new Vector4(0.40f, 0.29f, 0.12f, 1.88f), new Vector4(0.22f, 0.15f, 0.10f, 3.00f),
                new Vector4(0.035f, 0.035f, 0.07f, 3.65f)
            };
        }

        private static Vector4[] ReadAlbatrossProfile()
        {
            return new[]
            {
                new Vector4(0.055f, 0.08f, 0.22f, -5.15f), new Vector4(0.29f, 0.27f, 0.12f, -3.35f),
                new Vector4(0.61f, 0.48f, 0.03f, -1.38f), new Vector4(0.80f, 0.54f, 0.025f, 0.30f),
                new Vector4(0.70f, 0.43f, 0.07f, 1.62f), new Vector4(0.42f, 0.26f, 0.04f, 2.48f),
                new Vector4(0.10f, 0.09f, 0.03f, 3.00f)
            };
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
