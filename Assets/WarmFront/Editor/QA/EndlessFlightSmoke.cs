using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WarmFront.Domain.Endless;
using WarmFront.Endless.Unity;
using WarmFront.EndlessWorld;
using WarmFront.Presentation.Endless;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace WarmFront.Editor.QA
{
    public class EndlessFlightSmoke
    {
        private const string Armed = "WarmFront.Endless.QA.Armed";
        private const string Output = "WarmFront.Endless.QA.Output";
        private const string MenuPath = "Assets/WarmFront/Scenes/MainMenu.unity";
        private const string ProfileKey = "warm-front.endless.hangar.v1";
        private const string BackupArmed = "WarmFront.Endless.QA.ProfileBackedUp";
        private const string BackupPresent = "WarmFront.Endless.QA.HadProfile";
        private const string BackupProfile = "WarmFront.Endless.QA.Profile";
        private const int Budget = 120;
        private const int Width = 720;
        private const int Height = 1280;

        private readonly string _output;
        private readonly double _deadline;

        private IEnumerator _sequence;
        private Keyboard _keyboard;
        private Touchscreen _touchscreen;
        private Vector2 _touchPosition;
        private int _touchId;
        private int _frame = -1;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private bool _wasRunningInBackground;
        private bool _isInputConfigured;

        public EndlessFlightSmoke(string output)
        {
            _output = output;
            _deadline = EditorApplication.timeSinceStartup + 100d;
        }

        public static void Run()
        {
            try
            {
                string output = Environment.GetEnvironmentVariable("WARM_FRONT_ENDLESS_CAPTURES");
                if (string.IsNullOrEmpty(output))
                {
                    output = "/tmp/warm-front-endless-qa/frames";
                }

                EditorSceneManager.OpenScene(MenuPath);
                SessionState.SetBool(BackupPresent, PlayerPrefs.HasKey(ProfileKey));
                SessionState.SetString(BackupProfile, PlayerPrefs.GetString(ProfileKey));
                SessionState.SetBool(BackupArmed, true);
                new HangarStorage().Save(new HangarProgress(Budget));
                SessionState.SetString(Output, output);
                SessionState.SetBool(Armed, true);
                Connect();
                EditorApplication.EnterPlaymode();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                RestoreProfile();
                EditorApplication.Exit(1);
            }
        }

        [InitializeOnLoadMethod]
        private static void Connect()
        {
            if (UnityEngine.Application.isBatchMode && SessionState.GetBool(Armed, false))
            {
                EndlessFlightSmoke smoke = new(SessionState.GetString(Output, ""));
                EditorApplication.update += smoke.OnUpdate;
            }
        }

        private void OnUpdate()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > _deadline)
                {
                    throw new TimeoutException("Timed out waiting for the playable flight scenario.");
                }

                if (EditorApplication.isPlaying == false || _frame == Time.frameCount)
                {
                    return;
                }

                _frame = Time.frameCount;
                if (_sequence == null)
                {
                    _sequence = Exercise();
                }

                if (_sequence.MoveNext() == false)
                {
                    Finish(0);
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish(1);
            }
        }

        private IEnumerator Exercise()
        {
            ConfigureBackgroundInput();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _touchscreen = InputSystem.AddDevice<Touchscreen>();
            Directory.CreateDirectory(_output);

            yield return null;
            while (FindActive("Take off") == null)
            {
                yield return null;
            }

            float started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.3f)
            {
                yield return null;
            }

            RequireActive("Paper gliders");
            Capture("01-menu");
            AudioSource soundtrack = RequireActive("Instrumental soundtrack").GetComponent<AudioSource>();
            AudioClip firstTrack = soundtrack.clip;
            Click("Next track");
            Require(firstTrack != null && soundtrack.clip != null && soundtrack.clip != firstTrack,
                "The menu soundtrack did not advance to its next clip.");
            Click("Open hangar");
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.3f)
            {
                yield return null;
            }

            RequireActive("Hangar");
            GliderDisplay hangarGlider = RequireGlider();
            Transform hangarWing = hangarGlider.transform.Find("Port Wing Hinge");
            Require(hangarWing != null, "The hangar glider has no wing hinge.");
            float initialSpan = hangarWing.localScale.x;
            Click("Buy Профиль");
            Click("Livery Коралл");
            Require(hangarWing.localScale.x > initialSpan, "The profile upgrade did not change wingspan.");
            Require(hangarGlider.Paint.name == "Endless Coral", "The purchased livery did not recolor the glider.");
            HangarProgress saved = new HangarStorage().Load();
            Require(saved.Coins == Budget - 65 && saved.Tuning.GlideLevel == 1 && saved.SelectedLivery == 1,
                "Hangar purchases did not persist the expected balance, upgrade and livery.");
            Capture("02-hangar");
            Click("Back to menu");
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.3f)
            {
                yield return null;
            }

            Click("Take off");
            while (SceneManager.GetActiveScene().name != EndlessSceneScope.FlightScene
                || FindActive("Flight steering") == null)
            {
                yield return null;
            }

            GliderDisplay glider = RequireGlider();
            Require(glider.Paint.name == "Endless Coral", "The flight scene did not load the equipped livery.");
            float spawnAltitude = glider.transform.position.y;
            float spawnDistance = glider.transform.position.z;
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.35f)
            {
                yield return null;
            }

            Require(glider.transform.position.z > spawnDistance + 3f, "The glider did not move after takeoff.");
            Capture("03-flight");
            yield return null;
            yield return null;

            RunInputSurface steering = RequireActive("Flight steering").GetComponent<RunInputSurface>();
            Vector2 origin = GetScreenCenter(steering.GetComponent<RectTransform>());
            ValidateTouchTarget(steering.gameObject, origin);
            SendTouch(TouchPhase.Began, origin);
            yield return null;
            yield return null;
            bool isDeviceRouting = _touchscreen.primaryTouch.press.isPressed;
            Vector2 dragPosition = origin + Vector2.right * Mathf.Min(130f, Screen.width * 0.20f);
            if (isDeviceRouting)
            {
                SendTouch(TouchPhase.Moved, dragPosition);
            }
            else
            {
                SendTouchState(TouchPhase.Began, origin);
                yield return null;
                yield return null;
                SendTouchState(TouchPhase.Moved, dragPosition);
            }

            yield return null;
            yield return null;
            bool isPointerDispatch = steering.Steering.x <= 0.3f;
            PointerEventData pointer = new(EventSystem.current)
            {
                pointerId = _touchId + 100,
                position = origin,
                pressPosition = origin,
                button = PointerEventData.InputButton.Left
            };

            if (isPointerDispatch)
            {
                Debug.LogWarning("Batch mode dropped virtual touch routing. Testing through Unity UI pointer events.");
                steering.Clear();
                ExecuteEvents.Execute(steering.gameObject, pointer, ExecuteEvents.pointerDownHandler);
                pointer.position = dragPosition;
                ExecuteEvents.Execute(steering.gameObject, pointer, ExecuteEvents.dragHandler);
            }
            else if (isDeviceRouting)
            {
                Debug.Log("Virtual touchscreen events reached the game through the Input System UI module.");
            }
            else
            {
                Debug.Log("Virtual touchscreen state reached the game through the Input System UI module.");
            }

            Require(steering.Steering.x > 0.3f, $"Touch drag did not steer: {steering.Steering}.");

            Vector3 positionBeforeTurn = glider.transform.position;
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.52f)
            {
                yield return null;
            }

            Require(glider.transform.position.x > positionBeforeTurn.x + 0.3f, "Touch input did not turn the glider.");
            if (isDeviceRouting)
            {
                SendTouch(TouchPhase.Ended, dragPosition);
            }
            else
            {
                SendTouchState(TouchPhase.Ended, dragPosition);
            }

            if (isPointerDispatch)
            {
                ExecuteEvents.Execute(steering.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            }

            yield return null;
            yield return null;
            Require(steering.Steering == Vector2.zero, "Touch release did not reset steering.");

            Click("Toggle wings");
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.42f)
            {
                yield return null;
            }

            Transform wing = glider.transform.Find("Port Wing Hinge");
            Require(wing != null, "The port wing hinge is missing.");
            Require(Mathf.Abs(Mathf.DeltaAngle(0f, wing.localEulerAngles.y)) > 35f,
                "The fold control did not animate the wing.");
            TMP_Text wingLabel = RequireActive("Wing configuration").GetComponent<TMP_Text>();
            Require(wingLabel.text.Contains("сложены"), "The HUD did not report the folded wings.");
            Capture("04-folded");

            SendKeys(Key.Escape);
            yield return null;
            yield return null;
            SendKeys();
            yield return null;
            yield return null;
            RequireActive("Resume flight");
            Vector3 pausedPosition = glider.transform.position;
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.3f)
            {
                yield return null;
            }

            Require(Vector3.Distance(pausedPosition, glider.transform.position) < 0.02f,
                "Pause did not stop movement.");
            Capture("05-paused");
            Click("Resume flight");
            yield return null;
            yield return null;
            RequireActive("Flight steering");

            SendKeys(Key.S);
            started = Time.unscaledTime;
            while (glider.gameObject.activeSelf && Time.unscaledTime < started + 12f)
            {
                yield return null;
            }

            Require(glider.gameObject.activeSelf == false, "The dive did not produce a crash.");
            ParticleSystem sparks = RequireActive("Scattered sparks").GetComponent<ParticleSystem>();
            Require(sparks.particleCount > 0, "The crash did not emit impact particles.");
            Capture("06-impact");
            while (FindActive("Restart flight") == null && Time.unscaledTime < started + 13.5f)
            {
                yield return null;
            }

            SendKeys();
            RequireActive("Restart flight");
            Require(glider.gameObject.activeSelf == false, "Crash did not hide the intact glider.");
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.25f)
            {
                yield return null;
            }

            Capture("07-result");
            Click("Restart flight");
            yield return null;
            yield return null;

            glider = RequireGlider();
            RequireActive("Flight steering");
            Require(Mathf.Abs(glider.transform.position.y - spawnAltitude) < 4f, "Retry did not reset altitude.");
            Require(glider.transform.position.z < 15f, "Retry did not reset forward progress.");
            SendKeys(Key.Escape);
            yield return null;
            yield return null;
            SendKeys();
            yield return null;
            yield return null;
            CaptureBiomes(glider);
            ValidateFaultPass();
            Click("Return to main menu");
            while (SceneManager.GetActiveScene().name != EndlessSceneScope.MenuScene
                || FindActive("Take off") == null)
            {
                yield return null;
            }

            Debug.Log("WARM_FRONT_ENDLESS_SMOKE_PASS menu, audio, purchases, touch, flight, fold, pause, crash, " +
                "retry, biomes, fault pass and return.");
        }

        private void Capture(string name)
        {
            Camera camera = Camera.main;
            Require(camera != null, "The current scene has no main camera.");
            GameObject canvasObject = RequireActive("Mobile interface");
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            RenderTexture target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            Texture2D image = new(Width, Height, TextureFormat.RGB24, false);
            float previousDistance = canvas.planeDistance;
            float previousAspect = camera.aspect;
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)Width / Height;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 0.15f;
                Canvas.ForceUpdateCanvases();

                RenderPipeline.StandardRequest request = new() { destination = target };
                Require(RenderPipeline.SupportsRenderRequest(camera, request),
                    "URP capture requires a graphics device.");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                ValidatePixels(image, name);
                File.WriteAllBytes(Path.Combine(_output, name + ".png"), image.EncodeToPNG());
                Debug.Log("Captured " + name + " at 720x1280.");
            }
            finally
            {
                canvas.worldCamera = null;
                canvas.planeDistance = previousDistance;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                camera.targetTexture = previousTarget;
                camera.aspect = previousAspect;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
                Canvas.ForceUpdateCanvases();
            }
        }

        private void CaptureBiomes(GliderDisplay glider)
        {
            GameObject report = RequireActive("Flight report");
            EndlessLandscape landscape = Object.FindAnyObjectByType<EndlessLandscape>();
            Require(landscape != null, "The flight scene has no procedural landscape.");
            Camera camera = Camera.main;
            Require(camera != null, "The flight scene has no camera.");

            Transform craft = glider.transform;
            Vector3 position = craft.position;
            Quaternion attitude = craft.rotation;
            Vector3 cameraPosition = camera.transform.position;
            Quaternion cameraPose = camera.transform.rotation;
            report.SetActive(false);

            try
            {
                CaptureBiome("08-fields", 1050f, landscape, craft, camera);
                CaptureBiome("09-ocean", 1960f, landscape, craft, camera);
            }
            finally
            {
                craft.SetPositionAndRotation(position, attitude);
                camera.transform.SetPositionAndRotation(cameraPosition, cameraPose);
                landscape.Advance(position, 0f);
                report.SetActive(true);
            }
        }

        private void CaptureBiome(string name, float distance, EndlessLandscape landscape, Transform craft,
            Camera camera)
        {
            Vector3 location = new(0f, 115f, distance);
            landscape.Advance(location, 7f);
            Vector3 forward = Vector3.forward;
            if (landscape.TryReadGuide(location, forward, out Vector3 guide))
            {
                location.x = guide.x - 12f;
                location.y = guide.y + 16f;
                forward = (guide - location).normalized;
            }

            craft.SetPositionAndRotation(location, Quaternion.LookRotation(forward, Vector3.up));
            camera.transform.position = location - forward * 23f + Vector3.up * 5.1f;
            Vector3 target = location + forward * 36f + Vector3.up * 4f;
            camera.transform.rotation = Quaternion.LookRotation(target - camera.transform.position, Vector3.up);
            Capture(name);
        }

        private void ConfigureBackgroundInput()
        {
            _previousEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            _previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            _wasRunningInBackground = UnityEngine.Application.runInBackground;
            UnityEngine.Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _isInputConfigured = true;
        }

        private void ValidateTouchTarget(GameObject target, Vector2 origin)
        {
            EventSystem events = EventSystem.current;
            Require(events != null && events.currentInputModule is InputSystemUIInputModule,
                "The Input System UI module is not active.");
            InputSystemUIInputModule module = (InputSystemUIInputModule)events.currentInputModule;
            Require(module.point.action.enabled && module.leftClick.action.enabled,
                "The Input System UI module pointer actions are disabled.");

            PointerEventData pointer = new(events) { position = origin };
            List<RaycastResult> hits = new();
            events.RaycastAll(pointer, hits);
            string hitName = "(none)";
            if (hits.Count > 0)
            {
                hitName = hits[0].gameObject.name;
            }

            Debug.Log($"Touch probe: screen {Screen.width}x{Screen.height}, origin {origin}, " +
                $"first hit {hitName}, device enabled {_touchscreen.enabled}, focus {events.isFocused}.");
            Require(hits.Count > 0 && hits[0].gameObject == target,
                "The touch origin did not hit the steering surface.");
        }

        private void SendTouch(TouchPhase phase, Vector2 position)
        {
            if (phase == TouchPhase.Began)
            {
                _touchId++;
            }

            Vector2 delta = position - _touchPosition;
            _touchPosition = position;
            InputSystem.QueueStateEvent(_touchscreen, new TouchState
            {
                touchId = _touchId,
                phase = phase,
                position = position,
                delta = delta,
                pressure = 1f
            });
        }

        private void SendTouchState(TouchPhase phase, Vector2 position)
        {
            TouchState state = new()
            {
                touchId = _touchId,
                phase = phase,
                position = position,
                delta = position - _touchPosition,
                pressure = 1f
            };

            _touchPosition = position;
            InputState.Change(_touchscreen.touches[0], state, InputUpdateType.Dynamic);
        }

        private void SendKeys(params Key[] keys)
        {
            _keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
        }

        private void Finish(int code)
        {
            EditorApplication.update -= OnUpdate;
            RestoreProfile();

            if (_touchscreen != null && _touchscreen.added)
            {
                InputSystem.RemoveDevice(_touchscreen);
            }

            if (_keyboard != null && _keyboard.added)
            {
                InputSystem.RemoveDevice(_keyboard);
            }

            if (_isInputConfigured)
            {
                InputSystem.settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
                InputSystem.settings.backgroundBehavior = _previousBackgroundBehavior;
                UnityEngine.Application.runInBackground = _wasRunningInBackground;
            }

            SessionState.EraseBool(Armed);
            SessionState.EraseString(Output);
            EditorApplication.Exit(code);
        }

        private static void RestoreProfile()
        {
            if (SessionState.GetBool(BackupArmed, false) == false)
            {
                return;
            }

            if (SessionState.GetBool(BackupPresent, false))
            {
                PlayerPrefs.SetString(ProfileKey, SessionState.GetString(BackupProfile, ""));
            }
            else
            {
                PlayerPrefs.DeleteKey(ProfileKey);
            }

            PlayerPrefs.Save();
            SessionState.EraseBool(BackupArmed);
            SessionState.EraseBool(BackupPresent);
            SessionState.EraseString(BackupProfile);
        }

        private static void ValidateFaultPass()
        {
            const int CanyonChunk = 0;
            const int Seed = 80719;
            EndlessLandscape landscape = Object.FindAnyObjectByType<EndlessLandscape>();
            Require(landscape != null, "The flight scene has no procedural landscape.");
            LandscapeLayout layout = new(Seed);
            Vector3 pass = layout.GetFaultPass(CanyonChunk);
            landscape.Begin(Seed);

            Require(HasFaultCollision(landscape, pass, 0f) == false, "The generated fault center is obstructed.");
            Require(HasFaultCollision(landscape, pass, -2.2f) == false, "The folded port wing cannot clear the fault.");
            Require(HasFaultCollision(landscape, pass, 2.2f) == false, "The folded starboard wing cannot clear the fault.");
            Require(HasFaultCollision(landscape, pass, -5.9f), "The extended port wing did not hit the fault wall.");
            Require(HasFaultCollision(landscape, pass, 5.9f), "The extended starboard wing did not hit the fault wall.");
            Debug.Log("Fault pass verified: folded wing paths clear and both extended wing paths collide.");
        }

        private static bool HasFaultCollision(EndlessLandscape landscape, Vector3 pass, float wingOffset)
        {
            const float Radius = 1.15f;
            Vector3 axis = pass + Vector3.right * wingOffset;
            return landscape.TryHit(axis - Vector3.forward * 18f, axis + Vector3.forward * 18f, Radius, out _);
        }

        private static GameObject FindActive(string name)
        {
            return GameObject.Find(name);
        }

        private static GameObject RequireActive(string name)
        {
            GameObject target = FindActive(name);
            Require(target != null, "Expected an active UI object named " + name + ".");
            return target;
        }

        private static GliderDisplay RequireGlider()
        {
            GliderDisplay glider = Object.FindAnyObjectByType<GliderDisplay>();
            Require(glider != null && glider.isActiveAndEnabled, "Expected an active glider display.");
            return glider;
        }

        private static Vector2 GetScreenCenter(RectTransform rectangle)
        {
            return RectTransformUtility.WorldToScreenPoint(null, rectangle.TransformPoint(rectangle.rect.center));
        }

        private static void Click(string name)
        {
            GameObject target = RequireActive(name);
            RectTransform rect = target.GetComponent<RectTransform>();
            PointerEventData pointer = new(EventSystem.current)
            {
                position = GetScreenCenter(rect),
                button = PointerEventData.InputButton.Left
            };

            bool isHandled = ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerClickHandler);
            Require(isHandled, "Could not click " + name + ".");
        }

        private static void ValidatePixels(Texture2D image, string name)
        {
            Color32[] pixels = image.GetPixels32();
            int visible = 0;
            int missingShader = 0;
            foreach (Color32 pixel in pixels)
            {
                if (pixel.r > 15 || pixel.g > 15 || pixel.b > 15)
                {
                    visible++;
                }

                if (pixel.r > 175 && pixel.b > 175 && pixel.g < 30)
                {
                    missingShader++;
                }
            }

            Require(visible > pixels.Length / 500, "Empty frame " + name + ".");
            Require(missingShader < pixels.Length / 200, "Missing shader in frame " + name + ".");
        }

        private static void Require(bool isTrue, string message)
        {
            if (isTrue == false)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
