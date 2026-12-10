using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private const string Root = "Assets/WarmFront";

        [MenuItem("Warm Front/Regenerate Portrait Scenes")]
        public static void Generate()
        {
            new FrontAuthoring().WriteEndlessScenes();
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

        private void SetupEnvironment(Transform parent)
        {
            string skyPath = Root + "/Art/World/Canyon sky.mat";
            Material sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                throw new System.InvalidOperationException("Missing the canyon sky material.");
            }

            RenderSettings.skybox = sky;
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
