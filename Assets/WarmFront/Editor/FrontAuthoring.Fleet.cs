using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WarmFront.Domain.Endless;
using WarmFront.Endless.Unity;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private const int StockRevision = 3;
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

        [MenuItem("Warm Front/Refresh hangar previews")]
        public static void RefreshHangarPreviews()
        {
            FleetCatalogAsset catalog = AssetDatabase.LoadAssetAtPath<FleetCatalogAsset>(CatalogPath);
            if (catalog == null)
            {
                throw new System.InvalidOperationException("Missing fleet catalog at " + CatalogPath);
            }

            FleetThumbnailBaker.Bake(catalog);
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

        private static void AuthorBodies(List<FleetPartAsset> parts)
        {
            parts.Add(CreatePart("airframe-kestrel", PartSlot.Airframe, "tourer", "Кестрел К-07",
                "Туристический", "Плавно держит курс", "Средняя скорость", "6cc2d7", 0,
                new FlightModifiers(), BuildKestrel()));
            parts.Add(CreatePart("airframe-swift", PartSlot.Airframe, "racer", "Стриж С-12",
                "Скоростной", "Быстрее в пикировании и крене", "Слабее в восходящем потоке", "f2805d", 600,
                new FlightModifiers(mass: 0.86f, lift: 0.84f, drag: 0.85f, roll: 1.28f, pitch: 1.12f,
                    inertia: 0.81f, foldedDrag: 0.91f),
                BuildSwift()));
            parts.Add(CreatePart("airframe-albatross", PartSlot.Airframe, "soarer", "Альбатрос А-5",
                "Парящий", "Держит высоту в слабом потоке", "Тяжелее перекладывается", "e7b763", 1350,
                new FlightModifiers(mass: 1.17f, lift: 1.32f, drag: 1.13f, roll: 0.76f, pitch: 0.88f,
                    lateral: 1.18f, inertia: 1.26f),
                BuildAlbatross()));
            parts.Add(CreatePart("airframe-orca", PartSlot.Airframe, "twin", "Касатка О-2",
                "Двухбалочный", "Уверенный набор высоты", "Медленнее разгоняется", "4bcaca", 2400,
                new FlightModifiers(mass: 1.23f, lift: 1.40f, roll: 0.92f, pitch: 1.23f, lateral: 1.13f),
                BuildOrca()));
            parts.Add(CreatePart("airframe-kite", PartSlot.Airframe, "canard", "Коршун Р-9",
                "Переднее оперение", "Быстрее уходит вбок", "Сильнее проседает", "ff873e", 4000,
                new FlightModifiers(mass: 0.95f, lift: 0.76f, drag: 0.97f, lateral: 1.31f,
                    roll: 1.19f, fold: 1.15f, pitch: 1.21f),
                BuildKite()));
            parts.Add(CreatePart("airframe-puffin", PartSlot.Airframe, "coastal", "Тупик М-6",
                "Поплавковый", "Плавный крен и набор", "Ниже скорость", "ea9c2c", 6400,
                new FlightModifiers(mass: 1.14f, lift: 1.28f, drag: 1.17f, inertia: 1.15f, fold: 1.13f),
                BuildPuffin()));
        }

        private static void AuthorCoatings(List<FleetPartAsset> parts)
        {
            parts.Add(CreateCoating("coat-azure", "Лазурь", "Глянец", "Дольше держит скорость",
                "Чуть тяжелее плёнки", "22bbdd", "136492", 0, new FlightModifiers()));
            parts.Add(CreateCoating("coat-coral", "Коралл", "Мат", "Устойчивее по тангажу",
                "Чуть выше сопротивление", "fa5d4d", "881c39", 110,
                new FlightModifiers(drag: 1.055f, pitch: 0.95f)));
            parts.Add(CreateCoating("coat-mint", "Мята", "Лёгкая плёнка", "Живее откликается",
                "Быстрее реагирует на порыв", "34d39a", "006459", 160,
                new FlightModifiers(mass: 0.97f, pitch: 1.05f)));
            parts.Add(CreateCoating("coat-citrus", "Цитрус", "Сатин", "Чище идёт в разгоне",
                "Чуть больше инерция", "ffc83c", "a45d14", 220,
                new FlightModifiers(mass: 1.028f, drag: 0.95f)));
            parts.Add(CreateCoating("coat-iris", "Ирис", "Ламинированное", "Дольше держит скорость",
                "Чуть медленнее меняет крен", "9d68f6", "452486", 290,
                new FlightModifiers(mass: 1.04f, drag: 0.94f, roll: 0.96f)));
            parts.Add(CreateCoating("coat-flame", "Факел", "Эмаль", "Быстрее со сложенным крылом",
                "Чуть тяжелее плёнки", "ff832e", "b02136", 370,
                new FlightModifiers(mass: 1.06f, foldedDrag: 0.85f)));
            parts.Add(CreateCoating("coat-polar", "Полюс", "Металлик", "Крен плавнее",
                "Медленнее разгоняется", "97aafa", "233585", 460,
                new FlightModifiers(mass: 1.09f, roll: 0.93f)));
            parts.Add(CreateCoating("coat-plum", "Слива", "Перламутр", "Шире боковой манёвр",
                "Медленнее в пикировании", "ef4580", "6d124c", 570,
                new FlightModifiers(lateral: 1.13f, drag: 1.06f)));
            parts.Add(CreateCoating("coat-night", "Графит", "Карбон", "Быстрее перекладка",
                "Резче реагирует на стик", "405475", "10162c", 700,
                new FlightModifiers(mass: 0.92f, roll: 1.07f)));
            parts.Add(CreateCoating("coat-check", "Финиш", "Гоночный лак", "Резвее на разгоне",
                "Шире дуга крена", "ffc533", "462638", 850,
                new FlightModifiers(drag: 0.91f, roll: 0.91f)));
            parts.Add(CreateCoating("coat-koi", "Карп кои", "Шёлк", "Точнее держит высоту",
                "Сложнее уйти вбок", "ef4228", "193552", 1020,
                new FlightModifiers(lift: 1.11f, lateral: 0.94f)));
            parts.Add(CreateCoating("coat-aurora", "Сияние", "Перелив", "Быстрее в пикировании",
                "Медленнее складывается", "33e4ba", "252058", 1210,
                new FlightModifiers(drag: 0.96f, foldedDrag: 0.86f, fold: 0.89f)));
            parts.Add(CreateCoating("coat-hornet", "Шершень", "Полосатая эмаль", "Резче входит в крен",
                "Слабее подъём", "ffbc19", "242034", 1430,
                new FlightModifiers(roll: 1.16f, lift: 0.94f)));
            parts.Add(CreateCoating("coat-reef", "Риф", "Морской лак", "Мягче меняет высоту",
                "Тяжелее в разгоне", "0bbfae", "003653", 1680,
                new FlightModifiers(pitch: 0.93f, mass: 1.08f, lateral: 1.09f)));
            parts.Add(CreateCoating("coat-sunburst", "Рассвет", "Лучевая эмаль", "Быстрее раскрывает крылья",
                "Выше сопротивление", "ef5536", "8f182a", 1960,
                new FlightModifiers(fold: 1.22f, drag: 1.05f)));
            parts.Add(CreateCoating("coat-orbit", "Орбита", "Звёздное небо", "Дольше держит разгон",
                "Медленнее отклик", "6863fa", "181448", 2280,
                new FlightModifiers(drag: 0.93f, pitch: 0.94f, inertia: 1.08f)));
            parts.Add(CreateCoating("coat-horizon", "Горизонт", "Горный пейзаж", "Выше набор в потоке",
                "Менее резкий крен", "ef8442", "263f6f", 2650,
                new FlightModifiers(lift: 1.14f, roll: 0.88f)));
            parts.Add(CreateCoating("coat-bloom", "Сакура", "Цветение", "Быстрее уходит вбок",
                "Пологий набор", "f98b9a", "59224e", 3100,
                new FlightModifiers(mass: 0.94f, lateral: 1.14f, pitch: 0.88f)));
            parts.Add(CreateCoating("coat-airmail", "Авиапочта", "За все марки", "Легче набирает высоту",
                "Чуть медленнее в крене", "ff5037", "153754", 0,
                new FlightModifiers(lift: 1.08f, roll: 0.96f), FleetAward.DistrictStamps));
            parts.Add(CreateCoating("coat-comet", "Комета", "За все печати", "Дольше держит разгон",
                "Тяжелее на поворотах", "ffc533", "20224d", 0,
                new FlightModifiers(drag: 0.95f, inertia: 1.06f, foldedDrag: 0.89f), FleetAward.ExpressSeals));
        }

        private static void AuthorWings(List<FleetPartAsset> parts)
        {
            parts.Add(CreatePart("wing-standard", PartSlot.Wing, "", "Штатные",
                "Универсальные", "Ровный крен и набор", "Средний размах", "69bdd0", 0,
                new FlightModifiers(), BuildWingModule("Standard", WingProfiles.CreateStandard(), 1f, 1f, 0f)));
            parts.Add(CreatePart("wing-thermal", PartSlot.Wing, "", "Термик",
                "Удлинённые", "Дольше держат высоту", "Медленнее перекладываются", "7ec5ab", 310,
                new FlightModifiers(mass: 1.06f, lift: 1.24f, drag: 1.06f, roll: 0.82f, fold: 0.87f,
                    inertia: 1.17f, foldedDrag: 1.13f),
                BuildWingModule("Thermal", WingProfiles.CreateThermal(), 1.16f, 1.04f, -3f)));
            parts.Add(CreatePart("wing-sprint", PartSlot.Wing, "", "Спринт",
                "Стреловидные", "Крен и складывание быстрее", "Быстрее теряют высоту", "e0b46a", 445,
                new FlightModifiers(mass: 0.94f, lift: 0.83f, drag: 0.91f, roll: 1.29f, fold: 1.19f,
                    inertia: 0.84f, foldedDrag: 0.86f),
                BuildWingModule("Sprint", WingProfiles.CreateSprint(), 0.86f, 0.91f, 8f)));
            parts.Add(CreatePart("wing-ray", PartSlot.Wing, "", "Скат",
                "Дельтовидные", "Разгон в пикировании", "Сложнее набирать высоту", "dd646e", 610,
                new FlightModifiers(lift: 0.8f, mass: 1.1f, drag: 0.79f, foldedDrag: 0.77f),
                BuildWingModule("Ray", WingProfiles.CreateRay(), 0.94f, 1f, 2f)));
            parts.Add(CreatePart("wing-gull", PartSlot.Wing, "", "Чайка",
                "Изогнутые", "Легче заходить в поток", "Теряют скорость", "539dd9", 820,
                new FlightModifiers(lift: 1.28f, mass: 0.88f, drag: 1.19f, lateral: 1.16f, fold: 0.78f),
                BuildWingModule("Gull", WingProfiles.CreateGull(), 1.05f, 1.04f, -4f)));
            parts.Add(CreatePart("wing-sickle", PartSlot.Wing, "", "Серп",
                "Обратная стреловидность", "Точнее держат высоту", "Уже боковой манёвр", "a969de", 1080,
                new FlightModifiers(lift: 1.19f, pitch: 1.16f, lateral: 0.79f, fold: 1.16f),
                BuildWingModule("Sickle", WingProfiles.CreateSickle(), 0.97f, 1f, 1f)));
            parts.Add(CreatePart("wing-petrel", PartSlot.Wing, "", "Буревестник",
                "Обратная чайка", "Уверенный крен на скорости", "Медленнее складываются", "3da698", 1390,
                new FlightModifiers(roll: 1.17f, drag: 0.95f, fold: 0.77f, lateral: 1.06f),
                BuildWingModule("Petrel", WingProfiles.CreatePetrel(), 1.05f, 1.03f, 0f)));
            parts.Add(CreatePart("wing-comet", PartSlot.Wing, "", "Комета",
                "Оживальные", "Малое сопротивление", "Слабее в потоке", "f06841", 1760,
                new FlightModifiers(mass: 1.13f, drag: 0.83f, foldedDrag: 0.75f, lift: 0.75f, pitch: 1.12f),
                BuildWingModule("Comet", WingProfiles.CreateComet(), 0.93f, 1f, 4f)));
            parts.Add(CreatePart("wing-heron", PartSlot.Wing, "", "Цапля",
                "С высокими законцовками", "Мощный подъём в потоке", "Инертны при манёвре", "74c0ce", 2200,
                new FlightModifiers(mass: 1.08f, lift: 1.37f, roll: 0.71f, fold: 0.86f, inertia: 1.28f),
                BuildWingModule("Heron", WingProfiles.CreateHeron(), 1.09f, 1.02f, 0f)));
            parts.Add(CreatePart("wing-ellipse", PartSlot.Wing, "", "Эллипс",
                "Скруглённые", "Быстрый боковой манёвр", "Сильнее тормозят", "f4b638", 2710,
                new FlightModifiers(lateral: 1.35f, roll: 1.14f, drag: 1.18f, foldedDrag: 1.12f),
                BuildWingModule("Ellipse", WingProfiles.CreateEllipse(), 0.96f, 0.96f, -2f)));
            parts.Add(CreatePart("wing-mantis", PartSlot.Wing, "", "Богомол",
                "С двойным изгибом", "Быстро меняют высоту", "Тяжелее войти в крен", "82ba55", 3310,
                new FlightModifiers(pitch: 1.39f, lift: 1.05f, roll: 0.8f, mass: 1.06f),
                BuildWingModule("Mantis", WingProfiles.CreateMantis(), 1.03f, 1f, 2f)));
            parts.Add(CreatePart("wing-merlin", PartSlot.Wing, "", "Кречет",
                "С опущенными законцовками", "Скоростное складывание", "Чуть уже боковой ход", "8394f0", 4050,
                new FlightModifiers(fold: 1.38f, lift: 0.96f, lateral: 0.87f, inertia: 0.90f),
                BuildWingModule("Merlin", WingProfiles.CreateMerlin(), 0.98f, 0.94f, 5f)));
        }

        private static void AuthorCanopies(List<FleetPartAsset> parts)
        {
            parts.Add(CreatePart("canopy-standard", PartSlot.Canopy, "", "Серийный", "Стандартный фонарь",
                "Привычный отклик", "Среднее сопротивление", "68c1d5", 0, new FlightModifiers(),
                BuildCanopy("Standard", CanopyProfiles.CreateBubble(1f, 1f), "52d2e0", "121e36", 24, 1)));
            parts.Add(CreatePart("canopy-drop", PartSlot.Canopy, "", "Капля", "Низкий остеклённый фонарь",
                "Меньше сопротивление", "Чувствительнее по тангажу", "89d6d3", 220,
                new FlightModifiers(mass: 0.96f, drag: 0.88f, pitch: 1.10f, lateral: 0.91f, inertia: 0.93f),
                BuildCanopy("Drop", CanopyProfiles.CreateBubble(0.70f, 1.02f), "87d6dd", "28506e", 24, 1)));
            parts.Add(CreatePart("canopy-panorama", PartSlot.Canopy, "", "Панорама", "Высокий фонарь",
                "Плавнее выдерживает наклон", "Тяжелее и выше сопротивление", "a2a3e6", 320,
                new FlightModifiers(mass: 1.10f, drag: 1.13f, pitch: 0.83f, lateral: 1.16f, inertia: 1.13f),
                BuildCanopy("Panorama", CanopyProfiles.CreateBubble(1.38f, 1.12f), "a5c3eb", "3e427d", 24, 1, 3)));
            parts.Add(CreatePart("canopy-tandem", PartSlot.Canopy, "", "Тандем", "Двухместный",
                "Стабильный крен", "Тяжелее в наборе", "ce9b52", 450,
                new FlightModifiers(mass: 1.22f, roll: 0.91f, inertia: 1.1f),
                BuildCanopy("Tandem", CanopyProfiles.CreateTandem(), "ffbb50", "bc4326", 20, 1, 3, 5)));
            parts.Add(CreatePart("canopy-prism", PartSlot.Canopy, "", "Призма", "Спортивный",
                "Выше темп перекладки", "Меньше боковой ход", "9062b3", 610,
                new FlightModifiers(roll: 1.18f, pitch: 1.14f, lateral: 0.85f, drag: 0.94f),
                BuildCanopy("Prism", CanopyProfiles.CreateWedge(), "fa74ab", "661d73", 8, 1, 3)));
            parts.Add(CreatePart("canopy-visor", PartSlot.Canopy, "", "Визор", "Короткий",
                "Живее реагирует на стик", "Резче меняет крен", "4ac39c", 805,
                new FlightModifiers(mass: 0.94f, inertia: 0.93f, roll: 1.05f),
                BuildCanopy("Visor", CanopyProfiles.CreateBubble(1.5f, 0.64f), "38edc6", "0e4661", 18, 1)));
            parts.Add(CreatePart("canopy-skylight", PartSlot.Canopy, "", "Купол", "Обзорный",
                "Плавный боковой манёвр", "Больше инерция", "3babff", 1040,
                new FlightModifiers(lateral: 1.2f, inertia: 1.17f, pitch: 0.93f),
                BuildCanopy("Skylight", CanopyProfiles.CreateSkylight(), "48beff", "163772", 8, 1, 2, 4)));
            parts.Add(CreatePart("canopy-stream", PartSlot.Canopy, "", "Струя", "Обтекаемый",
                "Быстрее идёт на спуске", "Слабее в потоке", "ff7841", 1320,
                new FlightModifiers(drag: 0.82f, lift: 0.9f, mass: 1.02f, foldedDrag: 0.94f),
                BuildCanopy("Stream", CanopyProfiles.CreateStreamliner(), "ff9048", "821d2d", 24, 2)));
            parts.Add(CreatePart("canopy-observer", PartSlot.Canopy, "", "Дозор", "Сферический",
                "Выше нос в наборе", "Тормозит при манёвре", "b6db63", 1650,
                new FlightModifiers(pitch: 1.19f, lift: 1.06f, drag: 1.15f, mass: 1.03f),
                BuildCanopy("Observer", CanopyProfiles.CreateObserver(), "c1ff7c", "176061", 24, 1, 4)));
            parts.Add(CreatePart("canopy-lantern", PartSlot.Canopy, "", "Фонарь", "Ретро",
                "Легче держать курс", "Медленнее перекладка", "ffca4e", 2050,
                new FlightModifiers(inertia: 1.18f, roll: 0.87f, lateral: 1.09f, lift: 1.11f),
                BuildCanopy("Lantern", CanopyProfiles.CreateLantern(), "f7d167", "6e3224", 12, 1, 2, 3, 4, 5)));
            parts.Add(CreatePart("canopy-eclipse", PartSlot.Canopy, "", "Затмение", "Бесшовный",
                "Быстрый отклик на крен", "Сильнее проседает", "604bc3", 2520,
                new FlightModifiers(roll: 1.21f, mass: 0.91f, lift: 0.81f, inertia: 0.94f),
                BuildCanopy("Eclipse", CanopyProfiles.CreateEclipse(), "9678ff", "1f134e", 24)));
            parts.Add(CreatePart("canopy-ice", PartSlot.Canopy, "", "Кристалл", "Гранёный",
                "Меньше инерция", "Чуть уже манёвр", "44eee1", 3080,
                new FlightModifiers(inertia: 0.80f, mass: 0.9f, pitch: 1.09f, lateral: 0.91f),
                BuildCanopy("Ice", CanopyProfiles.CreateIce(), "65fff2", "084475", 6, 1, 3, 4)));
        }

        private static FleetPartAsset CreateCoating(string id, string label, string detail, string advantage,
            string tradeoff, string light, string shade, int cost, FlightModifiers modifiers,
            FleetAward award = FleetAward.None)
        {
            Material paint = CreatePaint("Finish " + id, light, shade, 0.58f);
            paint.SetTexture("_Livery", LoadArtwork(id));
            paint.SetFloat("_Printed", 1f);
            return CreatePart(id, PartSlot.Coating, "", label, detail, advantage, tradeoff, light, cost,
                modifiers, null, paint, award);
        }

        private static Texture2D LoadArtwork(string name)
        {
            string path = FleetPath + "Finishes/" + name + ".png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new System.InvalidOperationException("Missing fleet artwork at " + path);
            }

            if (importer.wrapMode != TextureWrapMode.Clamp || importer.alphaIsTransparency == false ||
                importer.anisoLevel != 4 || importer.mipmapEnabled == false)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.anisoLevel = 4;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static FleetPartAsset CreatePart(string id, PartSlot slot, string family, string label, string detail,
            string advantage, string tradeoff, string swatch, int price, FlightModifiers modifiers,
            GameObject model, Material paint = null, FleetAward award = FleetAward.None)
        {
            string path = Definitions + id + ".asset";
            FleetPartAsset part = AssetDatabase.LoadAssetAtPath<FleetPartAsset>(path);
            if (part == null)
            {
                part = ScriptableObject.CreateInstance<FleetPartAsset>();
                AssetDatabase.CreateAsset(part, path);
            }

            part.SetUp(id, slot, family, label, detail, advantage, tradeoff, Swatch(swatch), price,
                modifiers, model, paint, award);
            EditorUtility.SetDirty(part);
            return part;
        }

        private static GameObject SaveFleetPrefab(Transform root, string name)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, Prefabs + name + ".prefab");
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }
    }
}
