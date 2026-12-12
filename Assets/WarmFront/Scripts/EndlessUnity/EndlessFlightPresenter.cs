using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;
using WarmFront.Application.Endless;
using WarmFront.Domain.Endless;
using WarmFront.EndlessWorld;
using WarmFront.Presentation.Endless;
using NumericsVector = System.Numerics.Vector3;

namespace WarmFront.Endless.Unity
{
    public class EndlessFlightPresenter : IStartable, ITickable, IFixedTickable, ILateTickable, IDisposable
    {
        private const float HitRadius = 0.79f;
        private const float WingTipRadius = 0.62f;
        private const float ResultDelay = 0.90f;
        private const float StartingAltitude = 108f;

        private readonly HangarProgress _progress;
        private readonly HangarStorage _storage;
        private readonly FleetProgress _fleet;
        private readonly FleetCatalogAsset _catalog;
        private readonly SceneFlightWipe _passage;
        private readonly EndlessView _view;
        private readonly FlightAudio _audio;
        private readonly GliderDisplay _glider;
        private readonly EndlessLandscape _landscape;
        private readonly FlightChaseCamera _camera;
        private readonly FlightImpact _impact;
        private readonly ArcadeFlightMotor _motor;

        private EndlessRun _run;
        private RunPhase _phase;
        private float _elapsed;
        private GlideInput _flightInput;
        private float _resultDelay;
        private bool _isTouchFolded;
        private bool _isLoading;
        private bool _isWaitingForArrival;
        private SceneFlightWipe _arrival;

        public EndlessFlightPresenter(HangarProgress progress, HangarStorage storage, EndlessView view,
            FlightAudio audio, GliderDisplay glider, EndlessLandscape landscape,
            FlightChaseCamera camera, FlightImpact impact, FleetProgress fleet,
            FleetCatalogAsset catalog, SceneFlightWipe passage, ArcadeFlightMotor motor)
        {
            _progress = progress;
            _storage = storage;
            _view = view;
            _audio = audio;
            _glider = glider;
            _landscape = landscape;
            _camera = camera;
            _impact = impact;
            _fleet = fleet;
            _catalog = catalog;
            _passage = passage;
            _motor = motor;
        }

        public void Start()
        {
            _view.Requested += OnRequested;
            _view.AudioSettingsChanged += _audio.ApplySettings;
            _audio.Play();
            StartRun();
            _arrival = SceneFlightWipe.HideUntilArrival(_glider.gameObject);
            _isWaitingForArrival = _arrival != null;
            if (_isWaitingForArrival)
            {
                _motor.SetSimulationEnabled(false);
            }
        }

        public void Tick()
        {
            if (_isWaitingForArrival)
            {
                if (_arrival != null)
                {
                    return;
                }

                _isWaitingForArrival = false;
                _motor.SetSimulationEnabled(true);
            }

            Keyboard keyboard = Keyboard.current;
            HandleKeyboard(keyboard);
            if (_isLoading)
            {
                return;
            }

            float seconds = Mathf.Min(Time.unscaledDeltaTime, 0.10f);
            if (_phase == RunPhase.Flying)
            {
                _flightInput = ReadInput(keyboard);
            }

            if (_phase == RunPhase.Crashed)
            {
                _camera.Shake(seconds);
                _impact.Advance(seconds);
                _resultDelay -= seconds;
            }

            bool isFlying = _phase == RunPhase.Flying;
            _audio.SetFlight(_run.State.Speed, isFlying, seconds);
            if (_phase != RunPhase.Crashed || _resultDelay <= 0f)
            {
                _view.Render(_run.GetFrame(_phase));
            }
        }

        public void FixedTick()
        {
            if (_phase != RunPhase.Flying || _isWaitingForArrival || _isLoading)
            {
                return;
            }

            GlideState previous = _run.State;
            GlideState current = _motor.ReadState();
            Vector3 start = ToUnity(previous.Position);
            Vector3 end = ToUnity(current.Position);
            float seconds = Time.fixedDeltaTime;
            _elapsed += seconds;
            _landscape.Advance(end, _elapsed);
            float thermal = _landscape.ReadThermalStrength(end);
            _run.RecordFlight(current, thermal, ReadRegion(end.z));

            if (_motor.TryReadImpact(out Vector3 contact) ||
                TryHitAirframe(previous, current, start, end, out contact))
            {
                Crash(contact);
                return;
            }

            int coins = _landscape.Collect(start, end);
            _run.ReceivePickups(coins, seconds);
            _audio.PlayPickups(coins);
            _motor.Step(_flightInput, _landscape.ReadWind(end), LandscapeAir.ReadLift(thermal), _run.Boost, seconds);
        }

        public void LateTick()
        {
            if (_phase != RunPhase.Flying || _isWaitingForArrival || _isLoading)
            {
                return;
            }

            GlideState state = _run.State;
            Transform renderedBody = _motor.transform;
            _glider.PoseWings(state);
            _camera.Follow(renderedBody.position, renderedBody.forward, ToUnity(state.Velocity), state.Bank,
                state.Speed, _glider.AirframeRadius, Time.unscaledDeltaTime);
        }

        public void Dispose()
        {
            _view.Requested -= OnRequested;
            _view.AudioSettingsChanged -= _audio.ApplySettings;
            _audio.SaveSettings();
        }

        private void StartRun()
        {
            _phase = RunPhase.Flying;
            _isTouchFolded = false;
            _elapsed = 0f;
            _flightInput = default;
            _resultDelay = 0f;

            Vector3 spawn = new(0f, StartingAltitude, 0f);
            GlideTuning tuning = _fleet.ReadTuning();
            _run = new EndlessRun(_progress);
            _landscape.Begin(UnityEngine.Random.Range(0, int.MaxValue));
            _impact.Clear();
            _glider.Apply(_catalog.ReadAssembly(_fleet), tuning);
            _motor.Begin(spawn, tuning);
            _run.RecordFlight(_motor.ReadState(), _landscape.ReadThermalStrength(spawn), ReadRegion(spawn.z));
            _glider.Restore(_run.State);
            _camera.ResetTo(spawn, Vector3.forward, _glider.AirframeRadius);
            _view.Render(_run.GetFrame(_phase));
        }

        private bool TryHitAirframe(GlideState previous, GlideState current, Vector3 start, Vector3 end,
            out Vector3 impact)
        {
            if (_landscape.TryHit(start, end, HitRadius, out impact))
            {
                return true;
            }

            if (_landscape.TryHit(start, end, _glider.AirframeRadius, out _) == false)
            {
                return false;
            }

            Vector3 leftStart = _glider.ReadWingTip(previous, start, -1f);
            Vector3 leftEnd = _glider.ReadWingTip(current, end, -1f);
            if (_landscape.TryHit(leftStart, leftEnd, WingTipRadius, out impact))
            {
                return true;
            }

            Vector3 rightStart = _glider.ReadWingTip(previous, start, 1f);
            Vector3 rightEnd = _glider.ReadWingTip(current, end, 1f);
            return _landscape.TryHit(rightStart, rightEnd, WingTipRadius, out impact);
        }

        private void Crash(Vector3 location)
        {
            _phase = RunPhase.Crashed;
            _resultDelay = ResultDelay;
            _motor.SetSimulationEnabled(false);
            _run.Finish();
            _storage.Save(_progress, _fleet);

            GlideState state = _run.State;
            _glider.Hide();
            _impact.Burst(location, ToUnity(state.Velocity), _glider.Paint);
            _camera.StartImpact();
            _audio.PlayImpact();
        }

        private void HandleKeyboard(Keyboard keyboard)
        {
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                switch (_phase)
                {
                    case RunPhase.Flying:
                        OnRequested(new RunAction(RunCommand.Pause));
                        break;

                    case RunPhase.Paused:
                        OnRequested(new RunAction(RunCommand.Resume));
                        break;

                    case RunPhase.Settings:
                        OnRequested(new RunAction(RunCommand.CloseSettings));
                        break;

                    case RunPhase.Crashed:
                        OnRequested(new RunAction(RunCommand.Menu));
                        break;
                }
            }

            if (keyboard.rKey.wasPressedThisFrame && _phase == RunPhase.Crashed && _resultDelay <= 0f)
            {
                OnRequested(new RunAction(RunCommand.Restart));
            }
        }

        private GlideInput ReadInput(Keyboard keyboard)
        {
            Vector2 touch = _view.ReadSteering();
            Vector2 keys = Vector2.zero;
            bool isFolded = _isTouchFolded;

            if (keyboard != null)
            {
                keys.x = ReadAxis(keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed,
                    keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed);
                keys.y = ReadAxis(keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed,
                    keyboard.downArrowKey.isPressed || keyboard.sKey.isPressed);
                isFolded |= keyboard.spaceKey.isPressed;
            }

            return new GlideInput(Mathf.Clamp(touch.x + keys.x, -1f, 1f),
                Mathf.Clamp(touch.y + keys.y, -1f, 1f), isFolded);
        }

        private void OnRequested(RunAction action)
        {
            if (_isLoading || _isWaitingForArrival)
            {
                return;
            }

            switch (action.Command)
            {
                case RunCommand.Pause when _phase == RunPhase.Flying:
                    _phase = RunPhase.Paused;
                    _flightInput = default;
                    _motor.SetSimulationEnabled(false);
                    break;

                case RunCommand.Resume when _phase == RunPhase.Paused:
                    _phase = RunPhase.Flying;
                    _motor.SetSimulationEnabled(true);
                    break;

                case RunCommand.ToggleWings when _phase == RunPhase.Flying:
                    _isTouchFolded = _isTouchFolded == false;
                    break;

                case RunCommand.Restart when _phase == RunPhase.Crashed:
                    StartRun();
                    break;

                case RunCommand.Menu:
                    _isLoading = _passage.TryTravelTo(EndlessSceneScope.MenuScene, _audio.Settings.Effects);
                    if (_isLoading)
                    {
                        _motor.SetSimulationEnabled(false);
                        _glider.Hide();
                        _run.Finish();
                        _storage.Save(_progress, _fleet);
                    }

                    break;

                case RunCommand.OpenSettings when _phase == RunPhase.Paused:
                    _phase = RunPhase.Settings;
                    _view.Render(_run.GetFrame(_phase));
                    _view.RenderAudioSettings(_audio.Settings);
                    break;

                case RunCommand.CloseSettings when _phase == RunPhase.Settings:
                    _audio.SaveSettings();
                    _phase = RunPhase.Paused;
                    break;
            }
        }

        private static string ReadRegion(float distance)
        {
            switch (LandscapeLayout.GetBiome(LandscapeLayout.GetChunk(distance)))
            {
                case FlightBiome.Fields:
                    return "ДАЛЬНОСТЬ  /  ВЕТРЯНЫЕ ПОЛЯ";

                case FlightBiome.Ocean:
                    return "ДАЛЬНОСТЬ  /  ОКЕАН";

                case FlightBiome.Glacier:
                    return "ДАЛЬНОСТЬ  /  ЛЕДНИК";

                case FlightBiome.Mesa:
                    return "ДАЛЬНОСТЬ  /  ПЕСКИ";

                case FlightBiome.Harbor:
                    return "ДАЛЬНОСТЬ  /  ГАВАНЬ";

                default:
                    return "ДАЛЬНОСТЬ  /  КАНЬОН";
            }
        }

        private static float ReadAxis(bool isNegative, bool isPositive)
        {
            if (isNegative == isPositive)
            {
                return 0f;
            }

            if (isPositive)
            {
                return 1f;
            }

            return -1f;
        }

        private static Vector3 ToUnity(NumericsVector value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }
    }
}
