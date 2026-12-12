using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const float JoystickDiameter = 166f;
        private const float WingButtonWidth = 246f;
        private const float WingButtonHeight = 72f;
        private const float ExtendedInset = 22f;
        private const float HiddenInset = 74f;
        private const float TipHeight = -35f;
        private const float OpenDuration = 0.32f;
        private const float RetractDuration = 0.11f;

        private RunInputSurface _steering;
        private RectTransform _wingSwitch;
        private RectTransform _leftTip;
        private RectTransform _rightTip;
        private RectTransform _portWingIcon;
        private RectTransform _starboardWingIcon;
        private TMP_Text _wingAction;
        private float _slideOrigin;
        private float _slideProgress = 1f;
        private float _displayedWingFold;
        private float _targetWingFold;
        private bool _isFoldShown;

        private void BuildFlight()
        {
            _flight = MakeLayer("Flight HUD");
            RectTransform flight = (RectTransform)_flight.transform;
            BuildTouchSurface(flight);
            BuildTelemetry(flight);
            BuildCoinConsole(flight);
            BuildWingControl(flight);
            BuildReport();
            BuildPause();
        }

        private void BuildTouchSurface(RectTransform flight)
        {
            RectTransform area = Rectangle("Flight steering", flight);
            area.sizeDelta = new Vector2(Width, Height);
            Image surface = Paint(area, Color.clear);
            surface.raycastTarget = true;
            surface.canvasRenderer.cullTransparentMesh = false;

            RectTransform stick = Rectangle("Joystick visuals", area);
            stick.sizeDelta = Vector2.one * JoystickDiameter;
            CanvasGroup visuals = stick.gameObject.AddComponent<CanvasGroup>();
            visuals.blocksRaycasts = false;
            Image dial = FleetPicture("Joystick bezel", stick,
                new Rect(0f, 0f, JoystickDiameter, JoystickDiameter), "PauseBezel");
            dial.color = new Color(0.9f, 1f, 1f, 0.72f);

            Plate("Pitch up mark", stick, new Rect(82f, 20f, 2f, 15f), _sky);
            Plate("Pitch down mark", stick, new Rect(82f, 131f, 2f, 15f), _sky);
            Plate("Roll left mark", stick, new Rect(20f, 82f, 15f, 2f), _sky);
            Plate("Roll right mark", stick, new Rect(131f, 82f, 15f, 2f), _sky);

            RectTransform grip = Rectangle("Joystick grip", stick);
            grip.sizeDelta = new Vector2(60f, 60f);
            FleetPicture("Grip bezel", grip, new Rect(0f, 0f, 60f, 60f), "PauseBezel");
            WingIcon("Grip flight mark", grip, new Rect(13f, 19f, 34f, 22f), _openWingSprite, _mint);

            _steering = area.gameObject.AddComponent<RunInputSurface>();
            _steering.SetUp(area, stick, grip, visuals);
        }

        private void FitFlight(Vector2 viewport)
        {
            const float Margin = 15f;
            Vector2 gutter = (viewport - new Vector2(Width, Height)) * 0.5f;
            _instrumentPod.anchoredPosition = new Vector2(Margin - gutter.x, gutter.y - Margin);
            float consoleX = Width + gutter.x - Margin - _coinConsole.sizeDelta.x;
            _coinConsole.anchoredPosition = new Vector2(consoleX, gutter.y - Margin);
            float wingX = (Width - WingButtonWidth) * 0.5f;
            float wingY = Height + gutter.y - WingButtonHeight - 27f;
            _wingSwitch.anchoredPosition = new Vector2(wingX, -wingY);
        }

        private void BuildWingControl(RectTransform flight)
        {
            Rect area = new Rect(0f, 0f, WingButtonWidth, WingButtonHeight);
            RunTapButton button = MakeButton("Toggle wings", flight, area, new RunAction(RunCommand.ToggleWings),
                out RectTransform wingButton);
            _wingSwitch = (RectTransform)button.transform;
            Sprite tip = LoadIcon("WingTip");
            _leftTip = WingIcon("Port feathers", wingButton, new Rect(0f, 0f, 60f, 50f), tip,
                Color.white).rectTransform;
            _leftTip.pivot = new Vector2(1f, 0.5f);
            _rightTip = WingIcon("Starboard feathers", wingButton, new Rect(0f, 0f, 60f, 50f), tip,
                Color.white).rectTransform;
            _rightTip.pivot = new Vector2(1f, 0.5f);
            _rightTip.localScale = new Vector3(-1f, 1f, 1f);
            PositionWingTips(ExtendedInset);

            WingIcon("Wing switch plate", wingButton, area, LoadIcon("WingKey"), Color.white);
            Sprite wing = LoadIcon("GliderWing");
            _portWingIcon = BuildWingSymbol(wingButton, wing, "Port wing symbol");
            _portWingIcon.localScale = new Vector3(-1f, 1f, 1f);
            _starboardWingIcon = BuildWingSymbol(wingButton, wing, "Starboard wing symbol");
            WingIcon("Glider profile", wingButton, new Rect(29f, 20f, 12f, 26f), LoadIcon("GliderBody"), _navy);
            _wingAction = InstrumentCaption("Wing switch action", wingButton, new Rect(62f, 11f, 167f, 44f),
                "Сложить крылья", 20f, _cream, true);
            FitCaption(_wingAction, 14f);
        }

        private RectTransform BuildWingSymbol(RectTransform button, Sprite wing, string name)
        {
            RectTransform symbol = WingIcon(name, button, new Rect(0f, 0f, 16f, 8f), wing, _navy).rectTransform;
            symbol.pivot = new Vector2(0f, 0.5f);
            symbol.anchoredPosition = new Vector2(35f, -30f);
            return symbol;
        }

        private void RenderFlight(RunFrame frame)
        {
            switch (frame.Phase)
            {
                case RunPhase.Paused:
                case RunPhase.Settings:
                    ShowPause(frame);
                    return;

                case RunPhase.Crashed:
                    ShowReport(frame);
                    return;
            }

            ShowLayer(_flight);
            UpdateTelemetry(frame);
            UpdateCoins(frame);
            UpdateWings(frame.IsFoldRequested);
        }

        private void UpdateWings(bool isFolded)
        {
            if (_isFoldShown == isFolded)
            {
                return;
            }

            _slideOrigin = _leftTip.anchoredPosition.x;
            _slideProgress = 0f;
            _isFoldShown = isFolded;
            _targetWingFold = 0f;
            _wingAction.color = _cream;
            SetText(_wingAction, "Сложить крылья");

            if (isFolded)
            {
                _targetWingFold = 1f;
                _wingAction.color = _amber;
                SetText(_wingAction, "Раскрыть крылья");
            }
        }

        private void AnimateWingIcon()
        {
            if (_portWingIcon == null)
            {
                return;
            }

            if (_slideProgress < 1f)
            {
                SlideWingTips(Time.unscaledDeltaTime);
            }

            if (_displayedWingFold == _targetWingFold)
            {
                return;
            }

            _displayedWingFold = Mathf.MoveTowards(_displayedWingFold, _targetWingFold, Time.unscaledDeltaTime * 6f);
            float sweep = Mathf.SmoothStep(0f, 57f, _displayedWingFold);
            _portWingIcon.localRotation = Quaternion.Euler(0f, 0f, sweep);
            _starboardWingIcon.localRotation = Quaternion.Euler(0f, 0f, -sweep);
        }

        private void SlideWingTips(float seconds)
        {
            if (_isFoldShown)
            {
                _slideProgress = Mathf.Min(1f, _slideProgress + seconds / RetractDuration);
                PositionWingTips(Mathf.SmoothStep(_slideOrigin, HiddenInset, _slideProgress));
                return;
            }

            _slideProgress = Mathf.Min(1f, _slideProgress + seconds / OpenDuration);
            PositionWingTips(Mathf.Lerp(_slideOrigin, ExtendedInset, EaseOutCubic(_slideProgress)));
        }

        private void PositionWingTips(float inset)
        {
            _leftTip.anchoredPosition = new Vector2(inset, TipHeight);
            _rightTip.anchoredPosition = new Vector2(WingButtonWidth - inset, TipHeight);
        }
    }
}
