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
        private const float WingContactRadius = 0.32f;
        private const float ResultDelay = 1.08f;
        private const float CourierArrival = 0.93f;

        private readonly HangarProgress _progress;
        private readonly HangarStorage _storage;
        private readonly FleetProgress _fleet;
        private readonly FleetCatalogAsset _catalog;
        private readonly SceneFlightWipe _passage;
        private readonly EndlessView _view;
        private readonly FlightAudio _audio;
        private readonly GliderDisplay _glider;
        private readonly EndlessLandscape _landscape;
        private readonly FlightDeparture _departure;
        private readonly FlightChaseCamera _camera;
        private readonly FlightImpact _impact;
        private readonly ArcadeFlightMotor _motor;

        private EndlessRun _run;
        private RunPhase _phase;
        private float _elapsed;
        private GlideInput _flightInput;
        private float _resultDelay;
        private bool _isLoading;
        private bool _isWaitingForArrival;
        private bool _isCourierHeard;
        private SceneFlightWipe _arrival;

        public EndlessFlightPresenter(HangarProgress progress, HangarStorage storage, EndlessView view,
            FlightAudio audio, GliderDisplay glider, EndlessLandscape landscape,
            FlightChaseCamera camera, FlightImpact impact, FleetProgress fleet,
            FleetCatalogAsset catalog, SceneFlightWipe passage, ArcadeFlightMotor motor, FlightDeparture departure)
        {
            _progress = progress;
            _storage = storage;
            _view = view;
            _audio = audio;
            _glider = glider;
            _landscape = landscape;
            _departure = departure;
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
            _arrival = SceneFlightWipe.FindArrival();
            _isWaitingForArrival = _arrival != null;
            if (_isWaitingForArrival)
            {
                StartRun(_arrival.Route);
                _motor.SetSimulationEnabled(false);
                _arrival.WaitForReveal(_glider.gameObject);
            }
            else
            {
                StartRun();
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
                GlideInput next = ReadInput(keyboard);
                if (next.IsFolded != _flightInput.IsFolded)
                {
                    _audio.PlayWingLatch();
                }

                _flightInput = next;
            }

            if (_phase == RunPhase.Crashed)
            {
                _camera.Shake(seconds);
                _impact.Advance(seconds);
                _resultDelay -= seconds;
            }

            bool isFlying = _phase == RunPhase.Flying;
            _audio.SetFlight(_run.State, isFlying, seconds);
            if (_phase != RunPhase.Crashed || _resultDelay <= 0f)
            {
                _view.Render(_run.GetFrame(_phase, _flightInput.IsFolded));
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
            _run.RecordFlight(current);

            if (_motor.TryReadImpact(out Vector3 contact) ||
                TryHitAirframe(previous, current, start, end, out contact))
            {
                Crash(contact);
                return;
            }

            int coins = _landscape.Collect(start, end);
            _run.ReceivePickups(coins, seconds);
            if (coins > 0)
            {
                _audio.PlayPickups(coins, _run.PickupChain);
            }

            UpdateDispatch(previous, current, seconds, thermal);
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
                state.Pressure.Intensity, _glider.AirframeRadius, Time.unscaledDeltaTime);

            float blend = (float)((Time.timeAsDouble - Time.fixedTimeAsDouble) / Time.fixedDeltaTime);
            Pose pilot = new Pose(renderedBody.position, renderedBody.rotation);
            _landscape.DrawMail(Mathf.Clamp01(blend), pilot);
            ExpressChase chase = _run.Post.Chase;
            bool isChasing = chase.IsActive && chase.Age >= CourierArrival;
            bool isTracked = _landscape.TryReadTarget(isChasing, out Vector3 target);
            Vector3 viewport = default;
            if (isTracked)
            {
                viewport = _camera.Project(target);
                isTracked = isChasing || chase.IsDiverted ||
                    target.z > state.Position.Z && target.z < state.Position.Z + PostalFlight.EnvelopeLead;
            }

            Vector3 offset = target - renderedBody.position;
            _view.SetObjective(viewport, isTracked, offset);
        }

        public void Dispose()
        {
            _view.Requested -= OnRequested;
            _view.AudioSettingsChanged -= _audio.ApplySettings;
            _audio.SaveSettings();
        }

        private void UpdateDispatch(GlideState previous, GlideState current, float seconds, float thermal)
        {
            Vector3 start = ToUnity(previous.Position);
            Vector3 end = ToUnity(current.Position);
            if (_landscape.TryWarnFlock(current.Speed))
            {
                _audio.Post.Warn(_elapsed);
            }

            FlockPass pass = _landscape.CheckFlock(start, end, current.WingFold, _elapsed, current.Speed);
            if (pass != FlockPass.None)
            {
                _motor.ApplyContact(pass);
                _audio.PlayFlock(pass);
            }

            PostalFlight post = _run.Post;
            bool isCarrying = post.IsCarrying;
            _run.AdvanceRoute(LandscapeLayout.GetLiftIndex(end.z), thermal, pass, seconds);
            if (isCarrying && post.Chase.IsLost)
            {
                _audio.Post.Drop();
            }

            ExpressChase chase = post.Chase;
            if (_isCourierHeard == false && chase.Age >= CourierArrival && chase.IsActive &&
                chase.Position - end.z < 192f)
            {
                _isCourierHeard = true;
                _audio.Post.Approach(chase.Order.Courier, _elapsed);
            }

            GliderSweep pilot = _glider.ReadSweep(previous, current);
            if (_landscape.TryTouchLetter(pilot) && post.TryCollectEnvelope())
            {
                _isCourierHeard = false;
                _audio.Post.Take();
            }

            CourierContact contact = _landscape.UpdateCourier(post.Leg, post.Chase, pilot, _elapsed);
            bool isDelivered = contact != CourierContact.None && _run.TryHandoff(contact);
            if (isDelivered)
            {
                _audio.Post.Deliver(contact != CourierContact.Ring);
            }

            if (post.IsCheckpoint)
            {
                if (isDelivered == false)
                {
                    _audio.PlayStamp();
                }

                _storage.Save(_progress, _fleet);
            }
        }

        private void StartRun(RouteTicket ticket = default)
        {
            _phase = RunPhase.Flying;
            _audio.Post.Clear();
            _isCourierHeard = false;
            _elapsed = 0f;
            _flightInput = default;
            _resultDelay = 0f;

            Vector3 spawn = new(0f, LandscapeLayout.LaunchAltitude, 0f);
            FleetProgress selection = _fleet;
            if (ticket.IsDaily)
            {
                selection = new FleetProgress(new HangarProgress(), _catalog.CreateCatalog());
            }

            GlideTuning tuning = selection.ReadTuning();
            LandscapeLayout layout = _departure.CreateLayout(ticket);
            _run = new EndlessRun(_progress, _departure.Route);
            _landscape.Begin(layout, _run.Post.RouteBest);
            _impact.Clear();
            _glider.Apply(_catalog.ReadAssembly(selection), tuning, _progress);
            _motor.Begin(spawn, tuning);
            _run.RecordFlight(_motor.ReadState());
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

            Vector3 leftStart = _glider.ReadWingContact(previous, start, -1f);
            Vector3 leftEnd = _glider.ReadWingContact(current, end, -1f);
            if (_landscape.TryHit(leftStart, leftEnd, WingContactRadius, out impact))
            {
                return true;
            }

            Vector3 rightStart = _glider.ReadWingContact(previous, start, 1f);
            Vector3 rightEnd = _glider.ReadWingContact(current, end, 1f);
            return _landscape.TryHit(rightStart, rightEnd, WingContactRadius, out impact);
        }

        private void Crash(Vector3 location)
        {
            _phase = RunPhase.Crashed;
            _resultDelay = ResultDelay;
            _motor.SetSimulationEnabled(false);
            _run.Finish();
            _storage.Save(_progress, _fleet);

            GlideState state = _run.State;
            _impact.Burst(location, ToUnity(state.Velocity), _glider, _camera.transform);
            _glider.Hide();
            _landscape.ClearCargo();
            _view.BeginImpact();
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

                    case RunPhase.Journal:
                        OnRequested(new RunAction(RunCommand.CloseJournal));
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
            Vector2 touch = _view.ReadSteering(out bool isFolded);
            Vector2 keys = Vector2.zero;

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

            _audio.PlayControl(action.Command);

            switch (action.Command)
            {
                case RunCommand.Pause when _phase == RunPhase.Flying:
                    _phase = RunPhase.Paused;
                    _audio.StopPickups();
                    _motor.SetSimulationEnabled(false);
                    break;

                case RunCommand.Resume when _phase == RunPhase.Paused:
                    _phase = RunPhase.Flying;
                    _motor.SetSimulationEnabled(true);
                    break;

                case RunCommand.Restart when _phase == RunPhase.Crashed:
                    StartRun();
                    break;

                case RunCommand.Replay when _phase == RunPhase.Crashed:
                    StartRun(_departure.Route);
                    break;

                case RunCommand.OpenJournal when _phase == RunPhase.Paused:
                    _phase = RunPhase.Journal;
                    break;

                case RunCommand.TurnJournalPage when _phase == RunPhase.Journal:
                    _view.TurnJournalPage();
                    return;

                case RunCommand.CloseJournal when _phase == RunPhase.Journal:
                    _phase = RunPhase.Paused;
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

                case RunCommand.PreviewEffects when _phase == RunPhase.Settings:
                    _audio.PlayPickups(1, 1);
                    break;

                case RunCommand.CloseSettings when _phase == RunPhase.Settings:
                    _audio.SaveSettings();
                    _phase = RunPhase.Paused;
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

        private static Vector3 ToUnity(NumericsVector value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }
    }
}
