using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarmFront.Presentation.Hud
{
    public partial class FlightHud
    {
        private static RectTransform CreateRect(string name, RectTransform parent)
        {
            GameObject node = new GameObject(name, typeof(RectTransform));
            RectTransform rect = node.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform Place(
            string name, RectTransform parent, float x, float y, float width, float height)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = Vector2.up;
            rect.anchorMax = Vector2.up;
            rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static RectTransform Cover(string name, RectTransform parent)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static CanvasGroup MakeLayer(string name, RectTransform canvas)
        {
            CanvasGroup group = Cover(name, canvas).gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        private static Image AddPaint(RectTransform rect, Color color)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Image Paint(
            string name, RectTransform parent, float x, float y, float width, float height, Color color)
        {
            return AddPaint(Place(name, parent, x, y, width, height), color);
        }

        private void BuildCanvas()
        {
            GameObject root = new GameObject("Warm Front HUD", typeof(RectTransform), typeof(Canvas));
            root.SetActive(false);
            root.transform.SetParent(transform, false);

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            RectTransform canvasRect = root.GetComponent<RectTransform>();

            _sideShade = AddPaint(Cover("Pause shade", canvasRect), new Color(_ink.r, _ink.g, _ink.b, 0f));
            _menu = MakeLayer("Course selection", canvasRect);
            _flight = MakeLayer("Flight instruments", canvasRect);
            _sheet = MakeLayer("Flight report", canvasRect);

            BuildMenu((RectTransform)_menu.transform);
            BuildInstruments((RectTransform)_flight.transform);
            BuildSheet((RectTransform)_sheet.transform);
            root.SetActive(true);
        }

        private void BuildMenu(RectTransform parent)
        {
            AddPaint(Cover("Cover paper", parent), _paper);
            _coverArt = AddArtwork(Cover("Competition poster", parent), _coverTexture, new Rect(0f, 0f, 1f, 1f));
            RectTransform wash = Cover("Title ink support", parent);
            wash.anchorMax = new Vector2(0f, 1f);
            wash.sizeDelta = new Vector2(1000f, 0f);
            _coverWash = AddArtwork(wash, _paperFade, new Rect(0f, 0f, 1f, 1f));

            _menuCard = CreateRect("Course directory", parent);
            _menuCard.anchorMin = new Vector2(0f, 0.5f);
            _menuCard.anchorMax = _menuCard.anchorMin;
            _menuCard.pivot = new Vector2(0f, 0.5f);
            _menuCard.anchoredPosition = new Vector2(MenuInset, 0f);
            _menuCard.sizeDelta = new Vector2(656f, 724f);

            Paint("Poster header rule", _menuCard, 0f, 5f, 606f, 2f, _ink);
            Paint("Poster header lead", _menuCard, 0f, 5f, 107f, 5f, _coral);
            TMP_Text headline = Label("Title", _menuCard, -3f, 23f, 638f, 88f, "ТЁПЛЫЙ ФРОНТ", 60f, _ink, true);
            headline.enableAutoSizing = true;
            headline.fontSizeMin = 44f;
            headline.fontSizeMax = 60f;
            Label("Race objective", _menuCard, 0f, 115f, 620f, 36f,
                "Пройди ворота и улучши своё время.", 27f, _mutedInk);

            Label("Course selection header", _menuCard, 0f, 194f, 565f, 31f, "МАРШРУТ", 20f, _ink, true);
            Paint("Course header rule", _menuCard, 0f, 238f, 606f, 1f, _rule);
            BuildCourseRows();

            _menuBest = Label("Selected course record", _menuCard, 0f, 489f, 606f, 39f,
                string.Empty, 22f, _mutedInk);
            Paint("Takeoff accent", _menuCard, 0f, 551f, 107f, 47f, _coral);
            TMP_Text takeoffKey = Label("Enter key", _menuCard, 0f, 551f, 107f, 47f,
                "ENTER", 17f, _paper, true);
            takeoffKey.alignment = TextAlignmentOptions.Center;
            Label("Start action", _menuCard, 129f, 551f, 455f, 47f, "Взлёт", 31f, _ink, true);
            Paint("Controls rule", _menuCard, 0f, 635f, 606f, 1f, _rule);
            Label("Steering and pitch", _menuCard, 0f, 647f, 621f, 31f,
                "A / D  Крен      W / S  Пикирование и набор", 21f, _ink);
            Label("Wing control", _menuCard, 0f, 684f, 621f, 30f,
                "SPACE  Удерживать, чтобы сложить крылья", 21f, _ink);
            AssignCourseSelection(0, 0f);
            CropCover();
        }

        private void BuildCourseRows()
        {
            _courses = new RectTransform[CourseCount];
            _courseBacks = new Image[CourseCount];
            _courseMarks = new Image[CourseCount];
            _courseLabels = new TMP_Text[CourseCount];
            _courseKeys = new TMP_Text[CourseCount];

            for (int course = 0; course < CourseCount; course++)
            {
                RectTransform row = Place($"Course {course + 1}", _menuCard, 0f, 239f + course * 77f, 606f, 77f);
                _courses[course] = row;
                _courseBacks[course] = Paint("Course selection tint", row, 0f, 0f, 606f, 76f, _courseIdle);
                _courseMarks[course] = Paint("Course selection edge", row, 0f, 8f, 4f, 60f, _coral);
                Paint("Course baseline", row, 0f, 76f, 606f, 1f, _rule);
                AddArtwork(Place("Course illustration", row, 16f, 4f, 68f, 68f), _routeStamps, ReadStamp(course));
                _courseKeys[course] = Label("Course selection key", row, 108f, 0f, 40f, 76f,
                    (course + 1).ToString(), 22f, _coral, true);
                _courseLabels[course] = Label("Course name", row, 158f, 0f, 430f, 76f, string.Empty, 30f, _ink);
                if (course == 0)
                {
                    TMP_Text training = Label("Tutorial category", row, 437f, 2f, 141f, 76f,
                        "УЧЕБНЫЙ", 17f, _mutedInk);
                    training.alignment = TextAlignmentOptions.MidlineRight;
                }
            }
        }

        private void BuildInstruments(RectTransform parent)
        {
            _flightBar = CreateRect("Competition flight tape", parent);
            _flightBar.anchorMin = new Vector2(0.5f, 0f);
            _flightBar.anchorMax = _flightBar.anchorMin;
            _flightBar.pivot = new Vector2(0.5f, 0f);
            _flightBar.anchoredPosition = new Vector2(0f, 29f);
            _flightBar.sizeDelta = new Vector2(1096f, 100f);
            _landingStrip = _flightBar.gameObject.AddComponent<FlightInstrumentTape>();
            _landingStrip.color = new Color32(246, 232, 199, 248);
            _landingStrip.raycastTarget = false;

            InstrumentName("СКОРОСТЬ", 40f);
            InstrumentName("ВЫСОТА", 256f);
            InstrumentName("ВРЕМЯ", 458f);
            InstrumentName("ВОРОТА", 697f);

            _speed = Label("Speed value", _flightBar, 40f, 28f, 110f, 52f, "000", 36f, _ink, true);
            Label("Speed unit", _flightBar, 150f, 48f, 70f, 26f, "км/ч", 17f, _mutedInk);
            _altitude = Label("Altitude value", _flightBar, 256f, 28f, 110f, 52f, "000", 36f, _ink, true);
            Label("Altitude unit", _flightBar, 371f, 48f, 42f, 26f, "м", 17f, _mutedInk);
            _seconds = Label("Race time", _flightBar, 455f, 27f, 214f, 54f, "00:00.00", 34f, _ink, true);
            _gates = Label("Gates passed", _flightBar, 697f, 29f, 155f, 48f, "0 / 0", 29f, _ink, true);
            BuildWingInstrument();
        }

        private void BuildWingInstrument()
        {
            const float HubX = 891f;
            const float HubY = 44f;
            _leftWing = Paint("Lift indicator left wing", _flightBar, HubX - 24f, HubY, 24f, 3f, _coral).rectTransform;
            _leftWing.pivot = new Vector2(1f, 0.5f);
            _leftWing.anchoredPosition = new Vector2(HubX, -HubY);
            _rightWing = Paint("Lift indicator right wing", _flightBar, HubX, HubY, 24f, 3f, _coral).rectTransform;
            _rightWing.pivot = new Vector2(0f, 0.5f);
            _rightWing.anchoredPosition = new Vector2(HubX, -HubY);
            Paint("Lift indicator fuselage", _flightBar, HubX - 2f, HubY - 5f, 4f, 10f, _coral);
            _wing = Label("Wing position", _flightBar, 930f, 24f, 145f, 26f,
                "Крылья раскрыты", 17f, _ink);
            _liftLabel = Label("Updraft indicator", _flightBar, 930f, 51f, 145f, 25f,
                "Набор высоты", 17f, _ink);
        }

        private void BuildSheet(RectTransform parent)
        {
            _sheetCard = CreateRect("Entered race result", parent);
            _sheetCard.anchorMin = new Vector2(0f, 0.5f);
            _sheetCard.anchorMax = _sheetCard.anchorMin;
            _sheetCard.pivot = new Vector2(0f, 0.5f);
            _sheetCard.anchoredPosition = new Vector2(MenuInset, 0f);
            _sheetCard.sizeDelta = new Vector2(710f, 324f);

            AddPaint(Cover("Result paper", _sheetCard), _paper);
            RectTransform binding = Cover("Result binder stripe", _sheetCard);
            binding.anchorMax = new Vector2(0f, 1f);
            binding.sizeDelta = new Vector2(7f, 0f);
            AddPaint(binding, _coral);
            Paint("Result ledger rule", _sheetCard, 38f, 74f, 634f, 2f, _rule);
            _reportStamp = AddArtwork(Place("Result route thumbnail", _sheetCard, 583f, 11f, 79f, 79f),
                _routeStamps, ReadStamp(0));
            _routeName = Label("Current course", _sheetCard, 38f, 30f, 525f, 37f, string.Empty, 26f, _mutedInk);
            _title = Label("Report title", _sheetCard, 35f, 94f, 641f, 68f, string.Empty, 53f, _ink, true);
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 39f;
            _title.fontSizeMax = 53f;
            _description = Label("Report description", _sheetCard, 38f, 164f, 634f, 40f,
                string.Empty, 24f, _mutedInk);

            RectTransform record = Place("Flight score", _sheetCard, 38f, 215f, 634f, 104f);
            _resultBlock = record.gameObject;
            Paint("Recorded score rule", record, 0f, 0f, 634f, 1f, _rule);
            _resultLabel = Label("Score status", record, 0f, 14f, 595f, 28f, string.Empty, 22f, _mutedInk);
            _resultValue = Label("Score time", record, -4f, 37f, 598f, 73f, string.Empty, 51f, _ink, true);
            _resultValue.overflowMode = TextOverflowModes.Overflow;

            _sheetActions = Place("Flight report actions", _sheetCard, 38f, 349f, 646f, 56f);
            Paint("Report action key", _sheetActions, 0f, 8f, 94f, 38f, _coral);
            _actionKey = Label("Action key", _sheetActions, 0f, 8f, 94f, 38f, string.Empty, 16f, _paper, true);
            _actionKey.alignment = TextAlignmentOptions.Center;
            _action = Label("Action caption", _sheetActions, 110f, 7f, 245f, 42f, string.Empty, 26f, _ink, true);
            _exit = Label("Other actions", _sheetActions, 360f, 6f, 284f, 42f, string.Empty, 20f, _mutedInk);
        }

        private void InstrumentName(string text, float x)
        {
            Label(text, _flightBar, x, 12f, 165f, 24f, text, 17f, _ink);
        }

        private static RawImage AddArtwork(RectTransform rect, Texture texture, Rect region)
        {
            RawImage image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.uvRect = region;
            image.raycastTarget = false;
            image.enabled = texture != null;
            return image;
        }

        private static Rect ReadStamp(int course)
        {
            const float TileSize = 0.5f;
            const float Gutter = 0.006f;
            float left = course % 2 * TileSize + Gutter;
            float bottom = (1 - course / 2) * TileSize + Gutter;
            float size = TileSize - Gutter * 2f;
            return new Rect(left, bottom, size, size);
        }

        private TMP_Text Label(string name, RectTransform parent, float x, float y, float width, float height,
            string text, float size, Color color, bool isDisplay = false)
        {
            RectTransform rect = Place(name, parent, x, y, width, height);
            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _bodyFont;
            if (isDisplay)
            {
                label.font = _displayFont;
            }

            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Truncate;
            label.richText = false;
            label.raycastTarget = false;
            return label;
        }
    }
}
