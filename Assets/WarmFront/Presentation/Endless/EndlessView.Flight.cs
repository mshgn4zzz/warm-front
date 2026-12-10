using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const float SpeedDialLimit = 280f;
        private const float AltitudeDialLimit = 500f;
        private const float DialSweep = 130f;

        private RunInputSurface _steering;
        private Image _wingOpenIcon;
        private Image _wingFoldedIcon;
        private Image _wingPlate;
        private RectTransform _attitude;
        private RectTransform _speedNeedle;
        private RectTransform _altitudeNeedle;
        private RectTransform _guide;
        private RectTransform _guidePointer;
        private TMP_Text _wingAction;
        private TMP_Text _wingState;
        private TMP_Text _distance;
        private TMP_Text _runCoins;
        private TMP_Text _gates;
        private TMP_Text _heading;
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
        private float _displayedBank = float.NaN;
        private float _displayedWingFold;
        private float _targetWingFold;
        private float _speedAngle;
        private float _altitudeAngle;
        private int _displayedRunCoins = -1;
        private int _displayedGates = -1;
        private int _displayedHeading = -1;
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
            RectTransform header = Place("Flight score", flight, new Rect(28f, 23f, 342f, 76f));
            _distance = Caption("Distance", header, new Rect(0f, 0f, 330f, 51f), "0 м", 41f, _airInk, true);
            FitCaption(_distance, 25f);
            Plate("Distance rule", header, new Rect(0f, 54f, 137f, 1.4f), _airInk);
            Caption("Distance label", header, new Rect(0f, 57f, 177f, 19f), "ДАЛЬНОСТЬ", 12f, _airInk);

            RectTransform cluster = Place("Joined instruments", flight, new Rect(22f, 108f, 239f, 126f));
            FleetPicture("Instrument case", cluster, new Rect(0f, 0f, 239f, 126f), "InstrumentCluster");
            _speedNeedle = BuildInstrument(cluster, "Velocity", 62f, "СКОРОСТЬ", "КМ/Ч", _sky, out _speed);
            _altitudeNeedle = BuildInstrument(cluster, "Altitude", 177f, "ВЫСОТА", "М", _amber, out _altitude);

            RectTransform heading = Place("Heading and attitude", flight, new Rect(295f, 120f, 151f, 101f));
            _attitude = Rectangle("Bank horizon", heading);
            _attitude.anchoredPosition = new Vector2(0f, 36f);
            _attitude.sizeDelta = new Vector2(141f, 39f);
            FleetPicture("Bank marks", _attitude, new Rect(0f, 0f, 141f, 39f), "BankArc");
            _heading = Caption("Heading", heading, new Rect(0f, 39f, 151f, 27f), "С 000°", 19f, _airInk, true);
            _heading.alignment = TextAlignmentOptions.Center;
            _climb = Caption("Climb rate", heading, new Rect(0f, 65f, 151f, 25f), "0 м/с", 16f, _airInk);
            _climb.alignment = TextAlignmentOptions.Center;

            FleetPicture("Gate mark", flight, new Rect(354f, 37f, 25f, 25f), "FlightGate");
            _gates = Caption("Кольца", flight, new Rect(388f, 30f, 63f, 41f), "0", 25f, _airInk, true);
            FitCaption(_gates, 13f);
        }

        private RectTransform BuildInstrument(
            RectTransform cluster, string name, float x, string title, string unit, Color accent, out TMP_Text value)
        {
            RectTransform instrument = Place(name, cluster, new Rect(x - 53f, 9f, 106f, 106f));
            TMP_Text label = Caption(name + " label", instrument, new Rect(5f, 27f, 96f, 15f), title, 10.5f, accent);
            label.alignment = TextAlignmentOptions.Center;
            value = Caption(name + " value", instrument, new Rect(9f, 40f, 88f, 35f), "0", 28f, _cream, true);
            value.alignment = TextAlignmentOptions.Center;
            FitCaption(value, 16f);
            TMP_Text units = Caption(name + " unit", instrument, new Rect(5f, 80f, 96f, 16f), unit, 10.5f, accent);
            units.alignment = TextAlignmentOptions.Center;

            RectTransform needle = Place(name + " pointer", instrument, new Rect(53f, 53f, 0f, 0f));
            Plate("Pointer", needle, new Rect(-1.6f, -49f, 3.2f, 15f), accent);
            needle.localRotation = Quaternion.Euler(0f, 0f, DialSweep);
            return needle;
        }

        private void BuildFlightControls(RectTransform flight)
        {
            MakeButton("Pause flight", flight, new Rect(440f, 20f, 76f, 76f), new RunAction(RunCommand.Pause),
                out RectTransform pause);
            FleetPicture("Pause bezel", pause, new Rect(0f, 0f, 76f, 76f), "PauseBezel");
            Plate("Pause left", pause, new Rect(30f, 26f, 5f, 20f), _cream);
            Plate("Pause right", pause, new Rect(41f, 26f, 5f, 20f), _cream);

            FleetPicture("Coin instrument", flight, new Rect(22f, 867f, 145f, 65f), "CoinCounter");
            FleetPicture("Coin stamp", flight, new Rect(36f, 882f, 32f, 32f), "FlightCoin");
            _runCoins = Caption("Монеты", flight, new Rect(78f, 884f, 76f, 35f), "0", 25f, _cream, true);
            FitCaption(_runCoins, 12f);

            MakeButton("Toggle wings", flight, new Rect(320f, 839f, 194f, 90f),
                new RunAction(RunCommand.ToggleWings), out RectTransform wingButton);
            _wingPlate = FleetPicture("Wing switch plate", wingButton, new Rect(0f, 0f, 194f, 90f), "WingSwitch");
            _wingOpenIcon = WingIcon("Open wing", wingButton, new Rect(17f, 29f, 48f, 33f), _openWingSprite, _mint);
            _wingFoldedIcon = WingIcon("Folded wing", wingButton, new Rect(17f, 29f, 48f, 33f), _foldedWingSprite,
                new Color(1f, 1f, 1f, 0f));
            _wingState = Caption("Wing configuration", wingButton, new Rect(74f, 26f, 107f, 18f), "КРЫЛЬЯ", 11f, _mint);
            _wingAction = Caption("Wing switch action", wingButton, new Rect(74f, 43f, 106f, 25f),
                "Сложить", 21f, _cream);
            FitCaption(_wingAction, 16f);

            RectTransform hint = Place("First flight hint", flight, new Rect(115f, 767f, 310f, 48f));
            Plate("Instruction rule", hint, new Rect(90f, 0f, 130f, 1.4f), _sky);
            TMP_Text prompt = Caption("Gesture instructions", hint, new Rect(0f, 4f, 310f, 43f),
                "Потяните, чтобы повернуть", 19f, _cream);
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.outlineColor = _airInk;
            prompt.outlineWidth = 0.24f;
            _intro = hint.gameObject;
        }

        private void BuildFlightAlert(RectTransform flight)
        {
            RectTransform alert = Place("Stall warning", flight, new Rect(100f, 258f, 340f, 78f));
            Paint(alert, _airInk);
            Plate("Alert mark", alert, new Rect(0f, 0f, 340f, 3f), _coral);
            _alert = Caption("Flight warning", alert, new Rect(10f, 6f, 320f, 36f), "СВАЛИВАНИЕ", 20f, _cream, true);
            _alert.alignment = TextAlignmentOptions.Center;
            TMP_Text recovery = Caption("Recovery procedure", alert, new Rect(10f, 43f, 320f, 22f),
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
            float speed = frame.Speed * 3.6f;
            SetText(_distance, "{0} м", Mathf.Round(frame.Distance), ref _displayedDistance);
            SetText(_speed, "{0}", Mathf.Round(speed), ref _displayedSpeed);
            SetText(_altitude, "{0}", Mathf.Round(frame.Altitude), ref _displayedAltitude);
            SetText(_climb, "{0} м/с", Mathf.Round(frame.VerticalSpeed), ref _displayedClimb);
            SetCount(_runCoins, frame.RunCoins, ref _displayedRunCoins);
            SetCount(_gates, frame.Gates, ref _displayedGates);
            UpdateHeading(frame.Heading, frame.Bank);
            UpdateNeedle(_speedNeedle, speed, SpeedDialLimit, ref _speedAngle);
            UpdateNeedle(_altitudeNeedle, frame.Altitude, AltitudeDialLimit, ref _altitudeAngle);
            UpdateWings(frame.IsFolded);
            UpdateWarning(frame);
        }

        private void UpdateHeading(float heading, float bank)
        {
            int degrees = Mathf.RoundToInt(Mathf.Repeat(heading, 360f)) % 360;
            if (degrees != _displayedHeading)
            {
                _displayedHeading = degrees;
                string direction = _cardinal[Mathf.RoundToInt(degrees / 45f) % _cardinal.Length];
                _heading.text = $"{direction} {degrees:000}°";
            }

            float angle = Mathf.Clamp(Mathf.Round(bank * Mathf.Rad2Deg) * 0.34f, -23f, 23f);
            if (_displayedBank != angle)
            {
                _displayedBank = angle;
                _attitude.localRotation = Quaternion.Euler(0f, 0f, -angle);
            }
        }

        private static void UpdateNeedle(RectTransform needle, float value, float limit, ref float current)
        {
            float target = Mathf.Lerp(DialSweep, -DialSweep, Mathf.Clamp01(value / limit));
            current = Mathf.MoveTowards(current, target, 390f * Time.unscaledDeltaTime);
            needle.localRotation = Quaternion.Euler(0f, 0f, current);
        }

        private void UpdateWings(bool isFolded)
        {
            if (_isFoldShown == isFolded)
            {
                return;
            }

            _isFoldShown = isFolded;
            _targetWingFold = 0f;
            _wingPlate.color = Color.white;
            _wingState.color = _mint;
            SetText(_wingAction, "Сложить");

            if (isFolded)
            {
                _targetWingFold = 1f;
                _wingPlate.color = new Color32(232, 150, 128, 255);
                _wingState.color = _amber;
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
