using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const float JoystickDiameter = WingFoldGesture.DialRadius * 2f;
        private const float FoldDuration = 0.11f;
        private const float OpenDuration = 0.24f;
        private const float WingSweep = 57f;
        private const float GripDiameter = 60f;

        private RunInputSurface _steering;
        private RectTransform _foldGuide;
        private RectTransform _grip;
        private Image _gripBody;
        private Image _portWingIcon;
        private Image _starboardWingIcon;
        private float _displayedWingFold;

        private void BuildFlight()
        {
            _flight = MakeLayer("Flight HUD");
            RectTransform flight = (RectTransform)_flight.transform;
            BuildTouchSurface(flight);
            BuildTelemetry(flight);
            BuildCoinConsole(flight);
            BuildDispatch(flight);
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

            _foldGuide = Rectangle("Wing fold guide", stick);
            _foldGuide.sizeDelta = new Vector2(72f, 32f);
            Paint(_foldGuide, Color.white).sprite = LoadIcon("FoldGuide");

            _grip = Rectangle("Joystick grip", stick);
            _grip.sizeDelta = Vector2.one * GripDiameter;
            FleetPicture("Grip bezel", _grip, new Rect(0f, 0f, GripDiameter, GripDiameter), "PauseBezel");
            PositionFoldGuide(0f);
            Sprite wing = LoadIcon("GliderWing");
            _portWingIcon = BuildWingSymbol(wing, "Port wing symbol");
            _portWingIcon.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            _starboardWingIcon = BuildWingSymbol(wing, "Starboard wing symbol");
            _gripBody = WingIcon("Glider profile", _grip, new Rect(23f, 15f, 14f, 30f),
                LoadIcon("GliderBody"), _mint);

            _steering = area.gameObject.AddComponent<RunInputSurface>();
            _steering.SetUp(area, stick, _grip, visuals);
        }

        private Image BuildWingSymbol(Sprite wing, string name)
        {
            Image symbol = WingIcon(name, _grip, new Rect(0f, 0f, 19f, 9.5f), wing, _mint);
            symbol.rectTransform.pivot = new Vector2(0f, 0.5f);
            symbol.rectTransform.anchoredPosition = new Vector2(30f, -26f);
            return symbol;
        }

        private void FitFlight(Vector2 viewport)
        {
            const float Margin = 15f;
            Vector2 gutter = (viewport - new Vector2(Width, Height)) * 0.5f;
            _topGutter = gutter.y;
            _instrumentPod.anchoredPosition = new Vector2(Margin - gutter.x, gutter.y - Margin);
            float consoleX = Width + gutter.x - Margin - _coinConsole.sizeDelta.x;
            _coinConsole.anchoredPosition = new Vector2(consoleX, gutter.y - Margin);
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
            UpdateDispatch(frame);
            AnimateWingIcon(frame.IsFoldRequested);
        }

        private void AnimateWingIcon(bool isFolded)
        {
            float target = 0f;
            float duration = OpenDuration;
            if (isFolded)
            {
                target = 1f;
                duration = FoldDuration;
            }

            if (_displayedWingFold == target)
            {
                if (_grip.gameObject.activeInHierarchy)
                {
                    PositionFoldGuide(target);
                }

                return;
            }

            _displayedWingFold = Mathf.MoveTowards(_displayedWingFold, target, Time.unscaledDeltaTime / duration);
            float progress = Mathf.SmoothStep(0f, 1f, _displayedWingFold);
            PositionFoldGuide(progress);
            float sweep = WingSweep * progress;
            _portWingIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, sweep);
            _starboardWingIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -sweep);
            Color tint = Color.Lerp(_mint, _amber, progress);
            _portWingIcon.color = tint;
            _starboardWingIcon.color = tint;
            _gripBody.color = tint;
        }

        private void PositionFoldGuide(float progress)
        {
            float height = _foldGuide.sizeDelta.y;
            float distance = WingFoldGesture.FoldDistance - height * 0.5f;
            float direction = 1f - 2f * progress;
            if (direction > 0f)
            {
                float clearance = (GripDiameter + height) * 0.5f;
                distance = Mathf.Max(distance, clearance - _grip.anchoredPosition.y);
            }
            else
            {
                distance = -distance;
            }

            _foldGuide.anchoredPosition = Vector2.down * distance;
            _foldGuide.localScale = new Vector3(1f, direction, 1f);
        }
    }
}
