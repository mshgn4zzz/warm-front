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
        private const float MenuInset = 88f;
        private const float MaximumTapeSpeed = 54f;
        private const float MaximumTapeAltitude = 120f;
        private const float LayoutSnap = 0.001f;
        private const int FadeSamples = 64;

        [SerializeField] private string[] _courseNames = { "Линия термиков", "Коралловый разлом", "Гребень ветра" };

        private readonly Color _paper = new Color32(246, 232, 199, 255);
        private readonly Color _ink = new Color32(24, 55, 53, 255);
        private readonly Color _mutedInk = new Color32(51, 79, 74, 255);
        private readonly Color _coral = new Color32(158, 53, 38, 255);
        private readonly Color _rule = new Color32(54, 75, 58, 112);
        private readonly Color _courseIdle = new Color32(250, 229, 188, 0);
        private readonly Color _courseActive = new Color32(250, 229, 188, 197);

        private TMP_FontAsset _displayFont;
        private TMP_FontAsset _bodyFont;
        private Texture2D _coverTexture;
        private Texture2D _routeStamps;
        private Texture2D _paperFade;
        private RawImage _coverArt;
        private RawImage _reportStamp;
        private RawImage _coverWash;
        private FlightInstrumentTape _landingStrip;
        private CanvasGroup _menu;
        private CanvasGroup _flight;
        private CanvasGroup _sheet;
        private RectTransform _menuCard;
        private RectTransform _flightBar;
        private RectTransform _sheetCard;
        private RectTransform _sheetActions;
        private Image _sideShade;
        private RectTransform _leftWing;
        private RectTransform _rightWing;
        private TMP_Text _menuBest;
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
        private Vector2 _coverSize;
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
            _coverTexture = Resources.Load<Texture2D>("WarmFrontHud/Cover");
            _routeStamps = Resources.Load<Texture2D>("WarmFrontHud/RouteStamps");
            _paperFade = CreatePaperFade();

            BuildCanvas();
            AssignCourseLabels();
            _menu.alpha = 1f;
            SetLayerOpacity(_flight, 0f);
            SetLayerOpacity(_sheet, 0f);
            _isReady = true;
        }

        private void OnEnable()
        {
            Canvas.willRenderCanvases += CropCover;
        }

        private void OnDisable()
        {
            Canvas.willRenderCanvases -= CropCover;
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
            if (_paperFade != null)
            {
                Destroy(_paperFade);
            }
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
            if (Mathf.Abs(value - target) < LayoutSnap)
            {
                return target;
            }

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

            SetLayerOpacity(_menu, Approach(_menu.alpha, menuAlpha, EnterResponse, seconds));
            SetLayerOpacity(_flight, Approach(_flight.alpha, flightAlpha, TelemetryResponse, seconds));
            SetLayerOpacity(_sheet, Approach(_sheet.alpha, sheetAlpha, EnterResponse, seconds));
            UpdateShade(shadeAlpha, seconds);

            if (_menu.gameObject.activeSelf)
            {
                _menuCard.anchoredPosition = new Vector2(MenuInset - (1f - _menu.alpha) * 55f, 0f);
                AnimateCourseSelection(seconds);
            }

            if (_flight.gameObject.activeSelf)
            {
                _flightBar.anchoredPosition = new Vector2(0f, 29f - (1f - _flight.alpha) * 25f);
                AnimateInstruments(seconds);
            }

            if (_sheet.gameObject.activeSelf)
            {
                _sheetCard.anchoredPosition = new Vector2(MenuInset - (1f - _sheet.alpha) * 38f, 0f);
            }
        }

        private static void SetLayerOpacity(CanvasGroup layer, float opacity)
        {
            if (layer.alpha != opacity)
            {
                layer.alpha = opacity;
            }

            bool isVisible = opacity > 0f;
            if (layer.gameObject.activeSelf != isVisible)
            {
                layer.gameObject.SetActive(isVisible);
            }
        }

        private void UpdateShade(float target, float seconds)
        {
            Color shade = _sideShade.color;
            float opacity = Approach(shade.a, target, EnterResponse, seconds);
            if (shade.a != opacity)
            {
                shade.a = opacity;
                _sideShade.color = shade;
            }

            _sideShade.enabled = opacity > 0f;
        }

        private static Texture2D CreatePaperFade()
        {
            Texture2D texture = new Texture2D(FadeSamples, 1, TextureFormat.RGBA32, false, true);
            texture.name = "Competition poster ink support";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[FadeSamples];
            for (int sample = 0; sample < FadeSamples; sample++)
            {
                float position = sample / (float)(FadeSamples - 1);
                float softEdge = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.54f, 1f, position));
                byte opacity = (byte)Mathf.RoundToInt(softEdge * 219f);
                pixels[sample] = new Color32(255, 255, 255, opacity);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void CropCover()
        {
            if (_coverArt == null || _coverTexture == null)
            {
                return;
            }

            Vector2 size = _coverArt.rectTransform.rect.size;
            if (size == _coverSize || size.x <= 0f || size.y <= 0f)
            {
                return;
            }

            _coverSize = size;
            float screenAspect = size.x / size.y;
            float artAspect = _coverTexture.width / (float)_coverTexture.height;
            float narrowLayout = Mathf.InverseLerp(1.72f, 1.33f, screenAspect);
            Color wash = _paper;
            wash.a = narrowLayout;
            _coverWash.color = wash;
            _coverWash.enabled = narrowLayout > 0f;
            if (screenAspect > artAspect)
            {
                float height = artAspect / screenAspect;
                _coverArt.uvRect = new Rect(0f, (1f - height) * 0.5f, 1f, height);
                return;
            }

            float width = screenAspect / artAspect;
            _coverArt.uvRect = new Rect((1f - width) * 0.24f, 0f, width, 1f);
        }

        private void AnimateCourseSelection(float seconds)
        {
            for (int course = 0; course < CourseCount; course++)
            {
                Color plate = _courseIdle;
                float x = 0f;
                if (course == _selectedCourse)
                {
                    plate = _courseActive;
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
            float speed = Mathf.Clamp01(_frame.Speed / MaximumTapeSpeed);
            float altitude = Mathf.Clamp01(_frame.Altitude / MaximumTapeAltitude);
            _landingStrip.SetReadings(speed, altitude, _gateProgress, _lift);
            _liftLabel.alpha = Mathf.Clamp01(_lift * 4f);
            _speed.color = Color.Lerp(_ink, _coral, _wingFold);
        }
    }
}
