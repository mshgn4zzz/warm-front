using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private RunInputSurface _steering;
        private Image _wingOpenIcon;
        private Image _wingFoldedIcon;
        private RectTransform _attitude;
        private RectTransform _guide;
        private RectTransform _guidePointer;
        private Image _wingPlate;
        private TMP_Text _wingAction;
        private TMP_Text _wingState;
        private TMP_Text _distance;
        private TMP_Text _runCoins;
        private TMP_Text _gates;
        private TMP_Text _speed;
        private TMP_Text _altitude;
        private TMP_Text _climb;
        private TMP_Text _alert;
        private GameObject _alertPanel;
        private GameObject _intro;
        private TMP_Text _reportTitle;
        private TMP_Text _reportOutcome;
        private TMP_Text _reportDistance;
        private TMP_Text _reportCoins;
        private TMP_Text _reportRecord;
        private GameObject _resume;
        private GameObject _restart;
        private float _displayedDistance = -1f;
        private float _displayedSpeed = -1f;
        private float _displayedAltitude = float.NaN;
        private float _displayedClimb = float.NaN;
        private int _displayedRunCoins = -1;
        private int _displayedGates = -1;
        private float _displayedBank = float.NaN;
        private float _displayedWingFold;
        private float _targetWingFold;
        private RunPhase _reportedPhase = RunPhase.Flying;
        private bool _isFoldShown;

        private void BuildFlight()
        {
            _flight = MakeLayer("Flight HUD");
            RectTransform flight = (RectTransform)_flight.transform;
            BuildTouchSurface(flight);
            BuildTelemetry(flight);
            BuildFlightControls(flight);
            BuildFlightAlert(flight);
            BuildGuide(flight);
            BuildReport();
        }

        private void BuildTouchSurface(RectTransform flight)
        {
            Image surface = Plate("Flight steering", flight, new Rect(0f, 0f, Width, Height), Color.clear);
            surface.raycastTarget = true;
            surface.canvasRenderer.cullTransparentMesh = false;
            RectTransform marker = Rectangle("Gesture origin", surface.rectTransform);
            marker.sizeDelta = new Vector2(28f, 28f);
            Plate("Horizontal reticle", marker, new Rect(0f, 13f, 28f, 2f), _cream);
            Plate("Vertical reticle", marker, new Rect(13f, 0f, 2f, 28f), _cream);

            _steering = surface.gameObject.AddComponent<RunInputSurface>();
            _steering.SetUp(surface.rectTransform, marker);
        }

        private void BuildTelemetry(RectTransform flight)
        {
            RectTransform header = Place("Flight score", flight, new Rect(30f, 29f, 480f, 94f));
            Paint(header, _navy);
            Plate("Distance mark", header, new Rect(0f, 0f, 6f, 94f), _coral);
            Caption("Distance label", header, new Rect(17f, 8f, 197f, 24f), "ДАЛЬНОСТЬ", 13f, _mint);
            _distance = Caption("Distance", header, new Rect(17f, 32f, 254f, 51f), "0 м", 33f, _cream, true);
            ScoreCounter(header, 273f, "Монеты", out _runCoins);
            ScoreCounter(header, 374f, "Кольца", out _gates);
            Plate("Counter divider", header, new Rect(359f, 20f, 1f, 54f), _muted);

            RectTransform speed = Instrument(flight, "Velocity", 30f, "КМ/Ч", out _speed);
            _attitude = Rectangle("Bank horizon", speed);
            _attitude.sizeDelta = new Vector2(59f, 21f);
            _attitude.anchoredPosition = new Vector2(0f, -26f);
            Plate("Wings level", _attitude, new Rect(0f, 11f, 50f, 2f), _mint);
            Plate("Port tick", _attitude, new Rect(0f, 6f, 2f, 7f), _mint);
            Plate("Starboard tick", _attitude, new Rect(48f, 6f, 2f, 7f), _mint);
            RectTransform altitude = Instrument(flight, "Altitude", 406f, "ВЫСОТА · М", out _altitude);
            _climb = Caption("Climb rate", altitude, new Rect(10f, 54f, 83f, 22f), "0", 13f, _mint);
        }

        private void ScoreCounter(RectTransform header, float left, string label, out TMP_Text value)
        {
            Caption(label + " label", header, new Rect(left, 15f, 95f, 23f), label, 16f, _mint);
            value = Caption(label, header, new Rect(left, 41f, 93f, 35f), "0", 23f, _cream, true);
        }

        private RectTransform Instrument(
            RectTransform flight, string name, float left, string label, out TMP_Text value)
        {
            RectTransform dial = Place(name, flight, new Rect(left, 140f, 104f, 80f));
            Paint(dial, new Color32(17, 40, 54, 236));
            Caption(name + " label", dial, new Rect(10f, 4f, 91f, 21f), label, 12f, _mint);
            value = Caption(name + " value", dial, new Rect(10f, 23f, 94f, 32f), "0", 23f, _cream, true);
            for (int tick = 0; tick < 3; tick++)
            {
                Plate("Instrument tick", dial, new Rect(89f, 58f + 6f * tick, 6f, 1f), _muted);
            }

            return dial;
        }

        private void BuildFlightControls(RectTransform flight)
        {
            MakeButton("Pause flight", flight, new Rect(30f, 860f, 69f, 69f), new RunAction(RunCommand.Pause),
                out RectTransform pause);
            Plate("Pause plate", pause, new Rect(0f, 0f, 69f, 69f), _navy);
            Plate("Pause left", pause, new Rect(23f, 23f, 7f, 23f), _cream);
            Plate("Pause right", pause, new Rect(39f, 23f, 7f, 23f), _cream);

            MakeButton("Toggle wings", flight, new Rect(354f, 817f, 156f, 112f),
                new RunAction(RunCommand.ToggleWings), out RectTransform wingButton);
            _wingPlate = Plate("Wing switch plate", wingButton, new Rect(0f, 0f, 156f, 112f), _navy);
            Plate("Wing switch rule", wingButton, new Rect(0f, 0f, 156f, 3f), _mint);
            Rect iconArea = new Rect(49f, 11f, 58f, 38f);
            _wingOpenIcon = WingIcon("Open wing silhouette", wingButton, iconArea, _openWingSprite, _mint);
            _wingFoldedIcon = WingIcon("Folded wing silhouette", wingButton, iconArea, _foldedWingSprite, Color.clear);
            _wingState = Caption("Wing configuration", wingButton, new Rect(6f, 50f, 144f, 20f),
                "Крылья раскрыты", 14f, _mint);
            _wingState.alignment = TextAlignmentOptions.Center;
            _wingAction = Caption("Wing switch action", wingButton, new Rect(6f, 71f, 144f, 30f),
                "Сложить", 21f, _cream);
            _wingAction.alignment = TextAlignmentOptions.Center;

            RectTransform hint = Place("First flight hint", flight, new Rect(30f, 749f, 480f, 46f));
            Paint(hint, _navy);
            TMP_Text prompt = Caption("Gesture instructions", hint, new Rect(11f, 0f, 458f, 46f),
                "Ведите пальцем, чтобы наклонить планер", 18f, _cream);
            prompt.alignment = TextAlignmentOptions.Center;
            _intro = hint.gameObject;
        }

        private void BuildFlightAlert(RectTransform flight)
        {
            RectTransform alert = Place("Stall warning", flight, new Rect(97f, 250f, 346f, 74f));
            Paint(alert, _coralDark);
            Plate("Alert mark", alert, new Rect(0f, 0f, 5f, 74f), _coral);
            _alert = Caption("Flight warning", alert, new Rect(13f, 3f, 320f, 37f), "СВАЛИВАНИЕ", 20f, _cream, true);
            _alert.alignment = TextAlignmentOptions.Center;
            TMP_Text recovery = Caption("Recovery procedure", alert, new Rect(13f, 41f, 320f, 24f),
                "Опустите нос · раскройте крылья", 16f, _cream);
            recovery.alignment = TextAlignmentOptions.Center;
            _alertPanel = alert.gameObject;
            _alertPanel.SetActive(false);
        }

        private void RenderFlight(RunFrame frame)
        {
            if (frame.Phase == RunPhase.Paused || frame.Phase == RunPhase.Crashed)
            {
                ShowLayer(_report);
                UpdateReport(frame);
                return;
            }

            ShowLayer(_flight);
            _reportedPhase = RunPhase.Flying;
            SetText(_distance, "{0} м", Mathf.Round(frame.Distance), ref _displayedDistance);
            SetText(_speed, "{0}", Mathf.Round(frame.Speed * 3.6f), ref _displayedSpeed);
            SetText(_altitude, "{0}", Mathf.Round(frame.Altitude), ref _displayedAltitude);
            SetText(_climb, "{0} м/с", Mathf.Round(frame.VerticalSpeed), ref _displayedClimb);
            SetCount(_runCoins, frame.RunCoins, ref _displayedRunCoins);
            SetCount(_gates, frame.Gates, ref _displayedGates);
            UpdateAttitude(frame.Bank);
            UpdateWings(frame.IsFolded);
            UpdateWarning(frame);
        }

        private void UpdateAttitude(float bank)
        {
            float angle = Mathf.Round(bank * Mathf.Rad2Deg);
            if (_displayedBank == angle)
            {
                return;
            }

            _displayedBank = angle;
            _attitude.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }

        private void UpdateWings(bool isFolded)
        {
            if (_isFoldShown == isFolded)
            {
                return;
            }

            _isFoldShown = isFolded;
            _targetWingFold = 0f;
            _wingPlate.color = _navy;
            _wingState.color = _mint;
            SetText(_wingState, "Крылья раскрыты");
            SetText(_wingAction, "Сложить");

            if (isFolded)
            {
                _targetWingFold = 1f;
                _wingPlate.color = _coralDark;
                _wingState.color = _cream;
                SetText(_wingState, "Крылья сложены");
                SetText(_wingAction, "Раскрыть");
            }
        }

        private void AnimateWingIcon()
        {
            if (_wingOpenIcon == null || _displayedWingFold == _targetWingFold)
            {
                return;
            }

            _displayedWingFold = Mathf.MoveTowards(_displayedWingFold, _targetWingFold, Time.unscaledDeltaTime * 6f);
            Color tint = Color.Lerp(_mint, _cream, _displayedWingFold);
            tint.a = 1f - _displayedWingFold;
            _wingOpenIcon.color = tint;
            tint.a = _displayedWingFold;
            _wingFoldedIcon.color = tint;
        }

        private void UpdateWarning(RunFrame frame)
        {
            bool isInDanger = frame.IsSpinning || frame.Stall01 > 0.24f;
            bool isHintVisible = frame.Distance < 115f && isInDanger == false;
            if (_intro.activeSelf != isHintVisible)
            {
                _intro.SetActive(isHintVisible);
            }

            if (_alertPanel.activeSelf != isInDanger)
            {
                _alertPanel.SetActive(isInDanger);
            }

            if (isInDanger == false)
            {
                return;
            }

            if (frame.IsSpinning)
            {
                SetText(_alert, "ШТОПОР");
                return;
            }

            SetText(_alert, "СВАЛИВАНИЕ");
        }
    }
}
