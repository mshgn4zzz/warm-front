using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WarmFront.Endless.Unity
{
    public class AirRush : IDisposable
    {
        private const int StreamCount = 40;
        private const int Segments = 8;
        private const int Edges = 2;

        private readonly int _flowId = Shader.PropertyToID("_Flow");
        private readonly Material _material;
        private readonly Mesh _surface;
        private readonly MeshRenderer _renderer;
        private float _travel;

        public AirRush(Transform camera)
        {
            Material source = Resources.Load<Material>("WarmFrontAirRush");
            if (source == null || source.shader.isSupported == false)
            {
                throw new InvalidOperationException("The camera airflow material is unavailable.");
            }

            _material = new Material(source);
            _surface = BuildSurface();
            GameObject layer = new GameObject("Camera airflow");
            layer.transform.SetParent(camera, false);
            layer.transform.localPosition = Vector3.forward * 2f;
            layer.AddComponent<MeshFilter>().sharedMesh = _surface;
            _renderer = layer.AddComponent<MeshRenderer>();
            _renderer.enabled = false;
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _renderer.allowOcclusionWhenDynamic = false;
        }

        public void Advance(float intensity, Vector3 velocity, float seconds)
        {
            if (intensity <= 0f)
            {
                Clear();
                return;
            }

            _travel += seconds * (1.55f + 1.65f * intensity);
            float drift = Mathf.Clamp(velocity.x / 185f, -0.18f, 0.18f);
            float rise = Mathf.Clamp(velocity.y / 240f, -0.12f, 0.12f);
            _material.SetVector(_flowId, new Vector4(_travel, intensity, drift, rise));
            _renderer.enabled = true;
        }

        public void Clear()
        {
            _renderer.enabled = false;
            _travel = 0f;
        }

        public void Dispose()
        {
            Object.Destroy(_renderer.gameObject);
            Object.Destroy(_material);
            Object.Destroy(_surface);
        }

        private static Mesh BuildSurface()
        {
            const int StripCount = StreamCount * 2;
            const int VerticesPerStrip = (Segments + 1) * Edges;
            Vector3[] points = new Vector3[StripCount * VerticesPerStrip];
            Vector2[] lanes = new Vector2[points.Length];
            int[] indices = new int[StripCount * Segments * 6];
            int cursor = 0;

            for (int strip = 0; strip < StripCount; strip++)
            {
                int first = strip * VerticesPerStrip;
                Vector2 lane = new Vector2(strip / 2, strip % 2);
                for (int step = 0; step <= Segments; step++)
                {
                    int vertex = first + step * Edges;
                    float t = (float)step / Segments;
                    points[vertex] = new Vector3(t, -1f, 0f);
                    points[vertex + 1] = new Vector3(t, 1f, 0f);
                    lanes[vertex] = lane;
                    lanes[vertex + 1] = lane;
                    if (step == Segments)
                    {
                        break;
                    }

                    indices[cursor++] = vertex;
                    indices[cursor++] = vertex + 1;
                    indices[cursor++] = vertex + 2;
                    indices[cursor++] = vertex + 2;
                    indices[cursor++] = vertex + 1;
                    indices[cursor++] = vertex + 3;
                }
            }

            Mesh mesh = new Mesh
            {
                name = "Airflow ribbons",
                vertices = points,
                uv = lanes,
                triangles = indices,
                bounds = new Bounds(Vector3.zero, Vector3.one * 2f)
            };
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
