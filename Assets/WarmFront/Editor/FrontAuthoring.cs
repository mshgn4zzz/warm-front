using WarmFront.Infrastructure;
using WarmFront.Presentation.Hud;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private const string Root = "Assets/WarmFront";
        private const string ScenePath = Root + "/Scenes/WarmFront.unity";

        [MenuItem("Warm Front/Regenerate Flight Scene")]
        public static void Generate()
        {
            new FrontAuthoring().WriteScene();
        }

        private static Color Swatch(string hex)
        {
            if (ColorUtility.TryParseHtmlString("#" + hex, out Color color) == false)
            {
                throw new System.ArgumentException("Invalid palette color.", nameof(hex));
            }

            return color;
        }

        private static Transform CreateGroup(string name, Transform parent, Vector3 position)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static Material CreateMaterial(string name, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new System.InvalidOperationException("Missing shader " + shaderName);
            }

            string path = Root + "/Art/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh SaveCraftMesh(Mesh mesh, string fileName)
        {
            string path = Root + "/Art/Aircraft/" + fileName + ".asset";
            Mesh asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (asset == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, asset);
            Object.DestroyImmediate(mesh);
            return asset;
        }

        private static MeshRenderer CreateModel(string name, Transform parent, Vector3 position,
            Mesh mesh, Material material)
        {
            Transform model = CreateGroup(name, parent, position);
            model.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = model.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private static Camera AddFlightCamera(Transform parent)
        {
            Transform anchor = CreateGroup("Flight Camera", parent, new Vector3(0f, 50f, -18f));
            anchor.gameObject.tag = "MainCamera";
            Camera camera = anchor.gameObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 59f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 3300f;
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.allowHDR = true;
            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            cameraData.renderPostProcessing = true;
            anchor.gameObject.AddComponent<AudioListener>();
            return camera;
        }

        private void WriteScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform world = new GameObject("Warm Front").transform;
            SetupEnvironment(world);

            CourseDefinition[] courses = new CourseDefinition[3];
            MeshRenderer[][] courseMarkers = new MeshRenderer[courses.Length][];
            for (int index = 0; index < courses.Length; index++)
            {
                courses[index] = BuildCourse(world, index, out courseMarkers[index]);
            }

            Transform craft = BuildGlider(world, out Transform leftWing, out Transform rightWing);
            Camera camera = AddFlightCamera(world);

            Transform presentation = CreateGroup("Flight Presentation", world, Vector3.zero);
            FlightHud hud = presentation.gameObject.AddComponent<FlightHud>();
            hud.SetCourses(new[] { "Первый подъём", "Коралловый разлом", "Белый уступ" });
            FlightEffects effects = BuildEffects(presentation, courseMarkers);
            FlightSceneScope scope = presentation.gameObject.AddComponent<FlightSceneScope>();
            scope.SetUp(courses, craft, leftWing, rightWing, camera, hud, effects);

            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene, ScenePath) == false)
            {
                throw new System.InvalidOperationException("Could not save Warm Front.");
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Warm Front flight scene authored successfully.");
        }

        private void SetupEnvironment(Transform parent)
        {
            RenderSettings.skybox = BuildCanyonSky();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Swatch("bcded5");
            RenderSettings.fogDensity = 0.00087f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Swatch("a0c8bf");
            RenderSettings.ambientIntensity = 0.67f;

            Transform rig = CreateGroup("Morning Sun", parent, Vector3.zero);
            rig.rotation = Quaternion.Euler(43f, -37f, 0f);
            Light sun = rig.gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Swatch("fff1cf");
            sun.intensity = 1.2f;
            RenderSettings.sun = sun;
            ConfigurePostProcessing(parent);
        }
    }
}
