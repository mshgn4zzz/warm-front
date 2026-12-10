using System;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using WarmFront.Application;

namespace WarmFront.Presentation.Hud
{
    [DisallowMultipleComponent]
    public partial class FlightHud : MonoBehaviour, IFlightView
    {
        private const int CourseCount = 3;
        private const float EnterResponse = 9f;
        private const float TelemetryResponse = 14f;
        private const float WingResponse = 13f;

        [SerializeField] private string[] _courseNames = { "Линия термиков", "Коралловый разлом", "Гребень ветра" };

        private readonly Color _paper = new Color32(255, 246, 222, 255);
        private readonly Color _ink = new Color32(23, 58, 55, 255);
        private readonly Color _pine = new Color32(29, 74, 68, 244);
        private readonly Color _mutedInk = new Color32(69, 99, 86, 255);
        private readonly Color _seafoam = new Color32(205, 222, 199, 255);
        private readonly Color _warmWhite = new Color32(248, 238, 216, 255);
        private readonly Color _coral = new Color32(180, 62, 42, 255);
        private readonly Color _apricot = new Color32(255, 180, 122, 255);

        private TMP_FontAsset _displayFont;
        private TMP_FontAsset _bodyFont;
        private CanvasGroup _menu;
        private CanvasGroup _flight;
        private CanvasGroup _sheet;
        private RectTransform _menuCard;
        private RectTransform _flightBar;
        private RectTransform _sheetCard;
        private RectTransform _sheetActions;
        private RectTransform _gateFill;
        private Image _sideShade;
        private Image _liftFill;
        private RectTransform _leftWing;
        private RectTransform _rightWing;
        private TMP_Text _menuBest;
        private TMP_Text _trainingLabel;
        private TMP_Text _speed;
        private TMP_Text _altitude;
        private TMP_Text _seconds;
        private TMP_Text _gates;
        private TMP_Text _wing;
        private TMP_Text _liftLabel;
        private TMP_Text _routeName;
        private TMP_Text _title;
        private TMP_Text _description;
        private TMP_Text _resultValue;
        private TMP_Text _resultLabel;
        private TMP_Text _actionKey;
        private TMP_Text _action;
        private TMP_Text _exit;
        private GameObject _resultBlock;
        private RectTransform[] _courses;
        private Image[] _courseBacks;
        private Image[] _courseMarks;
        private TMP_Text[] _courseLabels;
        private TMP_Text[] _courseKeys;
        private FlightFrame _frame;
        private bool _isReady;
        private bool _hasFrame;
        private float _wingFold;
        private float _gateProgress;
        private float _lift;
        private int _selectedCourse;

        private void Awake()
        {
            Shader distanceField = Resources.Load<Shader>("WarmFrontHud/TMP_SDF-Mobile");
            if (distanceField == null)
            {
                throw new InvalidOperationException("The HUD distance field shader is missing.");
            }

            _displayFont = LoadFont("Unbounded-ExtraBold");
            _bodyFont = LoadFont("GolosText-Medium");

            BuildCanvas();
            AssignCourseLabels();
            _menu.alpha = 1f;
            _flight.alpha = 0f;
            _sheet.alpha = 0f;
            _isReady = true;
        }

        private void Update()
        {
            if (_isReady == false)
            {
                return;
            }

            AnimateLayout(Time.deltaTime);
        }

        private void OnDestroy()
        {
            ReleaseFont(_displayFont);
            ReleaseFont(_bodyFont);
        }

        public void SetCourses(string[] names)
        {
            if (names == null || names.Length != CourseCount)
            {
                throw new ArgumentException("HUD expects three course names.", nameof(names));
            }

            _courseNames = (string[])names.Clone();
            if (_isReady)
            {
                AssignCourseLabels();
            }
        }

        public void Render(FlightFrame frame)
        {
            if (_isReady == false)
            {
                _frame = frame;
                return;
            }

            bool isFirstFrame = _hasFrame == false;
            if (isFirstFrame || _frame.Phase != frame.Phase)
            {
                AssignPhaseCopy(frame);
            }

            if (isFirstFrame || _frame.CourseIndex != frame.CourseIndex || _frame.BestSeconds != frame.BestSeconds)
            {
                AssignCourseSelection(frame.CourseIndex, frame.BestSeconds);
            }

            if (frame.Phase == FlightPhase.Racing)
            {
                UpdateNumbers(frame, isFirstFrame);
            }

            _frame = frame;
            _hasFrame = true;
        }

        private static TMP_FontAsset LoadFont(string resourceName)
        {
            Font source = Resources.Load<Font>("WarmFrontHud/" + resourceName);
            if (source == null)
            {
                throw new InvalidOperationException("The font asset is missing: " + resourceName);
            }

            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(
                source, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            if (font == null)
            {
                throw new InvalidOperationException("The font atlas could not be created for " + resourceName);
            }

            font.name = resourceName + " HUD";
            return font;
        }

        private static void ReleaseFont(TMP_FontAsset font)
        {
            if (font == null)
            {
                return;
            }

            foreach (Texture2D atlas in font.atlasTextures)
            {
                if (atlas != null)
                {
                    Destroy(atlas);
                }
            }

            Destroy(font.material);
            Destroy(font);
        }

        private static float Approach(float value, float target, float response, float seconds)
        {
            return Mathf.Lerp(value, target, 1f - Mathf.Exp(-response * seconds));
        }

        private void AnimateLayout(float seconds)
        {
            FlightPhase phase = _frame.Phase;
            float menuAlpha = 0f;
            float flightAlpha = 0f;
            float sheetAlpha = 0f;
            float shadeAlpha = 0f;

            switch (phase)
            {
                case FlightPhase.Ready:
                    menuAlpha = 1f;
                    break;

                case FlightPhase.Racing:
                    flightAlpha = 1f;
                    break;

                default:
                    sheetAlpha = 1f;
                    shadeAlpha = 0.39f;
                    break;
            }

            _menu.alpha = Approach(_menu.alpha, menuAlpha, EnterResponse, seconds);
            _flight.alpha = Approach(_flight.alpha, flightAlpha, TelemetryResponse, seconds);
            _sheet.alpha = Approach(_sheet.alpha, sheetAlpha, EnterResponse, seconds);
            _menuCard.anchoredPosition = new Vector2(70f - (1f - _menu.alpha) * 55f, 0f);
            _flightBar.anchoredPosition = new Vector2(0f, 40f - (1f - _flight.alpha) * 29f);
            _sheetCard.anchoredPosition = new Vector2(0f, -21f * (1f - _sheet.alpha));

            Color shade = _sideShade.color;
            shade.a = Approach(shade.a, shadeAlpha, EnterResponse, seconds);
            _sideShade.color = shade;

            AnimateCourseSelection(seconds);
            AnimateInstruments(seconds);
        }

        private void AnimateCourseSelection(float seconds)
        {
            for (int course = 0; course < CourseCount; course++)
            {
                Color plate = _seafoam;
                float x = 0f;
                if (course == _selectedCourse)
                {
                    plate = _pine;
                    x = 8f;
                }

                _courseBacks[course].color = Color.Lerp(
                    _courseBacks[course].color, plate, 1f - Mathf.Exp(-WingResponse * seconds));
                RectTransform row = _courses[course];
                Vector2 position = row.anchoredPosition;
                position.x = Approach(position.x, x, WingResponse, seconds);
                row.anchoredPosition = position;
            }
        }

        private void AnimateInstruments(float seconds)
        {
            float foldTarget = 0f;
            if (_frame.IsFolded)
            {
                foldTarget = 1f;
            }

            float gateTarget = 0f;
            if (_frame.GateCount > 0)
            {
                gateTarget = Mathf.Clamp01(_frame.GatesPassed / (float)_frame.GateCount);
            }

            _wingFold = Approach(_wingFold, foldTarget, WingResponse, seconds);
            _gateProgress = Approach(_gateProgress, gateTarget, WingResponse, seconds);
            _lift = Approach(_lift, Mathf.Clamp01(_frame.Lift), WingResponse, seconds);

            _leftWing.localRotation = Quaternion.Euler(0f, 0f, 14f + 46f * _wingFold);
            _rightWing.localRotation = Quaternion.Euler(0f, 0f, -14f - 46f * _wingFold);
            _gateFill.anchorMax = new Vector2(_gateProgress, 1f);
            _liftFill.rectTransform.anchorMax = new Vector2(_lift, 1f);
            _liftLabel.alpha = Mathf.Clamp01(_lift * 4f);
            _speed.color = Color.Lerp(_warmWhite, _apricot, _wingFold);
        }
    }
}
