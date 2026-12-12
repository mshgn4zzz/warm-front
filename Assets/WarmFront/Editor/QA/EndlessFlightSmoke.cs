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
using WarmFront.Application.Endless;
using WarmFront.Domain.Endless;
using WarmFront.Endless.Unity;
using WarmFront.EndlessWorld;
using WarmFront.Presentation.Endless;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace WarmFront.Editor.QA
{
    public partial class EndlessFlightSmoke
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
        private const int LandscapeSeed = 80720;
        private const string BackupRegion = "WarmFront.Endless.QA.OriginalRegion";
        private const int Budget = 1450;
        private const int PurchasedAssemblyPrice = 600 + 110 + 310 + 220;
        private const float FoldThreshold = 35f;
        private const float MusicLevel = 0.34f;
        private const float EffectsLevel = 0.61f;
        private const float SliderTolerance = 0.02f;
        private const int Width = 720;
        private const int Height = 1280;

        private readonly string _output;
        private readonly double _deadline;
        private readonly bool _isExtendedSurvey;
        private readonly Stack<IEnumerator> _steps = new();

        private Keyboard _keyboard;
        private Touchscreen _touchscreen;
        private Vector2 _touchPosition;
        private int _touchId;
        private float _listenerLevel;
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
            _isExtendedSurvey = Environment.GetEnvironmentVariable("WARM_FRONT_ROUTE_SURVEY") == "1";
            _deadline = EditorApplication.timeSinceStartup + 148d;
            if (_isExtendedSurvey)
            {
                _deadline += 170d;
            }
        }

        public static void Run()
        {
            EditorApplication.delayCall += StartScenario;
        }

        private static void StartScenario()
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
                SessionState.SetInt(BackupRegion, PlayerPrefs.GetInt(FlightDeparture.PreviousRegionKey, -1));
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

            RequireActive("Wallet badge");
            ValidatePlaylist(MenuPath);
            ValidatePlaylist("Assets/WarmFront/Scenes/EndlessFlight.unity");
            yield return ObservePaperCircuit();
            yield return CheckPilotBook("Flight journal", "01-journal");
            GameObject soundtrack = RequireActive("Continuous instrumental soundtrack");
            AudioSource[] playlist = soundtrack.GetComponents<AudioSource>();
            Require(playlist.Length == 2 && playlist[0].clip != null, "The continuous soundtrack did not start.");
            Require(FindActive("Next track") == null, "The manual soundtrack control is still visible.");
            yield return TapMenuButton("Main menu settings");
            yield return Wait(0.23f);
            DragSlider("Music volume", MusicLevel);
            DragSlider("Effects volume", EffectsLevel);
            ValidateSoundSettings();
            Capture("01-settings");
            yield return TapMenuButton("Close settings");
            yield return Wait(0.23f);
            yield return ObserveCrossfade(playlist);
            yield return TapMenuButton("Open hangar");
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.42f)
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

            yield return TapMenuButton("Take off");
            yield return ObservePassage(EndlessSceneScope.FlightScene, "03-transition");

            GliderDisplay glider = RequireGlider();
            int firstRegion = PlayerPrefs.GetInt(FlightDeparture.PreviousRegionKey, -1);
            Require(firstRegion >= 0, "Takeoff did not record its first biome.");
            FlightAtlas atlas = FlightAtlas.CreateDefault();
            RequireActive("Airspace 0 " + atlas.Read(firstRegion).Name);
            ValidateAssembly(catalog, glider);
            ValidateFlightHud();
            ValidateClimbIndicator();
            yield return null;
            yield return null;
            Rigidbody body = glider.GetComponentInParent<Rigidbody>();
            Require(body != null && body.isKinematic == false && body.useGravity,
                "Takeoff did not activate a dynamic Rigidbody with gravity.");
            Require(RequireActive("Continuous instrumental soundtrack") == soundtrack,
                "The soundtrack restarted during the scene change.");
            ValidateSoundSettings();
            ValidateCoinChimes();
            GameObject token = RequireActive("Flight token");
            MeshFilter coinMesh = token.GetComponent<MeshFilter>();
            Require(coinMesh != null && coinMesh.sharedMesh.bounds.size.z > 0.1f, "The flight coin has no thickness.");
            Quaternion tokenAngle = token.transform.rotation;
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

            EndlessLandscape landscape = RequireActive("Procedural landscape").GetComponent<EndlessLandscape>();
            float thermalLimit = Time.unscaledTime + 1.2f;
            while (body.linearVelocity.y < 1f && Time.unscaledTime < thermalLimit)
            {
                yield return null;
            }

            Require(FindActive("Lift status") == null, "A floating thermal caption is obscuring the flight.");
            Material flow = ValidateThermalFlow();
            float initialFlowTime = flow.GetFloat("_FlowTime");
            Require(landscape.ReadThermalStrength(body.position) > 0.07f && body.linearVelocity.y > 0f,
                "The aircraft did not climb in the launch thermal.");
            Require(RequireActive("Climb rate").GetComponent<TMP_Text>().text.StartsWith("+", StringComparison.Ordinal),
                "The altimeter did not show a positive rate of climb.");
            Capture("04-thermal");
            Capture("04-phone", width: 720, height: 1600);
            Capture("04-tablet", width: 960, height: 1280);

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
            Require(stickVisuals.gameObject.activeSelf, "The virtual touchscreen did not open the joystick.");
            Vector2 dragPosition = origin + Vector2.right * Mathf.Min(130f, Screen.width * 0.20f);
            SendTouch(TouchPhase.Moved, dragPosition);
            yield return null;
            yield return null;
            Require(steering.Steering.x > 0.3f, $"Touch drag did not steer: {steering.Steering}.");
            Require(grip.anchoredPosition.x > 10f, "The joystick grip did not follow the drag.");

            Vector3 positionBeforeTurn = glider.transform.position;
            yield return Wait(0.20f);
            float initialBank = body.rotation.eulerAngles.z;
            yield return Wait(0.45f);

            Require(Vector2.Distance(GetScreenCenter(stickVisuals), origin) < 3f,
                "The stick did not appear at the off-center touch location.");
            Require(stickFade.alpha > 0.15f && stickFade.alpha < 0.85f,
                "The held stick did not fade to its translucent state.");
            Require(glider.transform.position.x > positionBeforeTurn.x + 0.3f, "Touch input did not translate the glider.");
            Vector3 nose = body.rotation * Vector3.forward;
            Require(Mathf.Abs(nose.x) < 0.001f && nose.z > 0.8f &&
                Mathf.DeltaAngle(0f, initialBank) < -3f && body.linearVelocity.x > 3f,
                "The joystick must bank and translate without rotating the course.");
            Capture("04-stick");
            SendTouch(TouchPhase.Ended, dragPosition);
            yield return null;
            yield return null;
            Require(steering.Steering == Vector2.zero, "Touch release did not reset steering.");

            ArcadeFlightMotor motor = body.GetComponent<ArcadeFlightMotor>();
            yield return ExerciseWingGesture(steering, glider, motor, origin);
            Require(grip.anchoredPosition == Vector2.zero, "The joystick grip did not ease back to neutral.");
            Require(stickVisuals.gameObject.activeSelf == false, "The released stick did not fade out.");

            yield return ExerciseLowTouch(steering);
            GameObject pauseButton = RequireActive("Pause flight");
            Vector2 pauseCenter = GetScreenCenter(pauseButton.GetComponent<RectTransform>());
            ValidateTouchTarget(pauseButton, pauseCenter);
            SendTouch(TouchPhase.Began, pauseCenter);
            yield return null;
            yield return null;
            SendTouch(TouchPhase.Ended, pauseCenter);
            yield return null;
            yield return null;
            RequireActive("Resume flight");
            Debug.Log("Virtual touchscreen events reached steering and pause through the Input System UI module.");
            Require(body.isKinematic, "Pausing did not suspend the Rigidbody.");
            Vector4 pausedSky = Shader.GetGlobalVector("_WFOrbit");
            Vector4 pausedSea = Shader.GetGlobalVector("_WFHorizon");
            Require(pausedSky.sqrMagnitude > 0.99f, "The sky did not receive an orbital position.");
            float pausedFlowTime = flow.GetFloat("_FlowTime");
            Require(pausedFlowTime > initialFlowTime, "The vortex clock did not advance during flight.");
            Vector3 pausedPosition = glider.transform.position;
            started = Time.unscaledTime;
            while (Time.unscaledTime < started + 0.3f)
            {
                yield return null;
            }

            Require(Vector3.Distance(pausedPosition, glider.transform.position) < 0.02f,
                "Pause did not stop movement.");
            Require(Mathf.Approximately(flow.GetFloat("_FlowTime"), pausedFlowTime),
                "Pausing did not stop the vortices.");
            Require(Shader.GetGlobalVector("_WFOrbit") == pausedSky &&
                Shader.GetGlobalVector("_WFHorizon") == pausedSea, "The sky or sea advanced while paused.");
            Capture("06-paused");
            Capture("06-paused-tall", width: 720, height: 1600);
            Capture("06-paused-tablet", width: 960, height: 1280);
            Vector3 stoppedBody = body.position;
            yield return CheckPilotBook("Paused journal", "06-journal");
            RequireActive("Resume flight");
            Require(body.isKinematic && Vector3.Distance(stoppedBody, body.position) < 0.02f,
                $"Reading the book moved the Rigidbody from {stoppedBody} to {body.position}.");
            yield return ObservePauseSettings();
            Require(Vector3.Distance(pausedPosition, glider.transform.position) < 0.02f,
                "Opening the sound settings resumed the paused flight.");
            yield return TapMenuButton("Resume flight");
            RequireActive("Flight steering");
            Require(body.isKinematic == false && body.linearVelocity.magnitude > 16f,
                "Resuming did not restore flight velocity.");

            yield return Wait(0.35f);
            Require(motor.ReadState().WingFold < 0.01f, "The previous gesture persisted across pause.");
            SendKeys(Key.W);
            started = Time.unscaledTime;
            while (glider.gameObject.activeSelf && Time.unscaledTime < started + 12f)
            {
                yield return null;
            }

            Require(glider.gameObject.activeSelf == false, "The dive did not produce a crash.");
            Require(Shader.GetGlobalVector("_WFOrbit") != pausedSky, "The sky stayed frozen on resume.");
            Require(flow.GetFloat("_FlowTime") > pausedFlowTime, "The vortices stayed frozen after resuming.");
            ParticleSystem sparks = RequireActive("Scattered sparks").GetComponent<ParticleSystem>();
            Require(sparks.particleCount > 0, "The crash did not emit impact particles.");
            RequireActive("Cel fireball and pressure wave");
            Require(FindActive("Flight steering") == null, "The HUD covered the crash.");
            Mesh rightWing = RequireActive("Airframe piece 2").GetComponent<MeshFilter>().sharedMesh;
            Require(rightWing.vertexCount > 6, "The detached wing was a placeholder.");
            Capture("07-impact");
            yield return Wait(0.13f);
            Capture("07-burst");
            yield return Wait(0.22f);
            Capture("07-fire");
            yield return Wait(0.26f);
            Capture("07-smoke");
            started = Time.unscaledTime;
            while (FindActive("Restart flight") == null && Time.unscaledTime < started + 3.5f)
            {
                yield return null;
            }

            SendKeys();
            RequireActive("Restart flight");
            Require(glider.gameObject.activeSelf == false, "Crash did not hide the intact glider.");
            yield return Wait(0.65f);
            RequireActive("Enamel home key");
            RequireActive("Revenge flight");
            RequireActive("Flight itinerary");
            RequireActive("Alpine landing");
            RequireActive("Record ribbon");
            GameObject home = RequireActive("Return to main menu");
            ValidateTouchTarget(home, GetScreenCenter(home.GetComponent<RectTransform>()));
            Capture("08-result");
            Capture("08-result-tall", width: 720, height: 1600);
            Capture("08-result-tablet", width: 960, height: 1280);
            Click("Restart flight");
            Vector3 spawn = Vector3.up * LandscapeLayout.LaunchAltitude;
            Require(Vector3.Distance(body.position, spawn) < 0.01f, "Retry did not reset the flight position.");
            yield return null;
            yield return null;

            glider = RequireGlider();
            RequireActive("Flight steering");
            Require(body.linearVelocity.z > 0f, "The glider did not resume forward flight after retry.");
            Require(FindActive("Cel fireball and pressure wave") == null && sparks.particleCount == 0,
                "The impact carried over into a new flight.");
            int nextRegion = PlayerPrefs.GetInt(FlightDeparture.PreviousRegionKey, -1);
            Require(nextRegion >= 0 && nextRegion != firstRegion, "Retry repeated the starting region.");
            RequireActive("Airspace 0 " + atlas.Read(nextRegion).Name);
            yield return ExerciseFastDive(glider);
            glider = RequireGlider();
            yield return ExercisePitch(glider);
            SendKeys(Key.Escape);
            yield return null;
            yield return null;
            SendKeys();
            yield return null;
            yield return null;
            CaptureBiomes(glider);
            ValidateFlightShaders();
            yield return LandscapeSurvey.Validate(landscape, atlas, _isExtendedSurvey);
            ValidateFaultPass();
            ValidateCrossings();
            ValidateRotor();
            ValidateBalloon();
            yield return ExerciseCorridor(glider);
            yield return ExerciseReportReturn(body);
            yield return ObservePassage(EndlessSceneScope.MenuScene);
            RequireActive("Take off");
            yield return ExerciseDailyFlight(catalog);
            Require(Shader.GetGlobalVector("_WFImpact") == Vector4.zero, "Explosion light leaked into the menu.");
            Require(Shader.GetGlobalVector("_WFMailFocus") == Vector4.zero, "Delivery focus leaked into the menu.");
            Require(Shader.GetGlobalVector("_WFOrbit") == Vector4.zero &&
                Shader.GetGlobalVector("_WFHorizon") == Vector4.zero, "Flight lighting leaked into the menu.");
            Debug.Log("WARM_FRONT_ENDLESS_SMOKE_PASS fleet preview, migration, purchase, save, orbit, drawer, " +
                "four catalogs, sound settings, switches, crossfade, coin chimes, fonts, HUD, scene change, W/S, " +
                "Rigidbody flight, animated vortices, vertical speed, joystick, forward corridor, fold, pause, " +
                "air rush, flex, wing breakup, reports, retry, logbook, six themes, daily, replay, flock, courier, " +
                "eight biomes, daylight, rotors, balloons and mountain gap.");
        }

        private IEnumerator CheckPilotBook(string name, string capture)
        {
            yield return TapMenuButton(name);
            yield return Wait(0.78f);
            RequireActive("Pilot logbook");
            RequireActive("Station name");
            RequireActive("Task progress");
            Capture(capture);
            Capture(capture + "-tall", width: 720, height: 1600);
            yield return TapMenuButton("Turn journal page");
            yield return Wait(0.28f);
            RequireActive("Postal guide");
            Require(FindActive("Station name") == null, "The guide overlapped the stamp album.");
            Capture(capture + "-guide");
            yield return TapMenuButton("Turn journal page");
            yield return Wait(0.28f);
            RequireActive("Task progress");
            yield return TapMenuButton("Finish reading");
            yield return Wait(0.27f);
        }

        private IEnumerator ExerciseWingGesture(RunInputSurface steering, GliderDisplay glider,
            ArcadeFlightMotor motor, Vector2 origin)
        {
            Transform wing = FindDescendant(glider.transform, "Port Wing Hinge");
            Require(wing != null, "The port wing hinge is missing.");
            float openAngle = wing.localEulerAngles.y;
            GlideState open = motor.ReadState();
            for (int side = -1; side <= 1; side += 2)
            {
                float tip = glider.ReadWingTip(open, Vector3.zero, side).magnitude;
                float contact = glider.ReadWingContact(open, Vector3.zero, side).magnitude;
                Require(contact > tip * 0.7f && contact < tip * 0.85f, "The wing has no safe tip margin.");
            }

            Vector2 down = steering.transform.TransformVector(Vector3.down);
            Vector2 rim = origin + down * WingFoldGesture.DialRadius;
            Vector2 extended = origin + down * (WingFoldGesture.FoldDistance + 8f);
            SendTouch(TouchPhase.Began, origin);
            yield return null;
            yield return null;
            SendTouch(TouchPhase.Moved, rim);
            yield return Wait(0.16f);
            Require(steering.Steering.y < -0.99f && steering.IsFoldRequested == false,
                "A full dive at the rim folded the glider.");
            RectTransform guide = RequireActive("Wing fold guide").GetComponent<RectTransform>();
            Require(guide.anchoredPosition.y < 0f, "The open stick did not indicate downward travel.");
            Capture("05-dive-rim");

            SendTouch(TouchPhase.Moved, extended);
            float deadline = Time.unscaledTime + 1.5f;
            while (motor.ReadState().WingFold < 1f && Time.unscaledTime < deadline)
            {
                yield return null;
            }

            yield return null;
            Require(steering.IsFoldRequested && motor.ReadState().WingFold >= 0.99f,
                "Pulling below the dial did not fully fold the glider.");
            Require(Mathf.Abs(Mathf.DeltaAngle(openAngle, wing.localEulerAngles.y)) > FoldThreshold,
                "The fold gesture did not animate the installed wing.");
            Require(Mathf.Abs(glider.ReadWingTip(motor.ReadState(), Vector3.zero, 1f).x) < 3f,
                "The installed wing cannot fit through the narrow passage.");
            RectTransform symbol = RequireActive("Starboard wing symbol").GetComponent<RectTransform>();
            Require(Mathf.DeltaAngle(0f, symbol.localEulerAngles.z) < -50f && guide.anchoredPosition.y > 0f,
                "The grip did not fold or the return guide is missing.");
            RectTransform grip = RequireActive("Joystick grip").GetComponent<RectTransform>();
            Require(grip.anchoredPosition.y < -WingFoldGesture.DialRadius,
                "The grip remained inside the dial during overtravel.");
            Capture("05-folded");

            SendTouch(TouchPhase.Moved, rim);
            yield return null;
            yield return null;
            Require(steering.IsFoldRequested, "A small reversal at the rim released the wings too early.");
            Vector2 inside = origin + down * WingFoldGesture.GripTravel;
            SendTouch(TouchPhase.Moved, inside);
            yield return null;
            yield return null;
            Require(steering.IsFoldRequested == false && steering.Steering.y < -0.99f,
                "Returning inside the dial should release the fold and preserve dive input.");
            deadline = Time.unscaledTime + 1.5f;
            while (motor.ReadState().WingFold > 0f && Time.unscaledTime < deadline)
            {
                yield return null;
            }

            Require(motor.ReadState().WingFold < 0.01f && guide.anchoredPosition.y < 0f,
                "The installed wings or the fold indicator did not reopen.");

            SendTouch(TouchPhase.Moved, extended);
            yield return null;
            yield return null;
            Require(steering.IsFoldRequested, "The same touch could not fold a second time.");
            SendTouch(TouchPhase.Ended, extended);
            yield return Wait(0.24f);
            Require(steering.IsFoldRequested == false && steering.Steering == Vector2.zero,
                "Releasing the finger left the wing latch or dive active.");
        }

        private IEnumerator ExerciseLowTouch(RunInputSurface steering)
        {
            const float StartHeight = 64f;
            const float EndHeight = 4f;
            float scale = steering.transform.TransformVector(Vector3.up).y;
            Vector2 start = new Vector2(Screen.width * 0.5f, StartHeight * scale);
            Vector2 end = new Vector2(start.x, EndHeight * scale);
            ValidateTouchTarget(steering.gameObject, start);
            SendTouch(TouchPhase.Began, start);
            yield return null;
            yield return null;
            SendTouch(TouchPhase.Moved, end);
            yield return null;
            yield return null;
            Require(steering.IsFoldRequested, "A thumb starting near the bottom could not fold the glider.");
            SendTouch(TouchPhase.Canceled, end);
            yield return null;
            yield return null;
            Require(steering.IsFoldRequested == false && steering.Steering == Vector2.zero,
                "A canceled touch left the airplane in a folded dive.");
        }

        private IEnumerator ObservePauseSettings()
        {
            const float QuietMusic = 0.18f;
            const float GameEffects = 0.75f;
            Require(FindActive("Music volume") == null, "Sound controls leaked into the pause summary.");
            yield return TapMenuButton("Pause settings");
            yield return Wait(0.24f);
            Require(FindActive("Resume flight") == null, "Audio controls did not replace the pause summary.");
            ValidateSlider("Music volume", MusicLevel);
            ValidateSlider("Effects volume", EffectsLevel);
            Capture("06-audio");
            yield return SlideVolumeByTouch("Music volume", QuietMusic);
            ValidateSoundSettings(QuietMusic, EffectsLevel);
            yield return SlideVolumeByTouch("Effects volume", GameEffects);
            ValidateSoundSettings(QuietMusic, GameEffects);
            yield return TapMenuButton("Close settings");
            yield return Wait(0.24f);
            RequireActive("Resume flight");
            yield return TapMenuButton("Pause settings");
            yield return Wait(0.24f);
            ValidateSlider("Music volume", QuietMusic);
            ValidateSlider("Effects volume", GameEffects);
            DragSlider("Music volume", MusicLevel);
            DragSlider("Effects volume", EffectsLevel);
            SendKeys(Key.Escape);
            yield return null;
            yield return null;
            SendKeys();
            yield return Wait(0.24f);
            RequireActive("Resume flight");
            ValidateSoundSettings();
        }

        private IEnumerator SlideVolumeByTouch(string name, float normalized)
        {
            GameObject target = RequireActive(name);
            RectTransform rail = target.transform.Find("Volume rail").GetComponent<RectTransform>();
            Vector2 start = GetScreenCenter(rail);
            ValidateTouchTarget(target, start);
            SendTouch(TouchPhase.Began, start);
            yield return null;
            yield return null;
            float x = Mathf.Lerp(rail.rect.xMin, rail.rect.xMax, normalized);
            Vector3 point = rail.TransformPoint(new Vector3(x, rail.rect.center.y));
            Vector2 end = RectTransformUtility.WorldToScreenPoint(null, point);
            SendTouch(TouchPhase.Moved, end);
            yield return null;
            yield return null;
            SendTouch(TouchPhase.Ended, end);
            yield return null;
            yield return null;
            ValidateSlider(name, normalized);
        }

        private IEnumerator TapMenuButton(string name)
        {
            GameObject button = RequireActive(name);
            RectTransform target = button.GetComponent<RectTransform>();
            Vector2 center = GetScreenCenter(target);
            ValidateTouchTarget(button, center);
            SendTouch(TouchPhase.Began, center);
            yield return null;
            yield return null;
            Transform face = button.transform.Find("Button content");
            Require(face != null && face.localScale.x < 0.96f, "Missing press response for " + name);

            if (name == "Take off")
            {
                Capture("01-pressed");
            }

            SendTouch(TouchPhase.Ended, center);
            yield return null;
            yield return null;
        }

        private IEnumerator ObservePaperCircuit()
        {
            PaperFlight[] planes = RequireActive("Paper gliders").GetComponentsInChildren<PaperFlight>();
            Require(planes.Length == 3, "The paper circuit did not contain three aircraft.");
            float start = Time.unscaledTime;
            float left = float.PositiveInfinity;
            float right = float.NegativeInfinity;
            bool isCaptured = false;
            Transform lead = RequireActive("Coral paper").transform;
            while (Time.unscaledTime - start < 5.2f)
            {
                float x = planes[0].transform.position.x;
                left = Mathf.Min(left, x);
                right = Mathf.Max(right, x);
                int visible = 0;
                for (int i = 0; i < planes.Length; i++)
                {
                    Vector2 center = planes[i].transform.position;
                    if (Mathf.Abs(center.x) < 2.4f)
                    {
                        visible++;
                    }

                    for (int j = 0; j < i; j++)
                    {
                        Vector2 other = planes[j].transform.position;
                        Require(Vector2.Distance(center, other) > 1.94f, "Paper aircraft crossed paths.");
                    }
                }

                Vector3 leadPosition = lead.position;
                if (isCaptured == false && visible >= 2 && leadPosition.y > 0.85f &&
                    leadPosition.x > -0.72f && leadPosition.x < 0.3f)
                {
                    Capture("01-menu");
                    Capture("01-menu-tall", width: 720, height: 1600);
                    Capture("01-menu-tablet", width: 960, height: 1280);
                    isCaptured = true;
                }

                yield return null;
            }

            Require(isCaptured && left < -3f && right > 3f, "The paper aircraft did not complete a screen pass.");
        }

        private IEnumerator ExerciseCorridor(GliderDisplay glider)
        {
            Rigidbody body = glider.GetComponentInParent<Rigidbody>();
            const float StartHeight = 430f;
            const float EdgeApproach = 0.1f;
            const float SideSpeed = 10f;
            const float ForwardSpeed = 35f;
            const float HoldTime = 3.2f;
            float boundary = ArcadeFlightDynamics.CorridorHalfWidth;

            body.position = new Vector3(0f, StartHeight, body.position.z);
            Click("Resume flight");
            float furthest = 0f;
            float lowestForwardSpeed = float.PositiveInfinity;
            for (int side = -1; side <= 1; side += 2)
            {
                body.position = new Vector3(side * (boundary - EdgeApproach), StartHeight, body.position.z);
                Vector3 velocity = new Vector3(side * SideSpeed, 0f, ForwardSpeed);
                body.rotation = Quaternion.identity;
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
                        body.linearVelocity.z >= ArcadeFlightDynamics.MinimumSpeed - 0.01f &&
                        Mathf.Abs((body.rotation * Vector3.forward).x) < 0.001f,
                        "Holding the stick outward left the forward flight corridor.");
                    yield return null;
                }

                Require(Mathf.Abs(body.linearVelocity.x) < 0.1f, "Outward motion did not settle at the edge.");
                Key inward = Key.A;
                if (side < 0)
                {
                    inward = Key.D;
                }

                SendKeys(inward);
                yield return Wait(0.45f);
                Require(side * body.position.x < boundary - 3f, "Steering back from the edge was blocked.");
            }

            SendKeys();
            Debug.Log($"Corridor verified on both sides: |X| up to {furthest:F1} m, " +
                $"forward speed at least {lowestForwardSpeed:F1} m/s.");
            Click("Pause flight");
            yield return Wait(0.1f);
        }

        private IEnumerator ExerciseReportReturn(Rigidbody body)
        {
            Click("Resume flight");
            body.position = new Vector3(body.position.x, 0f, body.position.z);
            while (FindActive("Restart flight") == null)
            {
                yield return null;
            }

            yield return Wait(0.65f);
            Click("Restart flight");
            yield return null;
            body.position = new Vector3(0f, 0f, body.position.z);
            while (FindActive("Restart flight") == null)
            {
                yield return null;
            }

            yield return Wait(0.65f);
            Require(FindActive("Record ribbon") == null, "A shorter flight claimed a new record.");
            TMP_Text best = RequireActive("Best distance").GetComponent<TMP_Text>();
            Require(best.text.StartsWith("Рекорд", StringComparison.Ordinal), "The best distance was lost.");
            Capture("08-personal-best");
            yield return TapMenuButton("Return to main menu");
        }

        private IEnumerator ExerciseFastDive(GliderDisplay glider)
        {
            Rigidbody body = glider.GetComponentInParent<Rigidbody>();
            body.position += Vector3.up * 160f;
            yield return Wait(0.2f);

            Camera camera = Camera.main;
            float cruisingFov = camera.fieldOfView;
            MeshRenderer air = RequireActive("Camera airflow").GetComponent<MeshRenderer>();
            Require(air.enabled == false, "Retry left the high-speed airflow enabled.");
            Require(air.sharedMaterial.shader.isSupported, "The camera airflow shader is unsupported.");
            SendKeys(Key.W);
            float limit = Time.unscaledTime + 5f;
            while (body.linearVelocity.z < FlightPressure.OnsetSpeed + 2f || camera.fieldOfView < cruisingFov + 3f)
            {
                Require(glider.gameObject.activeSelf && Time.unscaledTime < limit,
                    "The open-air dive did not accelerate and widen the camera.");
                yield return null;
            }

            Require(camera.fieldOfView <= 72.5f, "The camera exceeded the pressure zoom limit.");
            yield return ObserveHighSpeed(glider, air);
            Capture("06-dive");
            SendKeys(Key.W, Key.Space);
            yield return Wait(0.73f);
            Require(air.sharedMaterial.GetVector("_Flow").y > 0.7f,
                "The wind did not intensify when the glider folded into a dive.");
            Transform hinge = FindDescendant(glider.transform, "Port Wing Hinge");
            Material panel = hinge.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Require(panel.GetVector("_WingBend") == Vector4.zero, "Folded tips kept flexing.");
            Capture("06-fast-folded");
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

        private static IEnumerator ObserveHighSpeed(GliderDisplay glider, MeshRenderer air)
        {
            Transform hinge = FindDescendant(glider.transform, "Port Wing Hinge");
            Transform tip = hinge.GetComponentInChildren<TrailRenderer>().transform;
            Material wing = hinge.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Require(wing.HasProperty("_WingBend"), "Wing paint is missing vertex flex.");
            float low = tip.localPosition.y;
            float high = low;
            float start = Time.unscaledTime;
            while (Time.unscaledTime < start + 0.48f)
            {
                high = Mathf.Max(high, tip.localPosition.y);
                low = Mathf.Min(low, tip.localPosition.y);
                yield return null;
            }

            Require(high - low > 0.018f && high - low < 0.31f, "The high-speed wingtip motion is out of range.");
            Require(air.enabled && air.sharedMaterial.GetVector("_Flow").y > 0.2f,
                "A fast dive did not produce visible camera airflow.");
            Require(FindActive("Boost badge") == null, "The open-air test accidentally used a coin boost.");
            float gap = Vector3.Distance(Camera.main.transform.position, glider.transform.position);
            Require(gap > 24f, "The camera did not pull back at high speed.");
            Debug.Log($"Open-wing dive verified, tip travel {high - low:F3} m and camera distance {gap:F1} m.");
        }

        private IEnumerator ExercisePitch(GliderDisplay glider)
        {
            SendKeys(Key.W);
            yield return Wait(0.38f);
            float down = glider.transform.forward.y;
            Require(down < -0.07f, "W did not lower the nose.");
            SendKeys(Key.S, Key.Space);
            yield return Wait(0.68f);
            Require(glider.transform.forward.y > down + 0.14f, "S did not lift the nose.");

            Rigidbody body = glider.GetComponentInParent<Rigidbody>();
            Require(body.linearVelocity.z >= ArcadeFlightDynamics.MinimumSpeed && body.linearVelocity.y > 0f,
                "Folded climb did not preserve forward motion.");
            SendKeys();
            yield return Wait(0.52f);
            Require(Mathf.Abs(glider.transform.forward.x) < 0.001f, "Pitch changed the flight course.");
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

        private static void ValidateSoundSettings(float music = MusicLevel, float effects = EffectsLevel)
        {
            FlightAudio audio = Object.FindAnyObjectByType<FlightAudio>();
            Require(audio != null, "The scene has no flight audio.");
            Require(Mathf.Abs(audio.Settings.Music - music) < SliderTolerance &&
                Mathf.Abs(audio.Settings.Effects - effects) < SliderTolerance,
                "Sound settings did not reach the active audio and survive scene loading.");
            Require(Mathf.Abs(PlayerPrefs.GetFloat(MusicKey) - music) < SliderTolerance &&
                Mathf.Abs(PlayerPrefs.GetFloat(EffectsKey) - effects) < SliderTolerance,
                "The two volume sliders did not save their separate levels.");
        }

        private static void ValidateCoinChimes()
        {
            FlightAudio audio = Object.FindAnyObjectByType<FlightAudio>();
            Require(audio != null, "Flight audio is missing.");
            AudioSource[] chimes = RequireActive("Coin chimes").GetComponents<AudioSource>();
            AudioSource impact = RequireActive("Flight feedback").GetComponent<AudioSource>();
            Require(chimes.Length >= 6, "The pickup notes do not have enough independent voices.");
            audio.PlayPickups(2, 2);
            Require(chimes[0].pitch == 1f && chimes[1].pitch > chimes[0].pitch,
                "Simultaneous pickups must play separate, rising notes.");
            audio.PlayPickups(4, 6);
            for (int i = 1; i < 6; i++)
            {
                Require(chimes[i].clip != null && chimes[i].volume > 0f && chimes[i].pitch > chimes[i - 1].pitch,
                    "The coin melody did not keep rising past the first boost.");
            }

            audio.PlayPickups(1, 7);
            Require(Mathf.Approximately(chimes[5].pitch, 2f) && Mathf.Approximately(chimes[0].pitch, 2f),
                "The coin melody did not cap at one octave.");
            audio.PlayPickups(1, 1);
            Require(chimes[1].pitch == 1f && impact.pitch == 1f, "Pitch leaked into a new chain or impact.");
            audio.StopPickups();
            float volume = chimes[0].volume;
            audio.ApplySettings(new AudioSettingsFrame(MusicLevel, 0f));
            Require(chimes[0].volume == 0f, "The effects slider did not mute the coins.");
            impact.Stop();
            audio.PlayControl(RunCommand.Pause);
            Require(impact.volume == 0f && impact.isPlaying == false, "Muted controls played a click.");
            audio.ApplySettings(new AudioSettingsFrame(MusicLevel, EffectsLevel));
            Require(Mathf.Approximately(chimes[0].volume, volume), "The effects slider did not restore the coins.");
            audio.PlayControl(RunCommand.Pause);
            Require(impact.isPlaying && Mathf.Abs(impact.volume - EffectsLevel) < SliderTolerance,
                "The effects slider did not restore the control samples.");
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

            FleetArtworkChecks.Validate(catalog);
            Capture("02-hangar-default");
            Click("Hangar item airframe-orca");
            yield return null;
            ValidateModel(catalog, glider, "airframe-orca");
            Capture("02-hangar-orca");
            Click("Hangar item airframe-kite");
            yield return null;
            ValidateModel(catalog, glider, "airframe-kite");
            Capture("02-hangar-kite");
            Click("Hangar item airframe-puffin");
            yield return null;
            ValidateModel(catalog, glider, "airframe-puffin");
            Capture("02-hangar-puffin");
            Click("Hangar item airframe-kestrel");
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
            float framedHeight = glider.transform.position.y;
            AudioSource controls = RequireActive("Flight feedback").GetComponent<AudioSource>();
            controls.Stop();
            Click("Hangar drawer grip");
            Require(controls.isPlaying, "The latch of the equipment drawer was silent.");
            yield return Wait(0.34f);
            Require(drawer.anchoredPosition.y < open - 150f, "The drawer did not slide closed on tap.");
            Require(Mathf.Abs(glider.transform.position.y - framedHeight) < 0.02f,
                "Collapsing the drawer displaced the aircraft.");
            Capture("02-hangar-closed");
            GameObject grip = RequireActive("Hangar drawer grip");
            Drag(grip, Vector2.up * 78f);
            yield return Wait(0.34f);
            Require(Mathf.Abs(drawer.anchoredPosition.y - open) < 3f, "An upward swipe did not reopen the drawer.");

            ScrollRect catalogScroll = RequireActive("Hangar catalog 0").GetComponent<ScrollRect>();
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

            Click("Hangar tab 1");
            yield return null;
            Require(catalogScroll.gameObject.activeInHierarchy == false, "The airframe tab remained visible.");
            ScrollRect coatings = RequireActive("Hangar catalog 1").GetComponent<ScrollRect>();
            Require(coatings != catalogScroll && FindActive("Hangar item wing-thermal") == null,
                "Coatings and wings share a catalog.");
            float scrollStart = coatings.verticalNormalizedPosition;
            Drag(coatings.gameObject, Vector2.up * Mathf.Min(270f, Screen.height * 0.50f));
            yield return Wait(0.14f);
            Require(coatings.verticalNormalizedPosition < scrollStart - 0.01f,
                "The catalog did not scroll vertically on a drag.");
            coatings.StopMovement();
            float scrolled = coatings.verticalNormalizedPosition;
            Click("Hangar tab 2");
            yield return null;
            RequireActive("Hangar catalog 2");
            Click("Hangar tab 1");
            yield return null;
            Require(Mathf.Abs(coatings.verticalNormalizedPosition - scrolled) < 0.02f,
                "Switching tabs lost the coating scroll offset.");
            coatings.verticalNormalizedPosition = 0f;
            yield return null;
            foreach (string id in new[] { "coat-airmail", "coat-comet" })
            {
                Click("Hangar item " + id);
                yield return Wait(0.18f);
                Require(glider.Paint == catalog.ReadPart(id).Paint, "Missing preview of " + id);
                Require(RequireActive("Install selected part").GetComponent<Image>().raycastTarget == false,
                    "An unearned finish was offered for purchase.");
                Require(RequireActive("Install label").GetComponent<TMP_Text>().text.Contains("0/8"),
                    "The collection condition was not shown.");
                Capture("02-" + id);
            }

            coatings.verticalNormalizedPosition = 1f;
            yield return null;
            Click("Hangar item coat-coral");
            Require(glider.Paint == catalog.ReadPart("coat-coral").Paint, "Coating preview did not repaint the model.");
            Click("Install selected part");

            Capture("02-hangar-paint");
            Click("Hangar tab 2");
            yield return null;
            Click("Hangar item wing-gull");
            yield return Wait(0.18f);
            Capture("02-hangar-gull");
            Click("Hangar item wing-thermal");
            ValidateModel(catalog, glider, "wing-thermal");
            Click("Install selected part");
            yield return Wait(0.24f);
            Capture("02-hangar-wings");

            Click("Hangar tab 3");
            yield return null;
            RequireActive("Hangar catalog 3");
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
            yield return Wait(0.24f);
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

        private static void ValidateClimbIndicator()
        {
            EndlessView view = RequireActive("Flight HUD").GetComponentInParent<EndlessView>();
            Image arrow = RequireActive("Climb arrow").GetComponent<Image>();
            TMP_Text rate = RequireActive("Climb rate").GetComponent<TMP_Text>();
            Require(arrow.sprite != null, "The altimeter arrow is missing.");
            HangarProgress progress = new HangarProgress();
            view.Render(CreateVerticalFrame(progress, 4f));
            Require(arrow.enabled && arrow.transform.localRotation * Vector3.up == Vector3.up &&
                arrow.color == rate.color && rate.color.g > rate.color.r && rate.text == "+4 м/с",
                "Climbing must show an upward arrow and a matching positive rate.");

            view.Render(CreateVerticalFrame(progress, -4f));
            Require(arrow.enabled && arrow.transform.localRotation * Vector3.up == Vector3.down &&
                arrow.color == rate.color && rate.color.r > rate.color.g && rate.text == "−4 м/с",
                "Descending must show a red downward arrow and a matching negative rate.");

            view.Render(CreateVerticalFrame(progress, -0.2f));
            Require(arrow.enabled == false && rate.text == "0 м/с", "Level flight must not show a signed zero.");
        }

        private static RunFrame CreateVerticalFrame(HangarProgress progress, float speed)
        {
            System.Numerics.Vector3 velocity = new(0f, speed, 40f);
            GlideState glide = new(default, velocity, System.Numerics.Vector3.UnitZ,
                System.Numerics.Vector3.UnitY, 0f, velocity.Z, 0f);
            return new RunFrame(RunPhase.Flying, progress, glide);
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
            Require(pause.rect.width > 140f && RequireActive("Pause label").GetComponent<TMP_Text>().text == "ПАУЗА",
                "The HUD has no prominent labeled pause control.");
            RectTransform wallet = RequireActive("Coin instrument").GetComponent<RectTransform>();
            Vector3 walletPosition = hud.InverseTransformPoint(wallet.TransformPoint(wallet.rect.center));
            Require(walletPosition.x > hud.rect.center.x && walletPosition.y < pausePosition.y &&
                walletPosition.y > hud.rect.center.y, "The coin counter is not directly below the pause control.");
            Transform velocity = instruments.Find("Velocity");
            Transform altitude = instruments.Find("Altitude");
            Require(Mathf.Abs(velocity.localPosition.y - altitude.localPosition.y) >
                Mathf.Abs(velocity.localPosition.x - altitude.localPosition.x), "The instruments are not vertical.");
            Require(wallet.parent == pause.parent && Mathf.Abs(walletPosition.x - pausePosition.x) < 1f,
                "The pause key and wallet no longer share the same console centerline.");
            Require(FindActive("Toggle wings") == null, "A separate wing button still intercepts touch.");
            Require(RequireActive("Distance label").GetComponent<TMP_Text>().text == "РАССТОЯНИЕ",
                "The distance annotation includes extra content.");
            for (int i = 1; i <= CoinStreak.Target; i++)
            {
                RequireActive("Streak lamp " + i);
            }

            ValidateFlightFonts();
            RequireActive("Airspeed dial");
            RequireActive("Altimeter dial");
            RequireActive("Climb rate");
            Require(FindActive("Artificial horizon") == null, "The removed attitude display is still active.");
            RequireActive("Flight steering");
        }

        private static void ValidateFlightFonts()
        {
            TMP_FontAsset display = RequireActive("Velocity value").GetComponent<TMP_Text>().font;
            TMP_FontAsset labels = RequireActive("Velocity label").GetComponent<TMP_Text>().font;
            Require(display != labels, "The label and instrument fonts should be distinct.");
            const string Alphabet = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯABCDEFGHIJKLMNOPQRSTUVWXYZ";
            string sample = Alphabet + Alphabet.ToLowerInvariant() + "0123456789";
            foreach (char symbol in sample)
            {
                Require(display.sourceFontFile.HasCharacter(symbol) && labels.sourceFontFile.HasCharacter(symbol),
                    "The instrument fonts are missing " + symbol);
            }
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

        private void Capture(string name, Canvas passage = null, int width = Width, int height = Height)
        {
            Camera camera = Camera.main;
            Require(camera != null, "The current scene has no main camera.");
            GameObject canvasObject = RequireActive("Mobile interface");
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            EndlessView view = canvas.GetComponentInParent<EndlessView>();
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            Texture2D image = new(width, height, TextureFormat.RGB24, false);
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
                camera.aspect = (float)width / height;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 0.15f;
                view.FitViewport(new Vector2Int(width, height), new Rect(0f, 0f, width, height));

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
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                ValidatePixels(image, name);
                File.WriteAllBytes(Path.Combine(_output, name + ".png"), image.EncodeToPNG());
                Debug.Log($"Captured {name} at {width}x{height}.");
            }
            finally
            {
                canvas.worldCamera = null;
                canvas.planeDistance = previousDistance;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                view.FitViewport(new Vector2Int(Screen.width, Screen.height), Screen.safeArea);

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

        private static Material ValidateThermalFlow()
        {
            GameObject vortices = RequireActive("Thermal vortices");
            Mesh mesh = vortices.GetComponent<MeshFilter>().sharedMesh;
            Require(mesh != null && mesh.vertexCount > 0, "The vortex mesh is empty.");
            Vector3 extent = mesh.bounds.size;
            float depth = (LandscapeLayout.AnchorsPerChunk - 1) * LandscapeLayout.RouteSpacing;
            Require(extent.x >= 2f * ThermalVolume.RadiusX && extent.y >= ThermalVolume.Height &&
                extent.z >= depth + 2f * ThermalVolume.RadiusZ, "Culling bounds cut into a lift volume.");

            Material flow = vortices.GetComponent<MeshRenderer>().sharedMaterial;
            Require(flow != null && flow.shader.isSupported && flow.HasProperty("_FlowTime"),
                "The animated thermal shader is unavailable.");
            Vector4 size = flow.GetVector("_FlowSize");
            Require(size.x == ThermalVolume.RadiusX && size.y == ThermalVolume.RadiusZ &&
                size.z == ThermalVolume.Height, "The visible vortex no longer matches the lift volume.");
            return flow;
        }

        private static void ValidateFlightShaders()
        {
            string[] names =
            {
                "CanyonSky", "CloudPrint", "GliderPaint", "EndlessLandscape", "FlightWeather",
                "ImpactPlume", "ImpactParticles", "WingTrace", "ThermalFlow", "CelDepthInk"
            };

            foreach (string name in names)
            {
                string path = "Assets/WarmFront/Art/Shaders/" + name + ".shader";
                Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                Require(shader != null && shader.isSupported && ShaderUtil.ShaderHasError(shader) == false,
                    "Unable to render the flight shader " + name);
            }
        }

        private static void ValidateDaylight(EndlessLandscape landscape, float start)
        {
            Vector3 position = new Vector3(0f, 108f, 0f);
            float noon = Mathf.Repeat(0.25f - start, 1f) * FlightDaylight.Period;
            landscape.Advance(position, noon);
            Vector4 day = Shader.GetGlobalVector("_WFOrbit");
            float sunlight = RenderSettings.sun.intensity;
            landscape.Advance(position, noon + 0.5f * FlightDaylight.Period);
            Vector4 night = Shader.GetGlobalVector("_WFOrbit");
            float moonlight = RenderSettings.sun.intensity;
            Require(day.y > 0.99f && night.y < -0.99f, "The moon and sun did not trade places.");
            Require(moonlight > sunlight * 0.7f && moonlight < sunlight, "Night lighting is outside its range.");
            landscape.Advance(position, noon + FlightDaylight.Period);
            Require((Shader.GetGlobalVector("_WFOrbit") - day).sqrMagnitude < 0.00001f,
                "The orbital cycle did not return to noon.");
        }

        private void CaptureBiomes(GliderDisplay glider)
        {
            GameObject pause = RequireActive("Paused flight");
            EndlessLandscape landscape = Object.FindAnyObjectByType<EndlessLandscape>();
            Require(landscape != null, "The flight scene has no procedural landscape.");
            Camera camera = Camera.main;
            Require(camera != null, "The flight scene has no camera.");

            Transform craft = glider.transform;
            Vector3 position = craft.position;
            Quaternion attitude = craft.rotation;
            Vector3 cameraPosition = camera.transform.position;
            Quaternion cameraPose = camera.transform.rotation;
            pause.SetActive(false);

            try
            {
                LandscapeLayout layout = new LandscapeLayout(LandscapeSeed);
                landscape.Begin(layout);
                float origin = FlightDaylight.ReadStartPhase(layout);
                ValidateDaylight(landscape, origin);
                Dictionary<string, float> phases = new Dictionary<string, float>
                {
                    { "Mountains", 0.21f },
                    { "Fields", 0.18f },
                    { "Ocean", 0.46f },
                    { "Glacier", 0.73f },
                    { "Mesa", 0.035f },
                    { "Harbor", 0.80f },
                    { "Blossom", 0.15f },
                    { "Caldera", 0.57f }
                };

                HashSet<string> visited = new HashSet<string>();
                for (int i = 0; i < layout.BiomeCount; i++)
                {
                    int chunk = i * LandscapeLayout.ChunksPerRegion;
                    string name = layout.GetBiome(chunk).Name;
                    Require(visited.Add(name), "Repeated route region " + name);
                    if (phases.TryGetValue(name, out float phase) == false)
                    {
                        phase = 0.25f;
                    }

                    float time = Mathf.Repeat(phase - origin, 1f) * FlightDaylight.Period;
                    Vector3 point = layout.GetRoute(chunk * LandscapeLayout.ChunkLength + 15f);
                    point.y = Mathf.Max(119f, point.y + 13f);
                    point.x += 7f;
                    CaptureBiome("region-" + name, point, time, landscape, craft, camera);
                    if (layout.GetBiome(chunk).IsFault)
                    {
                        Vector3 pass = layout.GetFaultPass(chunk);
                        Vector3 approach = layout.GetFaultApproach(chunk, pass.z - 78f);
                        CaptureBiome("09-fault", approach, time, landscape, craft, camera);
                    }

                    if (name == "Fields" || name == "Ocean" || name == "Caldera")
                    {
                        Vector3 source = layout.GetLiftCenter(chunk * LandscapeLayout.AnchorsPerChunk + 1);
                        Vector3 descent = source - Vector3.forward * 114f;
                        descent.y = 77f;
                        CaptureBiome("source-" + name, descent, time, landscape, craft, camera, -0.26f);
                    }

                    if (name != "Ocean")
                    {
                        continue;
                    }

                    float[] hours = { 0.026f, 0.25f, 0.47f, 0.75f };
                    string[] skies = { "15-dawn", "16-day", "17-sunset", "18-night" };
                    for (int j = 0; j < hours.Length; j++)
                    {
                        float hour = Mathf.Repeat(hours[j] - origin, 1f) * FlightDaylight.Period;
                        CaptureBiome(skies[j], point, hour, landscape, craft, camera);
                    }
                }

                CaptureDispatch(landscape, craft, camera);
            }
            finally
            {
                craft.SetPositionAndRotation(position, attitude);
                camera.transform.SetPositionAndRotation(cameraPosition, cameraPose);
                landscape.Advance(position, 0f);
                pause.SetActive(true);
            }
        }

        private void CaptureBiome(string name, Vector3 location, float elapsed, EndlessLandscape landscape,
            Transform craft, Camera camera, float pitch = -0.08f)
        {
            landscape.Advance(location, elapsed);
            Vector3 forward = new Vector3(0f, pitch, 1f).normalized;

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
            _listenerLevel = AudioListener.volume;
            if (UnityEngine.Application.isBatchMode)
            {
                AudioListener.volume = 0f;
            }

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
            _touchscreen.MakeCurrent();
            InputSystem.QueueStateEvent(_touchscreen, new TouchState
            {
                touchId = _touchId,
                phase = phase,
                position = position,
                delta = delta,
                pressure = 1f
            });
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
                AudioListener.volume = _listenerLevel;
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

            int region = SessionState.GetInt(BackupRegion, -1);
            if (region < 0)
            {
                PlayerPrefs.DeleteKey(FlightDeparture.PreviousRegionKey);
            }
            else
            {
                PlayerPrefs.SetInt(FlightDeparture.PreviousRegionKey, region);
            }

            SessionState.EraseInt(BackupRegion);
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

        private static void ValidateBalloon()
        {
            GameObject target = new GameObject("QA balloon");
            try
            {
                AirTraffic balloon = new AirTraffic(target.transform, Vector3.zero, 0f, 0f, 0f);
                Vector3 approach = Vector3.forward * 20f;
                Vector3 basket = Vector3.down * 19.2f;
                Vector3 edge = Vector3.right * 12f;
                Require(balloon.TryHit(-approach, approach, 0.79f, out _), "No envelope contact.");
                Require(balloon.TryHit(basket - approach, basket + approach, 0.79f, out _), "No basket contact.");
                Require(balloon.TryHit(edge - approach, edge + approach, 0.32f, out _) == false,
                    "A wing grazing the paint of the balloon collided.");
                Vector3 gap = Vector3.down * 15.8f;
                Require(balloon.TryHit(gap - approach, gap + approach, 0.79f, out _) == false,
                    "The ropes above the basket blocked the glider.");
            }
            finally
            {
                Object.Destroy(target);
            }
        }

        private static void ValidateRotor()
        {
            GameObject target = new GameObject("QA wind rotor");
            try
            {
                WindRotor rotor = new WindRotor(target.transform, Vector3.zero, 0f, 60f);
                Vector3 point = Vector3.up * 25f;
                Vector3 approach = Vector3.forward * 3f;
                rotor.Advance(0f);
                Require(rotor.TryHit(point - approach, point + approach, 0.6f, out float fraction)
                    && fraction > 0f && fraction < 1f, "A swept blade contact was missed.");
                Vector3 edge = Vector3.up * (WindRotor.Length - 1f);
                Require(rotor.TryHit(edge - approach, edge + approach, 0.6f, out _) == false,
                    "The painted blade tip must allow near misses.");
                rotor.Advance(1f);
                Require(rotor.TryHit(point - approach, point + approach, 0.6f, out _) == false,
                    "The opening between turbine blades was blocked.");
            }
            finally
            {
                Object.Destroy(target);
            }
        }

        private static void ValidateCrossings()
        {
            EndlessLandscape landscape = Object.FindAnyObjectByType<EndlessLandscape>();
            LandscapeLayout layout = new LandscapeLayout(LandscapeSeed);
            int crossings = 0;
            for (int chunk = 0; chunk < layout.BiomeCount * LandscapeLayout.ChunksPerRegion; chunk++)
            {
                FlightBiome biome = layout.GetBiome(chunk);
                if (biome.Crossing == 0f)
                {
                    continue;
                }

                crossings++;
                Vector3 deck = layout.GetCrossing(chunk);
                Vector3 main = layout.GetRoute(deck.z);
                Vector3 bonus = layout.GetBonusPoint(chunk, 0f);
                landscape.Advance(main, 0f);
                Require(HasFaultCollision(landscape, deck, 0f), "The crossing has no collision surface.");
                Require(HasFaultCollision(landscape, main, 0f) == false, "The main crossing is blocked.");
                Require(HasFaultCollision(landscape, bonus, 0f) == false, "The bonus crossing is blocked.");
                Require((main.y - deck.y) * (bonus.y - deck.y) < 0f, "Both routes pass on the same side.");
                Require(landscape.Collect(bonus, bonus) > 0, "The bonus passage does not pay out.");
                Require(landscape.Collect(bonus, bonus) == 0, "A pickup paid out twice.");
            }

            Require(crossings == 4, "Expected two bridges and two mesa crossings.");
            Debug.Log("Bridge, sandstone crossings and bonus pickup paths verified.");
        }

        private static void ValidateFaultPass()
        {
            const int CanyonChunk = 0;
            EndlessLandscape landscape = Object.FindAnyObjectByType<EndlessLandscape>();
            Require(landscape != null, "The flight scene has no procedural landscape.");
            LandscapeLayout layout = new(LandscapeSeed);
            Vector3 pass = layout.GetFaultPass(CanyonChunk);
            landscape.Begin(layout);

            Require(HasFaultCollision(landscape, pass, 0f) == false, "The generated fault center is obstructed.");
            for (int side = -1; side <= 1; side += 2)
            {
                const float Wing = LandscapeLayout.FaultHalfWidth - 1.9f;
                const float Wall = LandscapeLayout.FaultHalfWidth + 4f;
                Require(HasFaultCollision(landscape, pass, side * Wing) == false,
                    "The open wing cannot clear the mountain gap.");
                Require(HasFaultCollision(landscape, pass, side * Wall), "The fault wall has no collision.");
                Require(HasFaultCollision(landscape, pass + Vector3.up * (side * 10f), 0f) == false,
                    "The fault does not allow altitude corrections.");
            }

            ValidateFaultTrail(pass);
            Debug.Log("Mountain gap verified with open wings, vertical corrections and solid walls.");
        }

        private static void ValidateFaultTrail(Vector3 pass)
        {
            const int FaultTrailCount = LandscapePickups.FaultTrailCount;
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
            const float MaximumSlope = 0.34f;
            for (int index = first + 1; index < tokens.Count; index++)
            {
                Vector3 segment = tokens[index] - tokens[index - 1];
                Require(segment.z > 0f && Mathf.Abs(segment.x) < segment.z * MaximumSlope,
                    "The fault trail demands a course outside the glider's lateral range.");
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
            if (name.StartsWith("region-", StringComparison.Ordinal))
            {
                FlightContrastChecks.Validate(name, pixels, image.width, image.height);
            }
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
