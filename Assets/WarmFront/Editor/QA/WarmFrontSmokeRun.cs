using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using VContainer;
using WarmFront.Application;
using WarmFront.Infrastructure;
using EngineApplication = UnityEngine.Application;
using Object = UnityEngine.Object;

namespace WarmFront.Editor.QA
{
    public partial class WarmFrontSmokeRun
    {
        private const float SimulationRate = 60f;
        private const float MaximumRunSeconds = 120f;
        private const int TimeoutSeconds = 160;

        private readonly string _captureDirectory;
        private readonly List<string> _errors = new();
        private readonly Stack<IEnumerator> _steps = new();
        private readonly DateTime _deadline = DateTime.UtcNow.AddSeconds(TimeoutSeconds);
        private readonly Dictionary<string, float?> _savedRecords = new();

        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private int _lastFrame = -1;

        public WarmFrontSmokeRun(string captureDirectory)
        {
            _captureDirectory = captureDirectory;
        }

        public void Start()
        {
            EditorApplication.update += OnUpdate;
            EngineApplication.logMessageReceived += OnLogReceived;
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int frame = 0; frame < count; frame++)
            {
                yield return null;
            }
        }

        private static void Ensure(bool isSatisfied, string message)
        {
            if (isSatisfied == false)
            {
                throw new InvalidOperationException(message);
            }
        }

        private void OnUpdate()
        {
            try
            {
                Ensure(DateTime.UtcNow < _deadline, "Timed out waiting for the flight scenario.");
                if (EditorApplication.isPlaying == false || Time.frameCount == _lastFrame)
                {
                    return;
                }

                _lastFrame = Time.frameCount;
                if (_keyboard == null)
                {
                    Time.captureDeltaTime = 1f / SimulationRate;
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode =
                        InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    _keyboard = InputSystem.AddDevice<Keyboard>();
                    _gamepad = InputSystem.AddDevice<Gamepad>();
                    _steps.Push(Exercise());
                }

                if (AdvanceSteps() == false)
                {
                    Ensure(_errors.Count == 0, "Unity logged flight errors:\n" + string.Join("\n", _errors));
                    Finish(0);
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish(1);
            }
        }

        private void OnLogReceived(string message, string stack, LogType type)
        {
            bool isSearchIndex = stack.Contains("UnityEditor.Search.SearchDatabase", StringComparison.Ordinal);
            if (isSearchIndex == false && (type == LogType.Error || type == LogType.Assert || type == LogType.Exception))
            {
                _errors.Add(message);
            }
        }

        private bool AdvanceSteps()
        {
            while (_steps.Count > 0)
            {
                IEnumerator step = _steps.Peek();
                if (step.MoveNext() == false)
                {
                    _steps.Pop();
                    continue;
                }

                if (step.Current is IEnumerator child)
                {
                    _steps.Push(child);
                    continue;
                }

                return true;
            }

            return false;
        }

        private IEnumerator Exercise()
        {
            yield return WaitFrames(72);
            Ensure(GraphicsSettings.currentRenderPipeline != null, "Warm Front needs an active render pipeline.");
            Camera camera = Camera.main;
            Ensure(camera != null, "Missing flight camera.");
            FlightSceneScope scope = Object.FindAnyObjectByType<FlightSceneScope>();
            Ensure(scope != null && scope.Container != null, "The flight composition root is unavailable.");
            FlightSession run = scope.Container.Resolve<FlightSession>();
            CourseDefinition[] courses = scope.Container.Resolve<CourseDefinition[]>();
            Ensure(courses.Length == 3, "The scene must provide a tutorial and two race courses.");
            foreach (CourseDefinition course in courses)
            {
                string key = "WarmFront.RaceBest." + course.Id;
                float? saved = null;
                if (PlayerPrefs.HasKey(key))
                {
                    saved = PlayerPrefs.GetFloat(key);
                }

                _savedRecords.Add(key, saved);
            }

            Capture(camera, "01-course-menu");
            yield return Press(Key.Enter);
            yield return WaitFrames(16);
            Ensure(run.Phase == FlightPhase.Racing && run.State.Position.Z > 1f, "Enter did not launch the glider.");
            float startingAltitude = run.State.Position.Y;
            SetKeys(Key.W, Key.Space);
            yield return WaitFrames(26);
            SetKeys();
            Ensure(run.State.IsFolded && run.State.Speed > 34f, "The dive and fold did not increase speed.");
            Ensure(run.State.Position.Y < startingAltitude, "The dive did not trade height for speed.");
            Capture(camera, "02-folded-dive");
            yield return Press(Key.Escape);
            float pausedAt = run.Seconds;
            yield return WaitFrames(34);
            Ensure(run.Phase == FlightPhase.Paused && run.Seconds == pausedAt, "Pause must freeze the course clock.");
            yield return Press(Key.Escape);
            Ensure(run.Phase == FlightPhase.Racing, "Escape did not resume.");
            yield return Press(Key.R);
            Ensure(run.GatesPassed == 0 && run.Seconds < 0.3f, "Restart left course progress behind.");

            IRaceObstacles obstacles = scope.Container.Resolve<IRaceObstacles>();
            System.Numerics.Vector3 slitEntry = new(5f, 27f, 405f);
            System.Numerics.Vector3 slitExit = new(5f, 27f, 455f);
            Ensure(obstacles.IsBlocked(slitEntry, slitExit, 0f), "Open wings fit the tutorial shortcut.");
            Ensure(obstacles.IsBlocked(slitEntry, slitExit, 1f) == false, "Folded wings do not fit the shortcut.");
            yield return FlyCourse(run, courses[0], camera);
            yield return Press(Key.R);
            yield return FlyCourse(run, courses[0], camera, true);
            yield return Press(Key.Digit2);
            yield return WaitFrames(42);
            Ensure(run.CourseIndex == 1, "The second course could not be selected.");
            Capture(camera, "03-coral-menu");
            yield return Press(Key.Enter);
            yield return FlyCourse(run, courses[1], camera);
            yield return Press(Key.Digit3);
            yield return WaitFrames(42);
            Ensure(run.CourseIndex == 2, "The final course could not be selected.");
            Capture(camera, "05-white-ledge-menu");
            yield return Press(Key.Enter);
            yield return FlyCourse(run, courses[2], camera);
            yield return WaitFrames(72);
            Capture(camera, "07-final-record");
            Debug.Log("Warm Front smoke passed all three courses, controls, pause and race records.");
        }

        private IEnumerator Press(Key key)
        {
            SetKeys(key);
            yield return null;
            SetKeys();
            yield return null;
        }

        private void SetKeys(params Key[] keys)
        {
            _keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
        }

        private void Capture(Camera camera, string name)
        {
            if (string.IsNullOrEmpty(_captureDirectory))
            {
                return;
            }

            Directory.CreateDirectory(_captureDirectory);
            WarmFrontSmokeCapture.Write(camera, Path.Combine(_captureDirectory, name + ".png"));
        }

        private void Finish(int exitCode)
        {
            EditorApplication.update -= OnUpdate;
            EngineApplication.logMessageReceived -= OnLogReceived;
            foreach (KeyValuePair<string, float?> record in _savedRecords)
            {
                if (record.Value.HasValue)
                {
                    PlayerPrefs.SetFloat(record.Key, record.Value.Value);
                }
                else
                {
                    PlayerPrefs.DeleteKey(record.Key);
                }
            }

            PlayerPrefs.Save();
            SessionState.EraseBool(WarmFrontSmoke.ArmedSessionKey);
            SessionState.EraseString(WarmFrontSmoke.CaptureSessionKey);
            EditorApplication.Exit(exitCode);
        }
    }
}
