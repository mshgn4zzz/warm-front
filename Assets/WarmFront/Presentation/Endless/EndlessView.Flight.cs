using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const float EarlyStallWarning = 0.24f;
        private const float RecoverableStall = 0.42f;

        private RunInputSurface _steering;
        private Image _wingOpenIcon;
        private Image _wingFoldedIcon;
        private Image _wingPlate;
        private RectTransform _attitude;
        private FlightTape _speedTape;
        private FlightTape _altitudeTape;
        private TMP_Text _wingAction;
        private TMP_Text _wingState;
        private TMP_Text _distance;
        private TMP_Text _runCoins;
        private TMP_Text _heading;
        private TMP_Text _speed;
        private TMP_Text _altitude;
        private TMP_Text _climb;
        private TMP_Text _alert;
        private GameObject _alertPanel;
        private RunTapButton _recovery;
        private GameObject _intro;
        private TMP_Text _reportTitle;
        private TMP_Text _reportOutcome;
        private TMP_Text _reportDistance;
        private TMP_Text _reportCoins;
        private TMP_Text _reportRecord;
        private GameObject _resume;
        private GameObject _pauseSettings;
        private GameObject _restart;
        private float _displayedDistance = -1f;
        private float _displayedSpeed = -1f;
        private float _displayedAltitude = float.NaN;
        private float _displayedClimb = float.NaN;
        private float _displayedBank = float.NaN;
        private float _displayedWingFold;
        private float _targetWingFold;
        private int _displayedRunCoins = -1;
        private int _displayedHeading = -1;
        private RunPhase _reportedPhase = RunPhase.Flying;
        private bool _isFoldShown;
        private bool _isRecoveryAvailable;

        private void BuildFlight()
        {
            _flight = MakeLayer("Flight HUD");
            RectTransform flight = (RectTransform)_flight.transform;
            BuildTouchSurface(flight);
            BuildTelemetry(flight);
            BuildFlightControls(flight);
            BuildFlightAlert(flight);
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
            _steering.Tapped += OnFlightSurfaceTapped;
        }

        private void BuildTelemetry(RectTransform flight)
        {
            RectTransform header = Place("Flight score", flight, new Rect(28f, 23f, 342f, 76f));
            _distance = Caption("Distance", header, new Rect(0f, 0f, 330f, 51f), "0 м", 41f, _airInk, true);
            FitCaption(_distance, 25f);
            Plate("Distance rule", header, new Rect(0f, 54f, 137f, 1.4f), _airInk);
            Caption("Distance label", header, new Rect(0f, 57f, 177f, 19f), "ДАЛЬНОСТЬ", 12f, _airInk);

            RectTransform cluster = Place("Joined instruments", flight, new Rect(24f, 108f, 114f, 270f));
            Paint(cluster, _airInk);
            Plate("Instrument left ribs", cluster, new Rect(0f, 0f, 2f, 270f),
                new Color32(60, 101, 105, 255));
            _speedTape = BuildInstrument(cluster, "Velocity", 0f, "СКОРОСТЬ", "КМ/Ч", 20f, _sky, out _speed);
            Plate("Instrument seam", cluster, new Rect(8f, 134f, 98f, 1f), _muted);
            _altitudeTape = BuildInstrument(cluster, "Altitude", 136f, "ВЫСОТА", "М", 20f, _amber, out _altitude);

            RectTransform heading = Place("Heading and attitude", flight, new Rect(194f, 743f, 152f, 87f));
            _attitude = Rectangle("Bank horizon", heading);
            _attitude.anchoredPosition = new Vector2(0f, 23f);
            _attitude.sizeDelta = new Vector2(141f, 39f);
            FleetPicture("Bank marks", _attitude, new Rect(0f, 0f, 141f, 39f), "BankArc");
            _heading = Caption("Heading", heading, new Rect(0f, 34f, 152f, 27f), "С 000°", 19f, _cream, true);
            _heading.alignment = TextAlignmentOptions.Center;
            _heading.outlineColor = _airInk;
            _heading.outlineWidth = 0.26f;
            _climb = Caption("Climb rate", heading, new Rect(0f, 61f, 152f, 25f), "0 м/с", 16f, _cream);
            _climb.alignment = TextAlignmentOptions.Center;
            _climb.outlineColor = _airInk;
            _climb.outlineWidth = 0.26f;
        }

        private FlightTape BuildInstrument(RectTransform cluster, string name, float top, string title,
            string unit, float step, Color accent, out TMP_Text value)
        {
            RectTransform instrument = Place(name, cluster, new Rect(0f, top, 114f, 134f));
            Caption(name + " label", instrument, new Rect(9f, 5f, 100f, 20f), title, 13f, accent);
            RectTransform window = Place(name + " scale", instrument, new Rect(6f, 24f, 100f, 86f));
            window.gameObject.AddComponent<RectMask2D>();
            Plate("Scale rail", window, new Rect(40f, 0f, 1f, 86f), _muted);
            RectTransform scale = Place("Scale graduations", window, new Rect(0f, 0f, 100f, 86f));
            GameObject[] marks = new GameObject[7];
            TMP_Text[] numbers = new TMP_Text[marks.Length];
            for (int index = 0; index < marks.Length; index++)
            {
                float tick = 43f - (index - marks.Length / 2) * FlightTape.TickSpacing;
                RectTransform ruler = Place("Ruler tick", scale, new Rect(0f, tick, 43f, 12f));
                Plate("Gradation", ruler, new Rect(28f, 0f, 12f, 1f), accent);
                numbers[index] = Caption("Tick value", ruler, new Rect(0f, -8f, 25f, 16f),
                    "0", 10f, _line);
                numbers[index].alignment = TextAlignmentOptions.MidlineRight;
                marks[index] = ruler.gameObject;
            }

            Plate("Fixed index", window, new Rect(41f, 42f, 8f, 2f), accent);
            Plate("Reading plate", window, new Rect(47f, 29f, 53f, 27f),
                new Color32(32, 59, 64, 255));
            value = Caption(name + " value", window, new Rect(48f, 27f, 52f, 30f),
                "0", 22f, _cream, true);
            value.alignment = TextAlignmentOptions.Center;
            FitCaption(value, 13f);
            Caption(name + " unit", instrument, new Rect(9f, 109f, 90f, 19f), unit, 12f, accent);
            return new FlightTape(scale, marks, numbers, step);
        }

        private void BuildFlightControls(RectTransform flight)
        {
            MakeButton("Pause flight", flight, new Rect(440f, 20f, 76f, 76f), new RunAction(RunCommand.Pause),
                out RectTransform pause);
            FleetPicture("Pause bezel", pause, new Rect(0f, 0f, 76f, 76f), "PauseBezel");
            Plate("Pause left", pause, new Rect(30f, 26f, 5f, 20f), _cream);
            Plate("Pause right", pause, new Rect(41f, 26f, 5f, 20f), _cream);

            FleetPicture("Coin instrument", flight, new Rect(399f, 101f, 108f, 51f), "CoinCounter");
            FleetPicture("Coin stamp", flight, new Rect(411f, 113f, 24f, 24f), "FlightCoin");
            _runCoins = Caption("Монеты", flight, new Rect(441f, 111f, 58f, 30f), "0", 21f, _cream, true);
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

            RectTransform hint = Place("First flight hint", flight, new Rect(115f, 688f, 310f, 38f));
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
            _recovery = MakeButton("Recover spin", alert, new Rect(13f, 44f, 314f, 28f),
                new RunAction(RunCommand.RecoverSpin), out RectTransform recoveryButton);
            TMP_Text recovery = Caption("Recovery procedure", recoveryButton, new Rect(0f, 0f, 314f, 27f),
                "ВЫХОД · КАСАНИЕ / R", 16f, _amber);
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
            UpdateHeading(frame.Heading, frame.Bank);
            _speedTape.Render(speed);
            _altitudeTape.Render(frame.Altitude);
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

        private void OnFlightSurfaceTapped()
        {
            if (_isRecoveryAvailable && _visibleLayer == _flight)
            {
                NotifyRequested(new RunAction(RunCommand.RecoverSpin));
            }
        }

        private void UpdateWarning(RunFrame frame)
        {
            _isRecoveryAvailable = (frame.IsSpinning || frame.Stall01 >= RecoverableStall) &&
                frame.IsRecovering == false;
            bool isInDanger = frame.IsSpinning || frame.Stall01 > EarlyStallWarning || frame.IsRecovering;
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

            _recovery.gameObject.SetActive(_isRecoveryAvailable);
            if (frame.IsRecovering)
            {
                SetText(_alert, "ВЫВОД ИЗ ШТОПОРА");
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
