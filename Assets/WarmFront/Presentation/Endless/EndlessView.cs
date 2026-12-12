using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    [DisallowMultipleComponent]
    public partial class EndlessView : MonoBehaviour
    {
        private const float Width = 540f;
        private const float Height = 960f;

        [SerializeField] private bool _isMenu;

        private readonly List<RunTapButton> _buttons = new List<RunTapButton>();
        private readonly List<RectTransform> _modalShades = new List<RectTransform>(2);
        private readonly Color _navy = new Color32(17, 40, 54, 255);
        private readonly Color _cream = new Color32(255, 248, 231, 255);
        private readonly Color _muted = new Color32(78, 100, 103, 255);
        private readonly Color _line = new Color32(172, 181, 165, 255);
        private readonly Color _coral = new Color32(251, 104, 79, 255);
        private readonly Color _mint = new Color32(106, 238, 201, 255);
        private readonly Color _airInk = new Color32(17, 30, 32, 255);
        private readonly Color _sky = new Color32(133, 206, 232, 255);
        private readonly Color _amber = new Color32(235, 193, 107, 255);
        private readonly Color _flightPaper = new Color32(250, 239, 219, 255);

        private TMP_FontAsset _displayFont;
        private TMP_FontAsset _bodyFont;
        private Sprite _openWingSprite;
        private Canvas _canvas;
        private RectTransform _safeArea;
        private RectTransform _page;
        private CanvasGroup _main;
        private CanvasGroup _hangar;
        private CanvasGroup _flight;
        private CanvasGroup _visibleLayer;
        private Rect _deviceSafeArea;
        private Vector2Int _deviceSize;

        public event Action<RunAction> Requested;
        public event Action<Vector2> OrbitRequested;
        public event Action<AudioSettingsFrame> AudioSettingsChanged;

        private void Start()
        {
            Build();
        }

        private void Update()
        {
            if (_canvas == null)
            {
                return;
            }

            FitViewport(new Vector2Int(Screen.width, Screen.height), Screen.safeArea);
            AnimateTakeoff();
            AnimateHangarDrawer();

            if (_visibleLayer != null && _visibleLayer.alpha < 1f)
            {
                AnimateLayer();
            }

            if (_journal != null && _visibleLayer == _journal)
            {
                AnimateLogbook();
            }
            else if (_isMenu == false && _visibleLayer == _pause)
            {
                AnimatePause();
            }
            else if (_isMenu == false && _visibleLayer == _report)
            {
                AnimateReport();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus == false)
            {
                ClearSteering();
            }
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                ClearSteering();
            }
        }

        private void OnDestroy()
        {
            foreach (RunTapButton button in _buttons)
            {
                if (button != null)
                {
                    button.Tapped -= NotifyRequested;
                }
            }

            ReleaseHangarGestures();
            ReleaseAudioSettings();
            ReleaseFont(_displayFont);
            ReleaseFont(_bodyFont);
        }

        public void SetUp(bool isMenu)
        {
            if (_canvas != null && isMenu != _isMenu)
            {
                throw new InvalidOperationException("The view mode cannot change after the interface is built.");
            }

            _isMenu = isMenu;
        }

        public Vector2 ReadSteering(out bool isFoldRequested)
        {
            if (_steering == null)
            {
                isFoldRequested = false;
                return Vector2.zero;
            }

            isFoldRequested = _steering.IsFoldRequested;
            return _steering.Steering;
        }

        public void BeginImpact()
        {
            ClearSteering();
            if (_visibleLayer != null)
            {
                _visibleLayer.gameObject.SetActive(false);
                _visibleLayer = null;
            }
        }

        public void Render(RunFrame frame)
        {
            Build();
            if (frame.Phase == RunPhase.Journal)
            {
                ShowJournal(frame);
                return;
            }

            if (_isMenu)
            {
                RenderMenu(frame);
                return;
            }

            RenderFlight(frame);
        }

        public void FitViewport(Vector2Int size, Rect safe)
        {
            if (_canvas == null)
            {
                throw new InvalidOperationException("Build the view before setting its viewport.");
            }

            if (safe == _deviceSafeArea && size == _deviceSize)
            {
                return;
            }

            if (size.x <= 0 || size.y <= 0 || safe.width <= 0f || safe.height <= 0f)
            {
                return;
            }

            _deviceSize = size;
            _deviceSafeArea = safe;
            _safeArea.anchorMin = new Vector2(safe.xMin / size.x, safe.yMin / size.y);
            _safeArea.anchorMax = new Vector2(safe.xMax / size.x, safe.yMax / size.y);
            _safeArea.offsetMin = Vector2.zero;
            _safeArea.offsetMax = Vector2.zero;
            float referenceScale = Mathf.Min(size.x / Width, size.y / Height);
            float safeScale = Mathf.Min(safe.width / Width, safe.height / Height);
            _page.localScale = Vector3.one * Mathf.Min(1f, safeScale / referenceScale);

            if (_isMenu)
            {
                FitMenu(safe.height / safeScale);
            }
            else
            {
                FitFlight(safe.size / safeScale);
            }

            Vector2 screenSize = size;
            Vector2 screenOffset = (screenSize * 0.5f - safe.center) / safeScale;
            foreach (RectTransform shade in _modalShades)
            {
                shade.sizeDelta = screenSize / safeScale;
                shade.anchoredPosition = screenOffset;
            }

            if (_steering != null)
            {
                _steering.FitScreen(screenSize / safeScale, screenOffset);
            }
        }

        private void Build()
        {
            if (_canvas != null)
            {
                return;
            }

            Shader distanceField = Resources.Load<Shader>("WarmFrontHud/TMP_SDF-Mobile");
            if (distanceField == null)
            {
                throw new InvalidOperationException("The HUD distance field shader is missing.");
            }

            _displayFont = LoadFont("RussoOne-Regular");
            _bodyFont = LoadFont("RobotoCondensed-SemiBold");

            GameObject canvasObject = new GameObject("Mobile interface", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasObject.AddComponent<GraphicRaycaster>();

            _safeArea = Rectangle("Safe area", (RectTransform)canvasObject.transform);
            _page = Rectangle("Portrait layout", _safeArea);
            _page.sizeDelta = new Vector2(Width, Height);

            if (_isMenu)
            {
                _openWingSprite = LoadIcon("WingOpen");
                BuildMenu();
                BuildMenuSettings();
                ShowLayer(_main);
            }
            else
            {
                BuildFlight();
                ShowLayer(_flight);
            }

            FitViewport(new Vector2Int(Screen.width, Screen.height), Screen.safeArea);
        }

        private void ShowLayer(CanvasGroup layer)
        {
            if (ReferenceEquals(_visibleLayer, layer))
            {
                return;
            }

            if (_visibleLayer != null)
            {
                _visibleLayer.gameObject.SetActive(false);
            }

            _visibleLayer = layer;
            _visibleLayer.alpha = 0f;
            _visibleLayer.blocksRaycasts = false;
            _visibleLayer.gameObject.SetActive(true);
        }

        private void AnimateLayer()
        {
            _visibleLayer.alpha = Mathf.MoveTowards(_visibleLayer.alpha, 1f, Time.unscaledDeltaTime * 6f);
            _visibleLayer.blocksRaycasts = _visibleLayer.alpha >= 0.85f;
            if (_visibleLayer == _main)
            {
                PositionMenu(_main.alpha);
            }
        }

        private void NotifyRequested(RunAction action)
        {
            Requested?.Invoke(action);
        }

        private void ClearSteering()
        {
            if (_steering != null)
            {
                _steering.Clear();
            }
        }
    }
}
