using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private const string GradePath = Root + "/Art/Flight Grade.asset";

        private static void ConfigurePostProcessing(Transform world)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(GradePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, GradePath);
            }

            ColorAdjustments grade = ReadOverride<ColorAdjustments>(profile);
            grade.postExposure.Override(0.06f);
            grade.contrast.Override(10f);
            grade.saturation.Override(9f);

            Bloom bloom = ReadOverride<Bloom>(profile);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.21f);
            bloom.scatter.Override(0.58f);
            bloom.maxIterations.Override(4);

            Tonemapping tonemapping = ReadOverride<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.Neutral);

            Volume volume = CreateGroup("Canyon colour and light", world, Vector3.zero)
                .gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
        }

        private static T ReadOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T settings) == false)
            {
                settings = profile.Add<T>();
                AssetDatabase.AddObjectToAsset(settings, profile);
            }

            settings.active = true;
            EditorUtility.SetDirty(settings);
            return settings;
        }
    }
}
