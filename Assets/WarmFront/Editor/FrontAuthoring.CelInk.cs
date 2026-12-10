using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private static void ConfigureCelInk()
        {
            Material ink = CreateMaterial("Scene ink contours", "Hidden/WarmFront/Cel Depth Ink");
            ink.SetColor("_InkColor", Swatch("111b1f"));
            ink.SetFloat("_Strength", 0.94f);
            ink.SetFloat("_PixelWidth", 1.15f);
            AddInkFeature("Assets/Settings/PC_Renderer.asset", ink);
            AddInkFeature("Assets/Settings/Mobile_Renderer.asset", ink);
        }

        private static void AddInkFeature(string path, Material material)
        {
            UniversalRendererData renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (renderer == null)
            {
                throw new System.InvalidOperationException("Missing the URP renderer at " + path + ".");
            }

            FullScreenPassRendererFeature contour = null;
            foreach (ScriptableRendererFeature feature in renderer.rendererFeatures)
            {
                if (feature is FullScreenPassRendererFeature pass && pass.name == "Cel scene contours")
                {
                    contour = pass;
                    break;
                }
            }

            if (contour == null)
            {
                contour = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                contour.name = "Cel scene contours";
                AssetDatabase.AddObjectToAsset(contour, renderer);
                renderer.rendererFeatures.Add(contour);
            }

            contour.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
            contour.requirements = ScriptableRenderPassInput.Depth;
            contour.fetchColorBuffer = false;
            contour.passIndex = 0;
            contour.passMaterial = material;
            contour.SetActive(true);
            EditorUtility.SetDirty(contour);
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssets();

            SerializedObject document = new(renderer);
            SerializedProperty map = document.FindProperty("m_RendererFeatureMap");
            map.arraySize = renderer.rendererFeatures.Count;
            for (int index = 0; index < renderer.rendererFeatures.Count; index++)
            {
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(renderer.rendererFeatures[index], out _, out long id);
                map.GetArrayElementAtIndex(index).longValue = id;
            }

            document.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
