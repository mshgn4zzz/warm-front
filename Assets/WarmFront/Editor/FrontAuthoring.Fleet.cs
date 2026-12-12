using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WarmFront.Domain.Endless;
using WarmFront.Endless.Unity;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private const int StockRevision = 2;
        private const string FleetPath = Root + "/Art/Fleet/";
        private const string CatalogPath = FleetPath + "Glider Catalog.asset";
        private const string Definitions = FleetPath + "Catalog/";
        private const string Prefabs = FleetPath + "Prefabs/";

        [MenuItem("Warm Front/Rebuild aircraft models")]
        public static void RegenerateFleet()
        {
            FleetCatalogAsset catalog = new FrontAuthoring().AuthorFleet(true);
            FleetThumbnailBaker.Bake(catalog);
            AssetDatabase.SaveAssets();
        }

        private FleetCatalogAsset AuthorFleet(bool isForced = false)
        {
            FleetCatalogAsset catalog = AssetDatabase.LoadAssetAtPath<FleetCatalogAsset>(CatalogPath);
            if (isForced == false && catalog != null && catalog.StockRevision == StockRevision)
            {
                return catalog;
            }

            List<FleetPartAsset> parts = new();
            AuthorBodies(parts);
            AuthorCoatings(parts);
            AuthorWings(parts);
            AuthorCanopies(parts);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<FleetCatalogAsset>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            else
            {
                foreach (FleetPartAsset customPart in catalog.Parts)
                {
                    if (customPart != null && parts.Contains(customPart) == false)
                    {
                        parts.Add(customPart);
                    }
                }
            }

            catalog.SetUp(parts.ToArray(), StockRevision);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private void AuthorBodies(List<FleetPartAsset> parts)
        {
            parts.Add(CreatePart("airframe-kestrel", PartSlot.Airframe, "tourer", "Кестрел К-07",
                "Туристический", "Плавно держит курс", "Средняя скорость", "6cc2d7", 0,
                new FlightModifiers(), BuildAirframe("Kestrel", ReadKestrelProfile(), 1f, 0f, -0.02f)));
            parts.Add(CreatePart("airframe-swift", PartSlot.Airframe, "racer", "Стриж С-12",
                "Скоростной", "Быстрее в пикировании и крене", "Слабее в восходящем потоке", "f2805d", 80,
                new FlightModifiers(mass: 0.86f, lift: 0.84f, drag: 0.85f, roll: 1.28f, pitch: 1.12f,
                    inertia: 0.81f, foldedDrag: 0.91f),
                BuildAirframe("Swift", ReadSwiftProfile(), 0.71f, 0.20f, 0.15f)));
            parts.Add(CreatePart("airframe-albatross", PartSlot.Airframe, "soarer", "Альбатрос А-5",
                "Парящий", "Держит высоту в слабом потоке", "Тяжелее перекладывается", "e7b763", 110,
                new FlightModifiers(mass: 1.17f, lift: 1.32f, drag: 1.13f, roll: 0.76f, pitch: 0.88f,
                    lateral: 1.18f, inertia: 1.26f),
                BuildAirframe("Albatross", ReadAlbatrossProfile(), 1.30f, -0.16f, -0.22f)));
            parts.Add(CreatePart("airframe-orca", PartSlot.Airframe, "twin", "Касатка О-2",
                "Двухбалочный", "Уверенный набор высоты", "Медленнее разгоняется", "4bcaca", 125,
                new FlightModifiers(mass: 1.23f, lift: 1.40f, roll: 0.92f, pitch: 1.23f, lateral: 1.13f),
                BuildAirframe("Orca", ReadOrcaProfile(), 1f, 0f, 0.19f)));
            parts.Add(CreatePart("airframe-kite", PartSlot.Airframe, "canard", "Коршун Р-9",
                "Переднее оперение", "Быстрее уходит вбок", "Сильнее проседает", "ff873e", 135,
                new FlightModifiers(mass: 0.95f, lift: 0.76f, drag: 0.97f, lateral: 1.31f,
                    roll: 1.19f, fold: 1.15f, pitch: 1.21f),
                BuildAirframe("Kite", ReadKiteProfile(), 1.2f, -0.55f, -0.17f)));
            parts.Add(CreatePart("airframe-puffin", PartSlot.Airframe, "coastal", "Тупик М-6",
                "Поплавковый", "Плавный крен и набор", "Ниже скорость", "ea9c2c", 105,
                new FlightModifiers(mass: 1.14f, lift: 1.28f, drag: 1.17f, inertia: 1.15f, fold: 1.13f),
                BuildAirframe("Puffin", ReadOrcaProfile(), 1.18f, 0.13f, -0.02f)));
        }

        private static void AuthorCoatings(List<FleetPartAsset> parts)
        {
            parts.Add(CreateCoating("coat-azure", "Лазурь", "Глянец", "Дольше держит скорость",
                "Чуть тяжелее плёнки", "22bbdd", "136492", 0, new FlightModifiers()));
            parts.Add(CreateCoating("coat-coral", "Коралл", "Мат", "Устойчивее по тангажу",
                "Чуть выше сопротивление", "fa5d4d", "881c39", 35,
                new FlightModifiers(drag: 1.055f, pitch: 0.95f)));
            parts.Add(CreateCoating("coat-mint", "Мята", "Лёгкая плёнка", "Живее откликается",
                "Быстрее реагирует на порыв", "34d39a", "006459", 47,
                new FlightModifiers(mass: 0.97f, pitch: 1.05f)));
            parts.Add(CreateCoating("coat-citrus", "Цитрус", "Сатин", "Чище идёт в разгоне",
                "Чуть больше инерция", "ffc83c", "a45d14", 59,
                new FlightModifiers(mass: 1.028f, drag: 0.95f)));
            parts.Add(CreateCoating("coat-iris", "Ирис", "Ламинированное", "Дольше держит скорость",
                "Чуть медленнее меняет крен", "9d68f6", "452486", 71,
                new FlightModifiers(mass: 1.04f, drag: 0.94f, roll: 0.96f)));
            parts.Add(CreateCoating("coat-flame", "Факел", "Эмаль", "Быстрее со сложенным крылом",
                "Чуть тяжелее плёнки", "ff832e", "b02136", 75,
                new FlightModifiers(mass: 1.06f, foldedDrag: 0.85f)));
            parts.Add(CreateCoating("coat-polar", "Полюс", "Металлик", "Крен плавнее",
                "Медленнее разгоняется", "97aafa", "233585", 80,
                new FlightModifiers(mass: 1.09f, roll: 0.93f)));
            parts.Add(CreateCoating("coat-plum", "Слива", "Перламутр", "Шире боковой манёвр",
                "Медленнее в пикировании", "ef4580", "6d124c", 85,
                new FlightModifiers(lateral: 1.13f, drag: 1.06f)));
            parts.Add(CreateCoating("coat-night", "Графит", "Карбон", "Быстрее перекладка",
                "Резче реагирует на стик", "405475", "10162c", 90,
                new FlightModifiers(mass: 0.92f, roll: 1.07f)));
        }

        private void AuthorWings(List<FleetPartAsset> parts)
        {
            parts.Add(CreatePart("wing-standard", PartSlot.Wing, "", "Штатные",
                "Универсальные", "Ровный крен и набор", "Средний размах", "69bdd0", 0,
                new FlightModifiers(), BuildWingModule("Standard", 1f, 1f, 0f)));
            parts.Add(CreatePart("wing-thermal", PartSlot.Wing, "", "Термик",
                "Удлинённые", "Дольше держат высоту", "Медленнее перекладываются", "7ec5ab", 65,
                new FlightModifiers(mass: 1.06f, lift: 1.24f, drag: 1.06f, roll: 0.82f, fold: 0.87f,
                    inertia: 1.17f, foldedDrag: 1.13f),
                BuildWingModule("Thermal", 1.16f, 1.04f, -3f)));
            parts.Add(CreatePart("wing-sprint", PartSlot.Wing, "", "Спринт",
                "Стреловидные", "Крен и складывание быстрее", "Быстрее теряют высоту", "e0b46a", 65,
                new FlightModifiers(mass: 0.94f, lift: 0.83f, drag: 0.91f, roll: 1.29f, fold: 1.19f,
                    inertia: 0.84f, foldedDrag: 0.86f),
                BuildWingModule("Sprint", 0.86f, 0.91f, 8f)));
            parts.Add(CreatePart("wing-ray", PartSlot.Wing, "", "Скат",
                "Дельтовидные", "Разгон в пикировании", "Сложнее набирать высоту", "dd646e", 95,
                new FlightModifiers(lift: 0.8f, mass: 1.1f, drag: 0.79f, foldedDrag: 0.77f),
                BuildWingModule("Ray", 0.94f, 1f, 2f)));
            parts.Add(CreatePart("wing-gull", PartSlot.Wing, "", "Чайка",
                "Изогнутые", "Легче заходить в поток", "Теряют скорость", "539dd9", 105,
                new FlightModifiers(lift: 1.28f, mass: 0.88f, drag: 1.19f, lateral: 1.16f, fold: 0.78f),
                BuildWingModule("Gull", 1.05f, 1.04f, -4f)));
            parts.Add(CreatePart("wing-sickle", PartSlot.Wing, "", "Серп",
                "Обратная стреловидность", "Точнее держат высоту", "Уже боковой манёвр", "a969de", 105,
                new FlightModifiers(lift: 1.19f, pitch: 1.16f, lateral: 0.79f, fold: 1.16f),
                BuildWingModule("Sickle", 0.97f, 1f, 1f)));
        }

        private static void AuthorCanopies(List<FleetPartAsset> parts)
        {
            parts.Add(CreatePart("canopy-standard", PartSlot.Canopy, "", "Серийный", "Стандартный фонарь",
                "Привычный отклик", "Среднее сопротивление", "68c1d5", 0, new FlightModifiers(),
                BuildCanopy("Standard", 1f, 1f, "52d2e0", "121e36")));
            parts.Add(CreatePart("canopy-drop", PartSlot.Canopy, "", "Капля", "Низкий остеклённый фонарь",
                "Меньше сопротивление", "Чувствительнее по тангажу", "89d6d3", 55,
                new FlightModifiers(mass: 0.96f, drag: 0.88f, pitch: 1.10f, lateral: 0.91f, inertia: 0.93f),
                BuildCanopy("Drop", 0.66f, 0.96f, "87d6dd", "28506e")));
            parts.Add(CreatePart("canopy-panorama", PartSlot.Canopy, "", "Панорама", "Высокий фонарь",
                "Плавнее выдерживает наклон", "Тяжелее и выше сопротивление", "a2a3e6", 55,
                new FlightModifiers(mass: 1.10f, drag: 1.13f, pitch: 0.83f, lateral: 1.16f, inertia: 1.13f),
                BuildCanopy("Panorama", 1.42f, 1.18f, "a5c3eb", "3e427d")));
            parts.Add(CreatePart("canopy-tandem", PartSlot.Canopy, "", "Тандем", "Двухместный",
                "Стабильный крен", "Тяжелее в наборе", "ce9b52", 80,
                new FlightModifiers(mass: 1.22f, roll: 0.91f, inertia: 1.1f),
                BuildCanopy("Tandem", 1.08f, 1.30f, "ffbb50", "bc4326")));
            parts.Add(CreatePart("canopy-prism", PartSlot.Canopy, "", "Призма", "Спортивный",
                "Выше темп перекладки", "Меньше боковой ход", "9062b3", 95,
                new FlightModifiers(roll: 1.18f, pitch: 1.14f, lateral: 0.85f, drag: 0.94f),
                BuildCanopy("Prism", 0.94f, 0.92f, "fa74ab", "661d73")));
            parts.Add(CreatePart("canopy-visor", PartSlot.Canopy, "", "Визор", "Короткий",
                "Живее реагирует на стик", "Резче меняет крен", "4ac39c", 75,
                new FlightModifiers(mass: 0.94f, inertia: 0.93f, roll: 1.05f),
                BuildCanopy("Visor", 1.6f, 0.67f, "38edc6", "0e4661")));
        }

        private static FleetPartAsset CreateCoating(string id, string label, string detail, string advantage,
            string tradeoff, string light, string shade, int cost, FlightModifiers modifiers)
        {
            Material paint = CreatePaint("Finish " + id, light, shade, 0.58f);
            return CreatePart(id, PartSlot.Coating, "", label, detail, advantage, tradeoff, light, cost,
                modifiers, null, paint);
        }

        private static FleetPartAsset CreatePart(string id, PartSlot slot, string family, string label, string detail,
            string advantage, string tradeoff, string swatch, int price, FlightModifiers modifiers,
            GameObject model, Material paint = null)
        {
            string path = Definitions + id + ".asset";
            FleetPartAsset part = AssetDatabase.LoadAssetAtPath<FleetPartAsset>(path);
            if (part == null)
            {
                part = ScriptableObject.CreateInstance<FleetPartAsset>();
                AssetDatabase.CreateAsset(part, path);
            }

            part.SetUp(id, slot, family, label, detail, advantage, tradeoff, Swatch(swatch), price,
                modifiers, model, paint);
            EditorUtility.SetDirty(part);
            return part;
        }

        private static GameObject BuildAirframe(string name, Vector4[] profile, float finHeight, float wingOffset,
            float cabinOffset)
        {
            Transform root = new GameObject(name + " airframe").transform;
            Material ivory = CreatePaint("Canvas Ivory", "fffae8", "a0b7bc", 0.30f);
            Material ink = CreatePaint("Fleet underside", "446678", "132d42", 0.34f);
            Material coat = CreatePaint("Fleet primer", "47bdd7", "245a77", 0.51f);
            Mesh shell = Loft(name + " fuselage", profile);
            MeshRenderer body = CreateModel("Fuselage", root, Vector3.zero, shell, ivory);

            float tail = profile[0].w;
            List<MeshRenderer> finish = new();
            if (name == "Puffin")
            {
                AddFloats(root, ink, coat, finish);
                AddUprightTail(root, name, tail - 0.28f, finHeight, ink, coat, finish);
            }
            else if (name == "Orca")
            {
                AddTwinBooms(root, ink, coat, finish);
                finish.Add(body);
            }
            else if (name == "Kite")
            {
                AddForeplanes(root, coat, finish);
                AddSweptTail(root, name, tail, ink, null);
                finish.Add(body);
            }
            else if (name == "Swift")
            {
                AddSweptTail(root, name, tail, coat, finish);
                finish.Add(body);
            }
            else
            {
                AddUprightTail(root, name, tail, finHeight, ink, coat, finish);
            }

            Transform wing = CreateGroup("Wing socket", root, new Vector3(0f, 0f, wingOffset));
            Transform canopy = CreateGroup("Cockpit socket", root, new Vector3(0f, 0f, cabinOffset));
            root.gameObject.AddComponent<AirframeMounts>().SetUp(wing, canopy, finish.ToArray());
            return SaveFleetPrefab(root, "Airframe " + name);
        }

        private static void AddUprightTail(Transform root, string name, float tail, float height, Material ink,
            Material coat, List<MeshRenderer> finish)
        {
            Vector3[] fin =
            {
                new Vector3(0f, 0.19f, tail + 1.9f), new Vector3(0.02f, height * 1.4f, tail + 0.74f),
                new Vector3(0.025f, height * 1.55f, tail + 0.10f), new Vector3(0f, 0.18f, tail)
            };
            finish.Add(CreateModel("Port tail fin", root, Vector3.zero,
                MakeSurface(name + " port tail crest", fin, Vector3.left), coat));
            finish.Add(CreateModel("Starboard tail fin", root, Vector3.zero,
                MakeSurface(name + " starboard tail crest", fin, Vector3.right), coat));

            float shelf = 0.28f;
            float span = 1.7f;
            if (name == "Albatross")
            {
                shelf = height * 1.43f;
                span = 2.15f;
            }

            Vector3[] stabilizer =
            {
                new Vector3(0f, shelf, tail + 1.03f), new Vector3(span, shelf, tail + 0.47f),
                new Vector3(span + 0.19f, shelf, tail + 0.13f), new Vector3(0f, shelf, tail)
            };
            AddStabilizer(root, name, -1f, stabilizer, ink);
            AddStabilizer(root, name, 1f, stabilizer, ink);
        }

        private static void AddSweptTail(Transform root, string name, float tail, Material coat,
            List<MeshRenderer> finish)
        {
            Vector3[] rudder =
            {
                new Vector3(0.16f, 0.23f, tail + 1.09f), new Vector3(1.11f, 1.09f, tail + 0.21f),
                new Vector3(1.40f, 1.26f, tail - 0.39f), new Vector3(0.19f, 0.24f, tail - 0.27f)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3[] profile = ReflectAcrossSpine(rudder, side);
                string part = name + " swept rudder " + side;
                MeshRenderer upper = CreateModel(part, root, Vector3.zero,
                    MakeSurface(part + " top", profile, Vector3.up), coat);
                MeshRenderer lower = CreateModel(part + " back", root, Vector3.down * 0.025f,
                    MakeSurface(part + " bottom", profile, Vector3.down), coat);
                if (finish != null)
                {
                    finish.Add(upper);
                    finish.Add(lower);
                }
            }
        }

        private static void AddStabilizer(Transform parent, string name, float side, Vector3[] panel, Material trim)
        {
            string suffix = " port";
            if (side > 0f)
            {
                suffix = " starboard";
            }

            Vector3[] reflected = ReflectAcrossSpine(panel, side);
            Mesh top = MakeSurface(name + suffix + " stabilizer", reflected, Vector3.up);
            Mesh bottom = MakeSurface(name + suffix + " stabilizer under", reflected, Vector3.down);
            CreateModel("Stabilizer" + suffix, parent, Vector3.zero, top, trim);
            CreateModel("Stabilizer bottom" + suffix, parent, Vector3.down * 0.03f, bottom, trim);
        }

        private GameObject BuildWingModule(string name, float span, float chord, float sweep)
        {
            Transform module = new GameObject(name + " wing").transform;
            module.localScale = new Vector3(span, 1f, chord);
            Material ivory = CreatePaint("Canvas Ivory", "fffae8", "a0b7bc", 0.30f);
            Material ink = CreatePaint("Fleet underside", "446678", "132d42", 0.34f);
            Material coat = CreatePaint("Fleet primer", "47bdd7", "245a77", 0.51f);
            Material trace = CreateMaterial("Vapor Wake", "Warm Front/Wing Trace");
            trace.SetColor("_BaseColor", Swatch("f8f2d6"));

            Transform port = BuildWing(module, name, "Port", -1f, ivory, coat, ink, trace);
            Transform starboard = BuildWing(module, name, "Starboard", 1f, ivory, coat, ink, trace);
            Transform tipPort = port.Find("Condensation filament");
            Transform tipStarboard = starboard.Find("Condensation filament");
            MeshRenderer[] paint =
            {
                port.Find("Painted wingtip").GetComponent<MeshRenderer>(),
                starboard.Find("Painted wingtip").GetComponent<MeshRenderer>()
            };
            WingMounts mounts = module.gameObject.AddComponent<WingMounts>();
            mounts.SetUp(port, starboard, tipPort, tipStarboard, paint, module.GetComponentsInChildren<TrailRenderer>(),
                sweep);
            mounts.Pose(0f, Vector2.zero, false);
            return SaveFleetPrefab(module, "Wing " + name);
        }

        private static GameObject BuildCanopy(string name, float height, float length, string light, string dark)
        {
            Transform module = new GameObject(name + " cockpit").transform;
            Material glaze = CreatePaint("Cockpit " + name, light, dark, 0.87f);
            Vector4[] rings =
            {
                new Vector4(0.05f, 0.03f, 0.39f, -0.74f * length),
                new Vector4(0.4f, 0.22f * height, 0.48f, -0.24f * length),
                new Vector4(0.42f, 0.32f * height, 0.46f, 0.57f * length),
                new Vector4(0.34f, 0.21f * height, 0.42f, 1.29f * length),
                new Vector4(0.04f, 0.02f, 0.37f, 1.94f * length)
            };
            CreateModel("Canopy glass", module, Vector3.zero, Loft(name + " canopy", rings), glaze);
            Material trim = CreatePaint("Canopy frame", "294358", "0e1e33", 0.46f);
            AddCanopyFrame(module, name + " aft", rings[1], trim);
            if (name == "Panorama" || name == "Prism" || name == "Tandem")
            {
                AddCanopyFrame(module, name + " windshield", rings[3], trim);
            }

            if (name == "Tandem")
            {
                AddCanopyFrame(module, name + " divider", rings[2], trim);
            }

            return SaveFleetPrefab(module, "Canopy " + name);
        }

        private static GameObject SaveFleetPrefab(Transform root, string name)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, Prefabs + name + ".prefab");
            Object.DestroyImmediate(root.gameObject);
            return prefab;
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
    }
}
