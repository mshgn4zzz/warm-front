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
using UnityEngine.UI;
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
        private const string CatalogPath = "Assets/WarmFront/Art/Fleet/Glider Catalog.asset";
        private const string PassageName = "Scene transition playback";
        private const string MobileRenderFlag = "WARM_FRONT_MOBILE_URP";
        private const string MobileRenderAsset = "Assets/Settings/Mobile_RPAsset.asset";
        private const string ProfileKey = "warm-front.endless.hangar.v1";
        private const string BackupArmed = "WarmFront.Endless.QA.ProfileBackedUp";
        private const string BackupPresent = "WarmFront.Endless.QA.HadProfile";
        private const string BackupProfile = "WarmFront.Endless.QA.Profile";
        private const string MusicKey = "warm-front.audio.music";
        private const string EffectsKey = "warm-front.audio.effects";
        private const string BackupMusic = "WarmFront.Endless.QA.OriginalMusic";
        private const string BackupEffects = "WarmFront.Endless.QA.OriginalEffects";
        private const int Budget = 350;
        private const int PurchasedAssemblyPrice = 80 + 35 + 65 + 55;
        private const float FoldThreshold = 35f;
        private const float MusicLevel = 0.34f;
        private const float EffectsLevel = 0.61f;
        private const float SliderTolerance = 0.02f;
        private const int Width = 720;
        private const int Height = 1280;

        private readonly string _output;
        private readonly double _deadline;
        private readonly Stack<IEnumerator> _steps = new();

        private Keyboard _keyboard;
        private Touchscreen _touchscreen;
        private Vector2 _touchPosition;
        private int _touchId;
        private int _frame = -1;
        private RenderPipelineAsset _previousRenderPipeline;
        private bool _isPipelineOverridden;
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
                SessionState.SetFloat(BackupMusic, PlayerPrefs.GetFloat(MusicKey, -1f));
                SessionState.SetFloat(BackupEffects, PlayerPrefs.GetFloat(EffectsKey, -1f));
                SessionState.SetBool(BackupArmed, true);
                const int MintIndex = 2;
                const int MintMask = 1 << MintIndex;
                PlayerPrefs.SetString(ProfileKey,
                    $"{{\"Coins\":{Budget},\"Liveries\":{MintMask},\"Selected\":{MintIndex}}}");
                PlayerPrefs.Save();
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
                if (_steps.Count == 0)
                {
                    _steps.Push(Exercise());
                }

                while (_steps.Count > 0)
                {
                    IEnumerator active = _steps.Peek();
                    if (active.MoveNext() == false)
                    {
                        _steps.Pop();
                        continue;
                    }

                    if (active.Current is IEnumerator nested)
                    {
                        _steps.Push(nested);
                        continue;
                    }

                    return;
                }

                Finish(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish(1);
            }
        }

        private IEnumerator Exercise()
        {
            ConfigureRenderProfile();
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
            GameObject soundtrack = RequireActive("Continuous instrumental soundtrack");
            AudioSource[] playlist = soundtrack.GetComponents<AudioSource>();
            Require(playlist.Length == 2 && playlist[0].clip != null, "The continuous soundtrack did not start.");
            Require(FindActive("Next track") == null, "The manual soundtrack control is still visible.");
            Click("Main menu settings");
            yield return Wait(0.23f);
            DragSlider("Music volume", MusicLevel);
            DragSlider("Effects volume", EffectsLevel);
            ValidateSoundSettings();
            Capture("01-settings");
            Click("Close settings");
            yield return Wait(0.23f);
            yield return ObserveCrossfade(playlist);
            Click("Open hangar");
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.3f)
            {
                yield return null;
            }

            FleetCatalogAsset catalog = AssetDatabase.LoadAssetAtPath<FleetCatalogAsset>(CatalogPath);
            Require(catalog != null, "The fleet catalog did not load from the authored asset.");
            yield return ExerciseHangar(catalog);
            Click("Back to menu");
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.3f)
            {
                yield return null;
            }

            Click("Take off");
            yield return ObservePassage(EndlessSceneScope.FlightScene, "03-transition");

            GliderDisplay glider = RequireGlider();
            ValidateAssembly(catalog, glider);
            ValidateFlightHud();
            yield return null;
            yield return null;
            Rigidbody body = glider.GetComponentInParent<Rigidbody>();
            Require(body != null && body.isKinematic == false && body.useGravity,
                "Takeoff did not activate a dynamic Rigidbody with gravity.");
            Require(RequireActive("Continuous instrumental soundtrack") == soundtrack,
                "The soundtrack restarted during the scene change.");
            ValidateSoundSettings();
            GameObject token = RequireActive("Flight token");
            MeshFilter coinMesh = token.GetComponent<MeshFilter>();
            Require(coinMesh != null && coinMesh.sharedMesh.bounds.size.z > 0.1f, "The flight coin has no thickness.");
            Quaternion tokenAngle = token.transform.rotation;
            float spawnAltitude = glider.transform.position.y;
            float spawnDistance = glider.transform.position.z;
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.35f)
            {
                yield return null;
            }

            Require(glider.transform.position.z > spawnDistance + 3f, "The glider did not move after takeoff.");
            Require(body.linearVelocity.magnitude > 25f, "The Rigidbody has no flight velocity.");
            Require(Quaternion.Angle(tokenAngle, token.transform.rotation) > 4f, "The flight coin did not spin.");
            Capture("04-flight");

            float thermalLimit = Time.unscaledTime + 1.2f;
            while (FindActive("Thermal indication") == null && Time.unscaledTime < thermalLimit)
            {
                yield return null;
            }

            RequireActive("Thermal indication");
            EndlessLandscape landscape = RequireActive("Procedural landscape").GetComponent<EndlessLandscape>();
            Require(landscape.ReadThermalStrength(body.position) > 0.07f,
                "The thermal annunciator disagrees with the lift under the aircraft.");
            Capture("04-thermal");

            RunInputSurface steering = RequireActive("Flight steering").GetComponent<RunInputSurface>();
            RectTransform stickVisuals = steering.transform.Find("Joystick visuals") as RectTransform;
            Require(stickVisuals != null, "The floating stick visuals are missing.");
            CanvasGroup stickFade = stickVisuals.GetComponent<CanvasGroup>();
            RectTransform grip = stickVisuals.Find("Joystick grip") as RectTransform;
            Require(grip != null && stickFade != null && stickVisuals.gameObject.activeSelf == false,
                "The floating stick did not start hidden with its grip and fade.");
            Vector2 origin = GetScreenCenter(steering.GetComponent<RectTransform>()) +
                new Vector2(-Screen.height * 0.13f, -Screen.height * 0.28f);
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
            Require(grip.anchoredPosition.x > 10f, "The joystick grip did not follow the drag.");

            Vector3 positionBeforeTurn = glider.transform.position;
            float courseBeforeTurn = ReadCourse(body.rotation * Vector3.forward);
            yield return Wait(0.20f);
            float initialTurn = Mathf.DeltaAngle(courseBeforeTurn, ReadCourse(body.rotation * Vector3.forward));
            yield return Wait(0.66f);

            Require(Vector2.Distance(GetScreenCenter(stickVisuals), origin) < 3f,
                "The stick did not appear at the off-center touch location.");
            Require(stickFade.alpha > 0.15f && stickFade.alpha < 0.85f,
                "The held stick did not fade to its translucent state.");
            Require(glider.transform.position.x > positionBeforeTurn.x + 0.3f, "Touch input did not turn the glider.");
            float turn = Mathf.DeltaAngle(courseBeforeTurn, ReadCourse(body.rotation * Vector3.forward));
            Require(Mathf.Abs(initialTurn) < 9f && turn > 12f && turn < 31f,
                $"The steering response was outside the expected range: {initialTurn:F1}, {turn:F1} degrees.");
            Debug.Log($"Right stick heading change: {initialTurn:F1} degrees at 0.20 s, {turn:F1} at 0.86 s.");
            Capture("04-stick");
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

            Transform wing = FindDescendant(glider.transform, "Port Wing Hinge");
            Require(wing != null, "The port wing hinge is missing.");
            float openAngle = wing.localEulerAngles.y;
            Click("Toggle wings");
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.42f)
            {
                yield return null;
            }

            Require(Mathf.Abs(Mathf.DeltaAngle(openAngle, wing.localEulerAngles.y)) > FoldThreshold,
                "The fold control did not animate the installed wing.");
            Require(grip.anchoredPosition == Vector2.zero, "The joystick grip did not ease back to neutral.");
            Require(stickVisuals.gameObject.activeSelf == false, "The released stick did not fade out.");
            TMP_Text wingLabel = RequireActive("Wing switch action").GetComponent<TMP_Text>();
            Require(wingLabel.text == "Раскрыть", "The HUD did not present the unfold action.");
            Capture("05-folded");

            Click("Pause flight");
            yield return null;
            RequireActive("Resume flight");
            Require(body.isKinematic, "Pausing did not suspend the Rigidbody.");
            Vector3 pausedPosition = glider.transform.position;
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.3f)
            {
                yield return null;
            }

            Require(Vector3.Distance(pausedPosition, glider.transform.position) < 0.02f,
                "Pause did not stop movement.");
            Capture("06-paused");
            Click("Pause settings");
            yield return Wait(0.24f);
            ValidateSlider("Music volume", MusicLevel);
            ValidateSlider("Effects volume", EffectsLevel);
            Click("Close settings");
            yield return Wait(0.24f);
            Require(Vector3.Distance(pausedPosition, glider.transform.position) < 0.02f,
                "Opening the sound settings resumed the paused flight.");
            Click("Resume flight");
            yield return null;
            yield return null;
            RequireActive("Flight steering");
            Require(body.isKinematic == false && body.linearVelocity.magnitude > 16f,
                "Resuming did not restore flight velocity.");

            SendKeys(Key.W);
            started = Time.unscaledTime;
            while (glider.gameObject.activeSelf && Time.unscaledTime < started + 12f)
            {
                yield return null;
            }

            Require(glider.gameObject.activeSelf == false, "The dive did not produce a crash.");
            ParticleSystem sparks = RequireActive("Scattered sparks").GetComponent<ParticleSystem>();
            Require(sparks.particleCount > 0, "The crash did not emit impact particles.");
            Capture("07-impact");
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

            Capture("08-result");
            Click("Restart flight");
            yield return null;
            yield return null;

            glider = RequireGlider();
            RequireActive("Flight steering");
            Require(Mathf.Abs(glider.transform.position.y - spawnAltitude) < 4f, "Retry did not reset altitude.");
            Require(glider.transform.position.z < 15f, "Retry did not reset forward progress.");
            yield return ExerciseFastDive(glider);
            glider = RequireGlider();
            yield return ExercisePitchAndRecovery(glider);
            SendKeys(Key.Escape);
            yield return null;
            yield return null;
            SendKeys();
            yield return null;
            yield return null;
            CaptureBiomes(glider);
            ValidateFaultPass();
            yield return ExerciseCorridor(glider);
            Click("Return to main menu");
            yield return ObservePassage(EndlessSceneScope.MenuScene);
            RequireActive("Take off");

            Debug.Log("WARM_FRONT_ENDLESS_SMOKE_PASS fleet preview, migration, purchase, save, orbit, drawer, " +
                "vertical catalog, sound settings, crossfade, 3D coins, HUD, single transition aircraft, W/S/R, " +
                "Rigidbody flight, thermal indication, joystick, forward corridor, fold, pause, crash, retry, " +
                "biomes and fault pass.");
        }

        private IEnumerator ExerciseCorridor(GliderDisplay glider)
        {
            Rigidbody body = glider.GetComponentInParent<Rigidbody>();
            ArcadeFlightMotor motor = body.GetComponent<ArcadeFlightMotor>();
            const float StartHeight = 430f;
            const float EdgeApproach = 0.1f;
            const float SideSpeed = 10f;
            const float ForwardSpeed = 35f;
            const float HoldTime = 3.2f;
            float boundary = ArcadeFlightDynamics.CorridorHalfWidth;
            float courseLimit = ArcadeFlightDynamics.MaximumCourseAngle * Mathf.Rad2Deg + 5f;

            body.position = new Vector3(0f, StartHeight, body.position.z);
            Click("Resume flight");
            float recoveryLimit = Time.unscaledTime + 4f;
            while (motor.ReadState().IsRecovering && Time.unscaledTime < recoveryLimit)
            {
                yield return null;
            }

            float furthest = 0f;
            float lowestForwardSpeed = float.PositiveInfinity;
            for (int side = -1; side <= 1; side += 2)
            {
                body.position = new Vector3(side * (boundary - EdgeApproach), StartHeight, body.position.z);
                Vector3 velocity = new Vector3(side * SideSpeed, 0f, ForwardSpeed);
                body.rotation = Quaternion.LookRotation(velocity);
                body.angularVelocity = Vector3.zero;
                body.linearVelocity = velocity;
                Key outward = Key.D;
                if (side < 0)
                {
                    outward = Key.A;
                }

                SendKeys(outward);

                float until = Time.unscaledTime + HoldTime;
                while (Time.unscaledTime < until)
                {
                    float offset = Mathf.Abs(body.position.x);
                    furthest = Mathf.Max(furthest, offset);
                    lowestForwardSpeed = Mathf.Min(lowestForwardSpeed, body.linearVelocity.z);
                    Require(glider.gameObject.activeSelf && offset <= boundary + 0.05f &&
                        body.linearVelocity.z > 0f && Mathf.Abs(ReadCourse(body.linearVelocity)) < courseLimit,
                        "Holding the stick outward left the forward flight corridor.");
                    yield return null;
                }

                Require(side * body.position.x < boundary - 2f, "The glider did not steer inward at the boundary.");
            }

            SendKeys();
            Debug.Log($"Corridor verified on both sides: |X| up to {furthest:F1} m, " +
                $"forward speed at least {lowestForwardSpeed:F1} m/s.");
            Click("Pause flight");
            yield return Wait(0.1f);
        }

        private static float ReadCourse(Vector3 direction)
        {
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        private IEnumerator ExerciseFastDive(GliderDisplay glider)
        {
            Rigidbody body = glider.GetComponentInParent<Rigidbody>();
            body.position += Vector3.up * 160f;
            yield return Wait(0.2f);

            Camera camera = Camera.main;
            float cruisingFov = camera.fieldOfView;
            SendKeys(Key.W);
            float limit = Time.unscaledTime + 5f;
            while (body.linearVelocity.magnitude < 44f || camera.fieldOfView < cruisingFov + 7f)
            {
                Require(glider.gameObject.activeSelf && Time.unscaledTime < limit,
                    "The open-air dive did not accelerate and widen the camera.");
                yield return null;
            }

            Capture("06-dive");
            limit = Time.unscaledTime + 12f;
            while (FindActive("Restart flight") == null && Time.unscaledTime < limit)
            {
                yield return null;
            }

            SendKeys();
            Click("Restart flight");
            yield return null;
            yield return null;
        }

        private IEnumerator ExercisePitchAndRecovery(GliderDisplay glider)
        {
            SendKeys(Key.W);
            yield return Wait(0.38f);
            float down = glider.transform.forward.y;
            Require(down < -0.07f, "W did not lower the nose.");
            SendKeys(Key.S, Key.Space);
            yield return Wait(0.68f);
            Require(glider.transform.forward.y > down + 0.14f, "S did not lift the nose.");

            float limit = Time.unscaledTime + 4f;
            while (ReadFlightWarning() != "ШТОПОР" && glider.gameObject.activeSelf && Time.unscaledTime < limit)
            {
                yield return null;
            }

            RequireActive("Recover spin");
            Require(ReadFlightWarning() == "ШТОПОР", "The folded-wing climb did not enter a spin.");
            SendKeys(Key.R);
            limit = Time.unscaledTime + 0.4f;
            while (ReadFlightWarning() != "ВЫВОД ИЗ ШТОПОРА" && Time.unscaledTime < limit)
            {
                yield return null;
            }

            Require(ReadFlightWarning() == "ВЫВОД ИЗ ШТОПОРА", "R did not engage the recovery assist.");
            SendKeys();
            yield return Wait(0.42f);
            TMP_Text wingLabel = RequireActive("Wing switch action").GetComponent<TMP_Text>();
            Require(wingLabel.text == "Сложить", "Recovery did not open the wings.");
            Debug.Log("Keyboard verified: W pushes the nose down, S pulls up, and R engages recovery.");
        }

        private static string ReadFlightWarning()
        {
            GameObject warning = FindActive("Flight warning");
            if (warning == null)
            {
                return string.Empty;
            }

            return warning.GetComponent<TMP_Text>().text;
        }

        private static IEnumerator ObserveCrossfade(AudioSource[] playlist)
        {
            AudioSource outgoing = playlist[0];
            AudioSource incoming = playlist[1];
            outgoing.time = Mathf.Max(0f, outgoing.clip.length - 2.7f);
            float limit = Time.unscaledTime + outgoing.clip.length + 2f;
            while ((incoming.isPlaying == false || incoming.volume < 0.015f) && Time.unscaledTime < limit)
            {
                yield return null;
            }

            Require(outgoing.isPlaying && incoming.isPlaying && outgoing.clip != incoming.clip,
                "The soundtrack did not overlap distinct tracks during its automatic crossfade.");
            float fading = outgoing.volume;
            float rising = incoming.volume;
            yield return Wait(0.32f);
            Require(incoming.volume > rising + 0.008f && outgoing.volume < fading,
                "Track overlap did not fade out the previous clip and bring up the next one.");
            Debug.Log("Soundtrack verified: automatic overlap with opposing gain ramps.");
        }

        private static void DragSlider(string name, float normalized)
        {
            GameObject target = RequireActive(name);
            RectTransform rail = target.transform.Find("Volume rail").GetComponent<RectTransform>();
            Vector3 point = new(Mathf.Lerp(rail.rect.xMin, rail.rect.xMax, normalized), rail.rect.center.y);
            Vector2 start = GetScreenCenter(rail);
            PointerEventData pointer = new(EventSystem.current)
            {
                position = start,
                pressPosition = start,
                pointerId = 901,
                button = PointerEventData.InputButton.Left
            };

            Require(ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerDownHandler),
                "Could not press the volume slider " + name + ".");
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, rail.TransformPoint(point));
            pointer.delta = pointer.position - start;
            Require(ExecuteEvents.Execute(target, pointer, ExecuteEvents.dragHandler),
                "Could not drag the volume slider " + name + ".");
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerUpHandler);
            ValidateSlider(name, normalized);
        }

        private static void ValidateSlider(string name, float normalized)
        {
            Transform thumb = RequireActive(name).transform.Find("Volume rail/Volume thumb");
            RectTransform rectangle = thumb.GetComponent<RectTransform>();
            Require(Mathf.Abs(rectangle.anchorMin.x - normalized) < SliderTolerance,
                "The slider did not show the chosen level for " + name + ".");
        }

        private static void ValidateSoundSettings()
        {
            FlightAudio audio = Object.FindAnyObjectByType<FlightAudio>();
            Require(audio != null, "The scene has no flight audio.");
            Require(Mathf.Abs(audio.Settings.Music - MusicLevel) < SliderTolerance &&
                Mathf.Abs(audio.Settings.Effects - EffectsLevel) < SliderTolerance,
                "Sound settings did not reach the active audio and survive scene loading.");
            Require(Mathf.Abs(PlayerPrefs.GetFloat(MusicKey) - MusicLevel) < SliderTolerance &&
                Mathf.Abs(PlayerPrefs.GetFloat(EffectsKey) - EffectsLevel) < SliderTolerance,
                "The two volume sliders did not save their separate levels.");
        }

        private IEnumerator ExerciseHangar(FleetCatalogAsset catalog)
        {
            GameObject hangar = RequireActive("Hangar");
            GliderDisplay glider = RequireGlider();
            Require(glider.Paint == catalog.ReadPart("coat-mint").Paint, "The old selected paint was not migrated.");
            ValidateModel(catalog, glider, "airframe-kestrel");
            ValidateModel(catalog, glider, "wing-standard");
            ValidateModel(catalog, glider, "canopy-standard");

            foreach (TMP_Text caption in hangar.GetComponentsInChildren<TMP_Text>(true))
            {
                Require(caption.text.Contains("Проведите по планеру") == false &&
                    caption.text.Contains("Сбросить ракурс") == false, "The hangar retains a removed orbit instruction.");
            }

            Capture("02-hangar-default");
            yield return null;
            GameObject orbit = RequireActive("Hangar orbit surface");
            ValidateTouchTarget(orbit, GetScreenCenter(orbit.GetComponent<RectTransform>()));
            Quaternion originalAngle = glider.transform.rotation;
            Drag(orbit, Vector2.right * 85f);
            yield return Wait(0.18f);
            Quaternion yawAngle = glider.transform.rotation;
            Require(Quaternion.Angle(originalAngle, yawAngle) > 5f, "Horizontal drag did not orbit the aircraft.");
            Drag(orbit, Vector2.down * Mathf.Min(170f, Screen.height * 0.30f));
            yield return Wait(0.18f);
            Require(Quaternion.Angle(yawAngle, glider.transform.rotation) > 5f,
                "Vertical drag did not orbit the aircraft.");

            RectTransform drawer = RequireActive("Hangar drawer").GetComponent<RectTransform>();
            float open = drawer.anchoredPosition.y;
            Click("Hangar drawer grip");
            yield return Wait(0.34f);
            Require(drawer.anchoredPosition.y < open - 150f, "The drawer did not slide closed on tap.");
            Capture("02-hangar-closed");
            GameObject grip = RequireActive("Hangar drawer grip");
            Drag(grip, Vector2.up * 78f);
            yield return Wait(0.34f);
            Require(Mathf.Abs(drawer.anchoredPosition.y - open) < 3f, "An upward swipe did not reopen the drawer.");

            ScrollRect catalogScroll = RequireActive("Hangar catalog").GetComponent<ScrollRect>();
            Require(catalogScroll != null && catalogScroll.vertical && catalogScroll.horizontal == false,
                "The hangar catalog is not vertically scrollable.");
            Click("Hangar item airframe-swift");
            ValidateModel(catalog, glider, "airframe-swift");
            string baseModel = ReadModelName(catalog, "airframe-kestrel");
            Require(FindDescendant(glider.transform, baseModel) == null,
                "Previewing another airframe left the previous model visible.");
            HangarStorage storage = new();
            HangarProgress wallet = storage.Load();
            FleetCatalog definitions = catalog.CreateCatalog();
            FleetProgress saved = storage.LoadFleet(definitions, wallet);
            Require(wallet.Coins == Budget && saved.GetEquipped(PartSlot.Airframe).Id == "airframe-kestrel",
                "Preview spent currency or persisted the unequipped airframe.");
            Click("Install selected part");

            float scrollStart = catalogScroll.verticalNormalizedPosition;
            Drag(catalogScroll.gameObject, Vector2.up * Mathf.Min(270f, Screen.height * 0.50f));
            yield return Wait(0.14f);
            Require(catalogScroll.verticalNormalizedPosition < scrollStart - 0.01f,
                "The catalog did not scroll vertically on a drag.");
            Click("Hangar item coat-coral");
            Require(glider.Paint == catalog.ReadPart("coat-coral").Paint, "Coating preview did not repaint the model.");
            Click("Install selected part");

            Click("Hangar item wing-thermal");
            ValidateModel(catalog, glider, "wing-thermal");
            Click("Install selected part");
            Capture("02-hangar-wings");

            Click("Hangar item canopy-drop");
            ValidateModel(catalog, glider, "canopy-drop");
            Click("Install selected part");

            wallet = storage.Load();
            saved = storage.LoadFleet(definitions, wallet);
            Require(wallet.Coins == Budget - PurchasedAssemblyPrice, "The assembled aircraft cost was incorrect.");
            Require(saved.GetEquipped(PartSlot.Airframe).Id == "airframe-swift" &&
                saved.GetEquipped(PartSlot.Coating).Id == "coat-coral" &&
                saved.GetEquipped(PartSlot.Wing).Id == "wing-thermal" &&
                saved.GetEquipped(PartSlot.Canopy).Id == "canopy-drop",
                "The component IDs did not survive persistence.");
            Require(saved.Owns("coat-mint"), "Buying components discarded the migrated paint.");
            ValidateAssembly(catalog, glider);
            Capture("02-hangar");
        }

        private IEnumerator ObservePassage(string sceneName, string capture = null)
        {
            while (FindActive(PassageName) == null)
            {
                yield return null;
            }

            GameObject passage = RequireActive(PassageName);
            int passes = 0;
            foreach (SceneFlightWipe wipe in Object.FindObjectsByType<SceneFlightWipe>(FindObjectsInactive.Exclude))
            {
                if (wipe.GetComponent<Canvas>().enabled)
                {
                    passes++;
                }
            }

            Require(passes == 1, "Multiple transition aircraft are visible.");
            Require(FindActive("Paper gliders") == null, "Paper gliders overlap the transition aircraft.");
            Canvas canvas = passage.GetComponentInChildren<Canvas>();
            AudioSource audio = passage.GetComponentInChildren<AudioSource>();
            RectTransform aircraft = FindDescendant(passage.transform, "Blue glider") as RectTransform;
            Require(aircraft != null, "The scene transition has no aircraft image.");
            Require(canvas != null && canvas.enabled, "The scene transition did not show its overlay.");
            Require(audio != null && audio.clip != null && audio.clip.name == "Propeller Flyby" &&
                audio.isPlaying, "The scene transition did not play the motor flyby recording.");
            float firstX = aircraft.anchoredPosition.x;
            Require(firstX < 0f, "The scene transition did not start on the left.");

            while (aircraft != null && aircraft.anchoredPosition.x < 0f)
            {
                yield return null;
            }

            Require(aircraft != null, "The transition disappeared before crossing the center.");
            Require(aircraft.anchoredPosition.x > firstX + 30f, "The transition did not sweep left to right.");
            if (string.IsNullOrEmpty(capture) == false)
            {
                Capture(capture, canvas);
            }

            while (FindActive(PassageName) != null || SceneManager.GetActiveScene().name != sceneName)
            {
                yield return null;
            }
        }

        private static IEnumerator Wait(float duration)
        {
            float until = Time.unscaledTime + duration;
            while (Time.unscaledTime < until)
            {
                yield return null;
            }
        }

        private static void ValidateFlightHud()
        {
            RectTransform hud = RequireActive("Flight HUD").GetComponent<RectTransform>();
            Transform instruments = RequireActive("Joined instruments").transform;
            Require(instruments.Find("Velocity") != null && instruments.Find("Altitude") != null,
                "The speed and altitude instruments are not in the same HUD cluster.");
            RectTransform pause = RequireActive("Pause flight").GetComponent<RectTransform>();
            Vector3 pausePosition = hud.InverseTransformPoint(pause.TransformPoint(pause.rect.center));
            Require(pausePosition.x > hud.rect.center.x && pausePosition.y > hud.rect.center.y,
                "The pause control moved outside the upper-right HUD quadrant.");
            RectTransform wallet = RequireActive("Coin instrument").GetComponent<RectTransform>();
            Vector3 walletPosition = hud.InverseTransformPoint(wallet.TransformPoint(wallet.rect.center));
            Require(walletPosition.x > hud.rect.center.x && walletPosition.y < pausePosition.y &&
                walletPosition.y > hud.rect.center.y, "The coin counter is not directly below the pause control.");
            Transform velocity = instruments.Find("Velocity");
            Transform altitude = instruments.Find("Altitude");
            Require(Mathf.Abs(velocity.localPosition.y - altitude.localPosition.y) >
                Mathf.Abs(velocity.localPosition.x - altitude.localPosition.x), "The instruments are not vertical.");
            RequireActive("Airspeed dial");
            RequireActive("Altimeter dial");
            RequireActive("Climb rate");
            Require(FindActive("Artificial horizon") == null, "The removed attitude display is still active.");
            RequireActive("Flight steering");
        }

        private static void ValidateAssembly(FleetCatalogAsset catalog, GliderDisplay glider)
        {
            ValidateModel(catalog, glider, "airframe-swift");
            ValidateModel(catalog, glider, "wing-thermal");
            ValidateModel(catalog, glider, "canopy-drop");
            Require(glider.Paint == catalog.ReadPart("coat-coral").Paint,
                "The assembled aircraft does not show the selected coating.");
        }

        private static void ValidateModel(FleetCatalogAsset catalog, GliderDisplay glider, string partId)
        {
            string model = ReadModelName(catalog, partId);
            Require(FindDescendant(glider.transform, model) != null, "The glider is missing the model for " + partId + ".");
        }

        private static string ReadModelName(FleetCatalogAsset catalog, string partId)
        {
            return catalog.ReadPart(partId).Model.name;
        }

        private static Transform FindDescendant(Transform parent, string name)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>())
            {
                if (child.name == name || child.name == name + "(Clone)")
                {
                    return child;
                }
            }

            return null;
        }

        private static void Drag(GameObject target, Vector2 delta)
        {
            RectTransform rect = target.GetComponent<RectTransform>();
            Vector2 origin = GetScreenCenter(rect);
            PointerEventData pointer = new(EventSystem.current)
            {
                position = origin,
                pressPosition = origin,
                pointerId = 900,
                button = PointerEventData.InputButton.Left
            };

            Require(ExecuteEvents.Execute(target, pointer, ExecuteEvents.beginDragHandler),
                "Could not begin a drag on " + target.name + ".");
            pointer.position += delta;
            pointer.delta = delta;
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.endDragHandler);
        }

        private void Capture(string name, Canvas passage = null)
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
            float passageDistance = 0f;
            if (passage != null)
            {
                passageDistance = passage.planeDistance;
            }
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)Width / Height;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 0.15f;
                if (passage != null)
                {
                    passage.renderMode = RenderMode.ScreenSpaceCamera;
                    passage.worldCamera = camera;
                    passage.planeDistance = camera.nearClipPlane + 0.09f;
                }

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
                if (passage != null)
                {
                    passage.worldCamera = null;
                    passage.planeDistance = passageDistance;
                    passage.renderMode = RenderMode.ScreenSpaceOverlay;
                }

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
                CaptureBiome("09-fields", 1050f, landscape, craft, camera);
                CaptureBiome("10-ocean", 1960f, landscape, craft, camera);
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
            Vector3 forward = new Vector3(0.13f, -0.035f, 1f).normalized;

            craft.SetPositionAndRotation(location, Quaternion.LookRotation(forward, Vector3.up));
            camera.transform.position = location - forward * 23f + Vector3.up * 5.1f;
            Vector3 target = location + forward * 36f + Vector3.up * 4f;
            camera.transform.rotation = Quaternion.LookRotation(target - camera.transform.position, Vector3.up);
            Capture(name);
        }

        private void ConfigureRenderProfile()
        {
            if (Environment.GetEnvironmentVariable(MobileRenderFlag) != "1")
            {
                return;
            }

            RenderPipelineAsset mobile = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(MobileRenderAsset);
            Require(mobile != null, "The Mobile URP asset is missing.");
            _previousRenderPipeline = QualitySettings.renderPipeline;
            _isPipelineOverridden = true;
            QualitySettings.renderPipeline = mobile;
            Require(GraphicsSettings.currentRenderPipeline == mobile, "The Mobile URP asset is not active.");
            Debug.Log("Smoke render profile: " + mobile.name + ".");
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
                "The touch origin did not hit " + target.name + ".");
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

            if (_isPipelineOverridden)
            {
                QualitySettings.renderPipeline = _previousRenderPipeline;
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

            RestoreVolume(MusicKey, BackupMusic);
            RestoreVolume(EffectsKey, BackupEffects);
            PlayerPrefs.Save();
            SessionState.EraseBool(BackupArmed);
            SessionState.EraseBool(BackupPresent);
            SessionState.EraseString(BackupProfile);
        }

        private static void RestoreVolume(string key, string backup)
        {
            float original = SessionState.GetFloat(backup, -1f);
            if (original < 0f)
            {
                PlayerPrefs.DeleteKey(key);
            }
            else
            {
                PlayerPrefs.SetFloat(key, original);
            }

            SessionState.EraseFloat(backup);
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
            ValidateFaultTrail(pass);
            Debug.Log("Fault pass verified: forward approach, folded clearance and extended wing collisions.");
        }

        private static void ValidateFaultTrail(Vector3 pass)
        {
            const int FaultTrailCount = 7;
            Transform chunk = RequireActive("Airspace 0 Mountains").transform;

            List<Vector3> tokens = new();
            foreach (Transform child in chunk)
            {
                if (child.name == "Flight token")
                {
                    tokens.Add(child.position);
                }
            }

            Require(tokens.Count >= FaultTrailCount, "The fault approach markers are missing.");
            int first = tokens.Count - FaultTrailCount;
            float maximumAngle = ArcadeFlightDynamics.MaximumCourseAngle * Mathf.Rad2Deg;
            for (int index = first + 1; index < tokens.Count; index++)
            {
                Vector3 segment = tokens[index] - tokens[index - 1];
                Require(segment.z > 0f && Mathf.Abs(ReadCourse(segment)) < maximumAngle,
                    "The fault trail demands a course outside the glider's turning range.");
            }

            Require(Vector3.Distance(tokens[tokens.Count - 2], pass) < 0.1f &&
                Mathf.Abs(tokens[tokens.Count - 3].x - pass.x) < 0.1f,
                "The fault trail did not straighten before the tunnel entrance.");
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
