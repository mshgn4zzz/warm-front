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
    public class EndlessFlightPresenter : IStartable, ITickable, IDisposable
    {
        private const float StepSeconds = 1f / 100f;
        private const float HitRadius = 1.15f;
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

        private EndlessRun _run;
        private RunPhase _phase;
        private float _elapsed;
        private float _pendingSeconds;
        private float _resultDelay;
        private bool _isTouchFolded;
        private bool _isLoading;
        private SceneFlightWipe _arrival;

        public EndlessFlightPresenter(HangarProgress progress, HangarStorage storage, EndlessView view,
            FlightAudio audio, GliderDisplay glider, EndlessLandscape landscape,
            FlightChaseCamera camera, FlightImpact impact, FleetProgress fleet,
            FleetCatalogAsset catalog, SceneFlightWipe passage)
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
        }

        public void Start()
        {
            _view.Requested += OnRequested;
            _view.AudioSettingsChanged += _audio.ApplySettings;
            _audio.Play();
            StartRun();
            _arrival = SceneFlightWipe.HideUntilArrival(_glider.gameObject);
        }

        public void Tick()
        {
            if (_arrival != null)
            {
                return;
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
                Advance(ReadInput(keyboard), seconds);
            }

            if (_phase == RunPhase.Crashed)
            {
                _camera.Shake(seconds);
                _impact.Advance(seconds);
                _resultDelay -= seconds;
            }

            bool isFlying = _phase == RunPhase.Flying;
            _audio.SetFlight(_run.State.Speed, _run.State.Stall01, isFlying, seconds);
            if (_phase != RunPhase.Crashed || _resultDelay <= 0f)
            {
                _view.Render(_run.GetFrame(_phase));
            }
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
            _pendingSeconds = 0f;
            _resultDelay = 0f;

            Vector3 spawn = new(0f, StartingAltitude, 0f);
            GlideTuning tuning = _fleet.ReadTuning();
            _run = new EndlessRun(_progress, ToNumerics(spawn), tuning);
            _landscape.Begin(UnityEngine.Random.Range(0, int.MaxValue));
            _landscape.Advance(spawn, 0f);
            _impact.Clear();
            _glider.Apply(_catalog.ReadAssembly(_fleet), tuning);
            _glider.Restore(_run.State);
            _camera.ResetTo(spawn, Vector3.forward, _glider.AirframeRadius);
            _view.Render(_run.GetFrame(_phase));
        }

        private void Advance(GlideInput input, float seconds)
        {
            _pendingSeconds += seconds;
            Vector3 previous = ToUnity(_run.State.Position);
            _landscape.Advance(previous, _elapsed);

            while (_pendingSeconds >= StepSeconds)
            {
                _pendingSeconds -= StepSeconds;
                _elapsed += StepSeconds;
                GlideState lastState = _run.State;
                _run.Advance(input, ToNumerics(_landscape.ReadWind(previous)),
                    _landscape.ReadLift(previous), StepSeconds);

                Vector3 location = ToUnity(_run.State.Position);
                if (TryHitAirframe(lastState, _run.State, previous, location, out Vector3 impact))
                {
                    Crash(impact);
                    return;
                }

                int coins = _landscape.Collect(previous, location);
                _run.ReceivePickups(coins);
                _audio.PlayPickups(coins);
                previous = location;
            }

            GlideState state = _run.State;
            Vector3 forward = ToUnity(state.Forward);
            _glider.Pose(state);
            _camera.Follow(previous, forward, ToUnity(state.Velocity), state.Bank, state.Speed,
                _glider.AirframeRadius, seconds);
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

            if (keyboard.rKey.wasPressedThisFrame && _phase == RunPhase.Flying)
            {
                OnRequested(new RunAction(RunCommand.RecoverSpin));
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
                Mathf.Clamp(keys.y - touch.y, -1f, 1f), isFolded);
        }

        private void OnRequested(RunAction action)
        {
            if (_isLoading)
            {
                return;
            }

            switch (action.Command)
            {
                case RunCommand.Pause when _phase == RunPhase.Flying:
                    _phase = RunPhase.Paused;
                    break;

                case RunCommand.Resume when _phase == RunPhase.Paused:
                    _phase = RunPhase.Flying;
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

                case RunCommand.RecoverSpin when _phase == RunPhase.Flying:
                    if (_run.TryRecover())
                    {
                        _isTouchFolded = false;
                    }

                    break;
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

        private static NumericsVector ToNumerics(Vector3 value)
        {
            return new NumericsVector(value.x, value.y, value.z);
        }

        private static Vector3 ToUnity(NumericsVector value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }
    }
}
