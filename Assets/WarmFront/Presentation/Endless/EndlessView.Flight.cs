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
        private const float ShowThermalAt = 0.12f;
        private const float HideThermalAt = 0.07f;
        private const float InstrumentWidth = 152f;
        private const float InstrumentHeight = 110f;

        private RunInputSurface _steering;
        private Image _wingOpenIcon;
        private Image _wingFoldedIcon;
        private Image _wingPlate;
        private FlightAttitudeGauge _attitude;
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
        private GameObject _thermal;
        private RunTapButton _recovery;
        private RunTapButton _screenRecovery;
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
            _screenRecovery = MakeButton("Tap to recover", flight, new Rect(0f, 0f, Width, Height),
                new RunAction(RunCommand.RecoverSpin), out _);
            _screenRecovery.gameObject.SetActive(false);

            Image surface = Plate("Flight steering", flight, new Rect(20f, 771f, 166f, 166f), Color.clear);
            surface.raycastTarget = true;
            surface.canvasRenderer.cullTransparentMesh = false;
            RectTransform stick = surface.rectTransform;
            Image dial = FleetPicture("Joystick bezel", stick, new Rect(0f, 0f, 166f, 166f), "PauseBezel");
            dial.color = new Color(0.9f, 1f, 1f, 0.83f);

            Plate("Pitch up mark", stick, new Rect(82f, 20f, 2f, 15f), _sky);
            Plate("Pitch down mark", stick, new Rect(82f, 131f, 2f, 15f), _sky);
            Plate("Roll left mark", stick, new Rect(20f, 82f, 15f, 2f), _sky);
            Plate("Roll right mark", stick, new Rect(131f, 82f, 15f, 2f), _sky);

            RectTransform grip = Rectangle("Joystick grip", stick);
            grip.sizeDelta = new Vector2(60f, 60f);
            FleetPicture("Grip bezel", grip, new Rect(0f, 0f, 60f, 60f), "PauseBezel");
            WingIcon("Grip flight mark", grip, new Rect(13f, 19f, 34f, 22f), _openWingSprite, _mint);

            _steering = surface.gameObject.AddComponent<RunInputSurface>();
            _steering.SetUp(stick, grip);
            _steering.Tapped += OnFlightSurfaceTapped;
        }

        private void BuildTelemetry(RectTransform flight)
        {
            RectTransform header = Place("Flight score", flight, new Rect(28f, 23f, 342f, 61f));
            _distance = Caption("Distance", header, new Rect(0f, 0f, 330f, 38f), "0 м", 30f, _airInk, true);
            FitCaption(_distance, 22f);
            Plate("Distance rule", header, new Rect(0f, 39f, 121f, 1.4f), _airInk);
            Caption("Distance label", header, new Rect(0f, 41f, 157f, 20f), "ДАЛЬНОСТЬ", 12f, _airInk);

            RectTransform cluster = Place("Joined instruments", flight,
                new Rect(24f, 99f, InstrumentWidth, InstrumentHeight * 2f));
            Paint(cluster, new Color32(17, 30, 32, 235));
            Plate("Instrument seam", cluster, new Rect(12f, InstrumentHeight, InstrumentWidth - 24f, 1f), _muted);
            RectTransform speed = Place("Velocity", cluster, new Rect(0f, 0f, InstrumentWidth, InstrumentHeight));
            RectTransform altitude = Place("Altitude", cluster,
                new Rect(0f, InstrumentHeight, InstrumentWidth, InstrumentHeight));
            _speedTape = BuildInstrumentScale(speed, 20f, _sky);
            _altitudeTape = BuildInstrumentScale(altitude, 20f, _amber);
            BuildInstrumentReadouts(speed, altitude);
            BuildHeading(flight);
            BuildThermalIndication(flight);
        }

        private void BuildInstrumentReadouts(RectTransform speed, RectTransform altitude)
        {
            Caption("Velocity label", speed, new Rect(58f, 11f, 90f, 18f), "СКОРОСТЬ", 12f, _sky);
            _speed = Caption("Velocity value", speed, new Rect(51f, 31f, 98f, 49f), "0", 40f, _cream, true);
            FitCaption(_speed, 25f);
            Caption("Velocity unit", speed, new Rect(58f, 79f, 88f, 22f), "КМ/Ч", 17f, _sky);

            Caption("Altitude label", altitude, new Rect(58f, 11f, 90f, 18f), "ВЫСОТА", 12f, _amber);
            _altitude = Caption("Altitude value", altitude, new Rect(54f, 31f, 94f, 34f), "0 м", 25f, _cream, true);
            FitCaption(_altitude, 17f);
            Plate("Climb rate mark", altitude, new Rect(58f, 77f, 15f, 1f), _line);
            _climb = Caption("Climb rate", altitude, new Rect(56f, 81f, 93f, 21f), "0 м/с", 16f, _line);
            FitCaption(_climb, 13f);
        }

        private FlightTape BuildInstrumentScale(RectTransform instrument, float step, Color accent)
        {
            Plate("Instrument edge", instrument, new Rect(0f, 0f, 2f, InstrumentHeight), accent);
            RectTransform window = Place("Scale window", instrument, new Rect(5f, 12f, 45f, 86f));
            window.gameObject.AddComponent<RectMask2D>();
            Plate("Scale rail", window, new Rect(36f, 0f, 1f, 86f), _muted);
            RectTransform scale = Place("Scale graduations", window, new Rect(0f, 0f, 45f, 86f));
            GameObject[] marks = new GameObject[7];
            TMP_Text[] numbers = new TMP_Text[marks.Length];
            for (int index = 0; index < marks.Length; index++)
            {
                float tick = 43f - (index - marks.Length / 2) * FlightTape.TickSpacing;
                RectTransform ruler = Place("Ruler tick", scale, new Rect(0f, tick, 36f, 12f));
                Plate("Gradation", ruler, new Rect(27f, 0f, 9f, 1f), accent);
                numbers[index] = Caption("Tick value", ruler, new Rect(0f, -8f, 24f, 16f), "0", 11f, _line);
                numbers[index].alignment = TextAlignmentOptions.MidlineRight;
                marks[index] = ruler.gameObject;
            }

            Plate("Fixed index", window, new Rect(37f, 42f, 8f, 2f), accent);
            return new FlightTape(scale, marks, numbers, step);
        }

        private void BuildHeading(RectTransform flight)
        {
            RectTransform heading = Place("Heading and attitude", flight, new Rect(177f, 721f, 186f, 105f));
            RectTransform window = Place("Attitude window", heading, new Rect(0f, 0f, 186f, 80f));
            window.gameObject.AddComponent<RectMask2D>();
            RectTransform ladder = Rectangle("Artificial horizon", window);
            ladder.sizeDelta = window.sizeDelta;
            _attitude = ladder.gameObject.AddComponent<FlightAttitudeGauge>();
            _attitude.raycastTarget = false;
            _attitude.SetUp(_cream, _airInk, _amber);

            _heading = Caption("Heading", heading, new Rect(0f, 78f, 186f, 27f), "С 000°", 19f, _cream, true);
            _heading.alignment = TextAlignmentOptions.Center;
            _heading.outlineColor = _airInk;
            _heading.outlineWidth = 0.26f;
        }

        private void BuildThermalIndication(RectTransform flight)
        {
            RectTransform indicator = Place("Thermal indication", flight, new Rect(182f, 166f, 220f, 32f));
            Paint(indicator, new Color32(17, 37, 39, 224));
            Plate("Thermal accent", indicator, new Rect(0f, 0f, 2f, 32f), _mint);
            Caption("Lift arrow", indicator, new Rect(14f, 1f, 18f, 30f), "↑", 20f, _mint);
            Caption("Lift status", indicator, new Rect(37f, 1f, 182f, 30f), "ВОСХОДЯЩИЙ ПОТОК", 15f, _mint);
            _thermal = indicator.gameObject;
            _thermal.SetActive(false);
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
        }

        private void BuildFlightAlert(RectTransform flight)
        {
            RectTransform alert = Place("Stall warning", flight, new Rect(100f, 345f, 340f, 78f));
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
            SetText(_altitude, "{0} м", Mathf.Round(frame.Altitude), ref _displayedAltitude);
            UpdateClimb(frame.VerticalSpeed);
            SetCount(_runCoins, frame.RunCoins, ref _displayedRunCoins);
            UpdateHeading(frame.Heading);
            _attitude.SetAttitude(frame.Bank, frame.Pitch);
            _speedTape.Render(speed);
            _altitudeTape.Render(frame.Altitude);
            UpdateWings(frame.IsFolded);
            UpdateThermalIndication(frame.Lift01);
            UpdateWarning(frame);
        }

        private void UpdateHeading(float heading)
        {
            int degrees = Mathf.RoundToInt(Mathf.Repeat(heading, 360f)) % 360;
            if (degrees != _displayedHeading)
            {
                _displayedHeading = degrees;
                string direction = _cardinal[Mathf.RoundToInt(degrees / 45f) % _cardinal.Length];
                _heading.text = $"{direction} {degrees:000}°";
            }
        }

        private void UpdateClimb(float verticalSpeed)
        {
            float rounded = Mathf.Round(verticalSpeed);
            if (rounded == _displayedClimb)
            {
                return;
            }

            _climb.color = _line;
            if (rounded > 0f)
            {
                _climb.color = _mint;
                SetText(_climb, "+{0} м/с", rounded, ref _displayedClimb);
                return;
            }

            if (rounded < 0f)
            {
                _climb.color = _amber;
            }

            SetText(_climb, "{0} м/с", rounded, ref _displayedClimb);
        }

        private void UpdateThermalIndication(float lift)
        {
            if (_thermal.activeSelf && lift < HideThermalAt)
            {
                _thermal.SetActive(false);
            }
            else if (_thermal.activeSelf == false && lift >= ShowThermalAt)
            {
                _thermal.SetActive(true);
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
            if (_screenRecovery.gameObject.activeSelf != _isRecoveryAvailable)
            {
                _screenRecovery.gameObject.SetActive(_isRecoveryAvailable);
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
