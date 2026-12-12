using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WarmFront.Endless.Unity;
using WarmFront.EndlessWorld;
using WarmFront.Presentation.Endless;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private const string MenuPath = Root + "/Scenes/MainMenu.unity";
        private const string FlightPath = Root + "/Scenes/EndlessFlight.unity";
        private const string EndlessAudioPath = Root + "/Art/Audio/Endless/";

        private void WriteEndlessScenes()
        {
            FleetCatalogAsset catalog = AuthorFleet();
            ConfigureCelInk();
            WriteMenu(catalog);
            WriteEndlessFlight(catalog);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuPath, true),
                new EditorBuildSettingsScene(FlightPath, true)
            };

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.defaultScreenWidth = 720;
            PlayerSettings.defaultScreenHeight = 1280;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;

            EditorSceneManager.OpenScene(MenuPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Warm Front menu and endless flight authored.");
        }

        private void WriteMenu(FleetCatalogAsset catalog)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform root = new GameObject("Paper Flight Lab").transform;

            RenderSettings.fog = false;
            Transform sun = CreateGroup("Window light", root, Vector3.zero);
            sun.rotation = Quaternion.Euler(38f, 145f, 18f);
            Light lamp = sun.gameObject.AddComponent<Light>();
            lamp.type = LightType.Directional;
            lamp.shadows = LightShadows.None;
            RenderSettings.sun = lamp;

            Transform view = CreateGroup("Stationery Camera", root, new Vector3(0f, 0f, -14f));
            view.gameObject.tag = "MainCamera";
            Camera camera = view.gameObject.AddComponent<Camera>();
            Material morning = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Art/World/Alpine Morning.mat");
            if (morning == null)
            {
                throw new System.InvalidOperationException("The main menu panorama is missing.");
            }

            RenderSettings.skybox = morning;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = Swatch("80c5d8");
            camera.orthographic = true;
            camera.orthographicSize = 5.2f;
            camera.farClipPlane = 45f;
            camera.allowHDR = false;
            view.gameObject.AddComponent<AudioListener>();

            Transform display = CreateGroup("Paper gliders", root, Vector3.zero);
            AddPaperGlider(display, "Coral paper", "f0654d", "a32b25", 0.06f, 1.59f, 0.42f, 0.87f);
            AddPaperGlider(display, "Blue paper", "28bada", "146785", 0.42f, 1.51f, -0.75f, 0.66f);
            AddPaperGlider(display, "Gold paper", "f6bf46", "a96e28", 0.73f, 1.91f, -0.47f, 0.53f);

            Transform backdrop = AuthorHangar(root);
            Transform aircraft = CreateGroup("Hangar glider", root, new Vector3(0f, 1.05f, 2.2f));
            GliderDisplay glider = aircraft.gameObject.AddComponent<GliderDisplay>();
            glider.transform.localScale = Vector3.one * 0.40f;
            glider.gameObject.AddComponent<HangarTurntable>();
            glider.gameObject.SetActive(false);

            Transform presentation = CreateGroup("Menu composition", root, Vector3.zero);
            EndlessView ui = CreateEndlessView(presentation, true);
            FlightAudio audio = CreateFlightAudio(presentation, true);
            EndlessSceneScope scope = presentation.gameObject.AddComponent<EndlessSceneScope>();
            scope.SetUp(ui, audio, glider, catalog, AuthorTransition());
            scope.SetUpMenu(display.gameObject, backdrop);
            SaveEndlessScene(scene, MenuPath);
        }

        private void WriteEndlessFlight(FleetCatalogAsset catalog)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform root = new GameObject("Endless Flight").transform;
            SetupEnvironment(root);
            RenderSettings.fogColor = Swatch("bcded5");
            RenderSettings.fogDensity = 0.00072f;
            RenderSettings.sun.shadows = LightShadows.None;

            Transform terrain = CreateGroup("Procedural landscape", root, Vector3.zero);
            EndlessLandscape landscape = terrain.gameObject.AddComponent<EndlessLandscape>();
            Material world = CreateMaterial("Endless Terrain", "WarmFront/Endless Landscape");
            world.SetColor("_HazeColor", Swatch("b5d5dc"));
            world.SetFloat("_HazeDensity", 0.00128f);
            Sprite cloud = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/World/Print Cloud.asset");
            Material cloudPrint = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Art/Materials/Horizon Cloud Print.mat");
            landscape.SetUp(world, cloud, cloudPrint);

            Transform rig = CreateGroup("Flight rigidbody", root, new Vector3(0f, 108f, 0f));
            Rigidbody body = rig.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            CapsuleCollider hull = rig.gameObject.AddComponent<CapsuleCollider>();
            hull.direction = 2;
            hull.radius = 0.79f;
            hull.height = 5.85f;
            ArcadeFlightMotor motor = rig.gameObject.AddComponent<ArcadeFlightMotor>();
            motor.SetUp(body);
            Transform aircraft = CreateGroup("Flight glider", rig, Vector3.zero);
            GliderDisplay glider = aircraft.gameObject.AddComponent<GliderDisplay>();
            Camera camera = AddFlightCamera(root);
            camera.transform.position = new Vector3(0f, 113.4f, -22.2f);
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 2200f;
            camera.useOcclusionCulling = false;
            FlightChaseCamera chase = camera.gameObject.AddComponent<FlightChaseCamera>();
            chase.SetUp(camera, AddAirSpeedTraces(camera.transform));

            Transform presentation = CreateGroup("Flight composition", root, Vector3.zero);
            FlightImpact impact = BuildImpact(root);
            EndlessView ui = CreateEndlessView(presentation, false);
            FlightAudio audio = CreateFlightAudio(presentation, false);
            EndlessSceneScope scope = presentation.gameObject.AddComponent<EndlessSceneScope>();
            scope.SetUp(ui, audio, glider, catalog, AuthorTransition());
            scope.SetUpFlight(landscape, chase, impact, motor);
            SaveEndlessScene(scene, FlightPath);
        }

        private static void SaveEndlessScene(Scene scene, string path)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene, path) == false)
            {
                throw new System.InvalidOperationException("Could not save " + path);
            }
        }

        private static EndlessView CreateEndlessView(Transform parent, bool isMenu)
        {
            GameObject eventSystem = CreateGroup("Touch and pointer routing", parent, Vector3.zero).gameObject;
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();
            EndlessView view = parent.gameObject.AddComponent<EndlessView>();
            view.SetUp(isMenu);
            return view;
        }

        private static FlightAudio CreateFlightAudio(Transform parent, bool isMenu)
        {
            AudioSource wind = AddVoice(parent, "Airflow");
            AudioSource feedback = AddVoice(parent, "Flight feedback");
            wind.loop = true;
            wind.volume = 0f;
            wind.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Art/Audio/Airflow.wav");
            AudioClip[] tracks =
            {
                LoadEndlessAudio("Beyond the Ridge.ogg"),
                LoadEndlessAudio("Canyon Run.ogg"),
                LoadEndlessAudio("Harbor Lights.ogg"),
                LoadEndlessAudio("Salt Spray.ogg"),
                LoadEndlessAudio("Lift Off.ogg"),
                LoadEndlessAudio("Thermal Waltz.ogg")
            };

            AudioClip coin = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Art/Audio/Coin Chime.wav");
            FlightAudio audio = parent.gameObject.AddComponent<FlightAudio>();
            AudioClip pass = AssetDatabase.LoadAssetAtPath<AudioClip>(TransitionArt + "Propeller Flyby.wav");
            audio.SetUp(wind, feedback, tracks, coin, LoadEndlessAudio("Impact.wav"), pass, isMenu);
            return audio;
        }

        private static AudioSource AddVoice(Transform parent, string name)
        {
            AudioSource voice = CreateGroup(name, parent, Vector3.zero).gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            voice.priority = 128;
            return voice;
        }

        private static AudioClip LoadEndlessAudio(string name)
        {
            string path = EndlessAudioPath + name;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
            {
                throw new System.InvalidOperationException("Missing audio " + path);
            }

            return clip;
        }
    }
}
