using UnityEngine;
using UnityEngine.Rendering;

namespace WarmFront.EndlessWorld
{
    public static class AirspaceModel
    {
        public static Transform Place(Transform parent, Mesh mesh, Material material)
        {
            GameObject model = new GameObject(mesh.name);
            model.transform.SetParent(parent, false);
            model.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = model.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return model.transform;
        }
    }
}
