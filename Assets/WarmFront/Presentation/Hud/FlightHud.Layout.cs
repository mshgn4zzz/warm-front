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
            _menuCard = CreateRect("Flight map sheet", parent);
            _menuCard.anchorMin = new Vector2(0f, 0.5f);
            _menuCard.anchorMax = _menuCard.anchorMin;
            _menuCard.pivot = new Vector2(0f, 0.5f);
            _menuCard.anchoredPosition = new Vector2(70f, 0f);
            _menuCard.sizeDelta = new Vector2(596f, 736f);

            Paint("Print edge", _menuCard, 6f, 9f, 596f, 736f, new Color32(23, 58, 55, 102));
            Paint("Paper", _menuCard, 0f, 0f, 596f, 736f, _paper);
            Paint("Accent", _menuCard, 36f, 36f, 58f, 4f, _coral);

            TMP_Text headline = Label("Title first line", _menuCard, 34f, 48f, 531f, 91f,
                "ТЁПЛЫЙ", 75f, _ink, true);
            TMP_Text subtitle = Label("Title second line", _menuCard, 34f, 128f, 531f, 91f,
                "ФРОНТ", 75f, _coral, true);
            headline.overflowMode = TextOverflowModes.Overflow;
            subtitle.overflowMode = TextOverflowModes.Overflow;
            Label("Objective", _menuCard, 36f, 231f, 518f, 42f,
                "Пройди ворота и улучши своё время.", 26f, _mutedInk);

            Paint("Course divider", _menuCard, 36f, 296f, 524f, 1f, _seafoam);
            BuildCourseRows();

            _menuBest = Label("Selected course record", _menuCard, 36f, 518f, 518f, 40f,
                string.Empty, 22f, _mutedInk);
            Paint("Takeoff button", _menuCard, 36f, 565f, 524f, 58f, _coral);
            Paint("Enter key background", _menuCard, 53f, 578f, 96f, 32f, _paper);
            TMP_Text takeoffKey = Label("Enter key", _menuCard, 53f, 578f, 96f, 32f,
                "ENTER", 17f, _coral, true);
            takeoffKey.alignment = TextAlignmentOptions.Center;
            Label("Start action", _menuCard, 169f, 575f, 362f, 40f, "Взлёт", 28f, _paper, true);

            Label("Steering and pitch", _menuCard, 36f, 647f, 540f, 32f,
                "A / D  Поворот     W / S  Пикирование и набор", 18f, _ink);
            Label("Wing control", _menuCard, 36f, 680f, 540f, 30f,
                "SPACE  Удерживать, чтобы сложить крылья", 18f, _ink);
            AssignCourseSelection(0, 0f);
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
                RectTransform row = Place($"Course {course + 1}", _menuCard, 0f, 309f + course * 68f, 596f, 59f);
                _courses[course] = row;
                _courseBacks[course] = Paint("Course plate", row, 36f, 0f, 514f, 59f, _seafoam);
                _courseMarks[course] = Paint("Active edge", row, 36f, 0f, 5f, 59f, _coral);
                _courseKeys[course] = Label("Selection key", row, 58f, 7f, 40f, 45f,
                    (course + 1).ToString(), 22f, _ink, true);
                _courseLabels[course] = Label("Course name", row, 107f, 8f, 330f, 43f,
                    string.Empty, 27f, _ink);
                if (course == 0)
                {
                    _trainingLabel = Label("Tutorial category", row, 418f, 12f, 112f, 33f,
                        "УЧЕБНЫЙ", 15f, _ink);
                }
            }
        }

        private void BuildInstruments(RectTransform parent)
        {
            _flightBar = CreateRect("Pilot instrument strip", parent);
            _flightBar.anchorMin = new Vector2(0.5f, 0f);
            _flightBar.anchorMax = _flightBar.anchorMin;
            _flightBar.pivot = new Vector2(0.5f, 0f);
            _flightBar.anchoredPosition = new Vector2(0f, 40f);
            _flightBar.sizeDelta = new Vector2(1072f, 96f);
            AddPaint(_flightBar, _pine);

            Paint("Upper edge", _flightBar, 0f, 0f, 1072f, 3f, _seafoam);
            Paint("Speed separator", _flightBar, 201f, 18f, 1f, 60f, _seafoam);
            Paint("Altitude separator", _flightBar, 386f, 18f, 1f, 60f, _seafoam);
            Paint("Time separator", _flightBar, 626f, 18f, 1f, 60f, _seafoam);
            Paint("Gate separator", _flightBar, 822f, 18f, 1f, 60f, _seafoam);

            InstrumentName("Скорость", 25f);
            InstrumentName("Высота", 227f);
            InstrumentName("Время", 410f);
            InstrumentName("Ворота", 650f);

            _speed = Label("Speed value", _flightBar, 25f, 32f, 128f, 52f, "000", 39f, _warmWhite, true);
            Label("Speed unit", _flightBar, 134f, 47f, 64f, 31f, "км/ч", 18f, _warmWhite);
            _altitude = Label("Altitude value", _flightBar, 227f, 32f, 125f, 52f, "000", 39f, _warmWhite, true);
            Label("Altitude unit", _flightBar, 343f, 47f, 35f, 31f, "м", 18f, _warmWhite);
            _seconds = Label("Time value", _flightBar, 410f, 32f, 208f, 52f, "00:00.00", 34f, _warmWhite, true);
            _gates = Label("Gate value", _flightBar, 650f, 29f, 162f, 47f, "0 / 0", 29f, _warmWhite, true);
            Image gateTrack = Paint("Gate track", _flightBar, 651f, 78f, 149f, 3f, _mutedInk);
            _gateFill = Cover("Gate progress", gateTrack.rectTransform);
            _gateFill.anchorMax = new Vector2(0f, 1f);
            AddPaint(_gateFill, _apricot);

            BuildWingInstrument();
        }

        private void BuildWingInstrument()
        {
            const float HubX = 880f;
            const float HubY = 44f;
            _leftWing = Paint("Left wing", _flightBar, HubX - 28f, HubY, 28f, 3f, _apricot).rectTransform;
            _leftWing.pivot = new Vector2(1f, 0.5f);
            _leftWing.anchoredPosition = new Vector2(HubX, -HubY);
            _rightWing = Paint("Right wing", _flightBar, HubX, HubY, 28f, 3f, _apricot).rectTransform;
            _rightWing.pivot = new Vector2(0f, 0.5f);
            _rightWing.anchoredPosition = new Vector2(HubX, -HubY);
            Paint("Wing center", _flightBar, HubX - 2f, HubY - 5f, 4f, 10f, _apricot);
            _wing = Label("Wing position", _flightBar, 913f, 24f, 140f, 26f,
                "Крылья раскрыты", 16f, _warmWhite);
            _liftLabel = Label("Updraft indicator", _flightBar, 913f, 49f, 144f, 25f,
                "Набор высоты", 16f, _seafoam);
            Image liftTrack = Paint("Updraft track", _flightBar, 913f, 79f, 137f, 3f, _mutedInk);
            _liftFill = AddPaint(Cover("Updraft strength", liftTrack.rectTransform), _apricot);
            _liftFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        }

        private void BuildSheet(RectTransform parent)
        {
            _sheetCard = CreateRect("Flight report sheet", parent);
            _sheetCard.anchorMin = Vector2.one * 0.5f;
            _sheetCard.anchorMax = Vector2.one * 0.5f;
            _sheetCard.pivot = Vector2.one * 0.5f;
            _sheetCard.sizeDelta = new Vector2(710f, 440f);

            RectTransform edge = Cover("Cast paper edge", _sheetCard);
            edge.offsetMin = new Vector2(8f, -11f);
            edge.offsetMax = edge.offsetMin;
            AddPaint(edge, new Color32(16, 46, 44, 115));
            AddPaint(Cover("Report paper", _sheetCard), _paper);
            Paint("Report accent", _sheetCard, 38f, 36f, 60f, 4f, _coral);
            _routeName = Label("Current course", _sheetCard, 38f, 45f, 634f, 37f, string.Empty, 23f, _mutedInk);
            _title = Label("Report title", _sheetCard, 35f, 83f, 641f, 75f, string.Empty, 58f, _ink, true);
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 39f;
            _title.fontSizeMax = 58f;
            _description = Label("Report description", _sheetCard, 38f, 162f, 634f, 32f,
                string.Empty, 22f, _mutedInk);

            RectTransform record = Place("Flight score", _sheetCard, 38f, 215f, 634f, 104f);
            _resultBlock = record.gameObject;
            AddPaint(record, _seafoam);
            _resultLabel = Label("Score status", record, 25f, 12f, 570f, 28f, string.Empty, 21f, _ink);
            _resultValue = Label("Score time", record, 22f, 36f, 575f, 60f, string.Empty, 48f, _ink, true);

            _sheetActions = Place("Flight report actions", _sheetCard, 38f, 349f, 650f, 56f);
            Paint("Primary action plate", _sheetActions, 0f, 0f, 346f, 56f, _coral);
            Paint("Action key plate", _sheetActions, 15f, 13f, 94f, 30f, _paper);
            _actionKey = Label("Action key", _sheetActions, 15f, 13f, 94f, 30f, string.Empty, 15f, _coral, true);
            _actionKey.alignment = TextAlignmentOptions.Center;
            _action = Label("Action caption", _sheetActions, 128f, 7f, 208f, 42f, string.Empty, 25f, _paper);
            _exit = Label("Other actions", _sheetActions, 367f, 6f, 284f, 42f, string.Empty, 19f, _ink);
        }

        private void InstrumentName(string text, float x)
        {
            Label(text, _flightBar, x, 12f, 165f, 25f, text, 19f, _seafoam);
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
