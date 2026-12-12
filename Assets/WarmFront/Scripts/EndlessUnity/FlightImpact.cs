using UnityEngine;
using WarmFront.EndlessWorld;

namespace WarmFront.Endless.Unity
{
    public class FlightImpact : MonoBehaviour
    {
        private const float FragmentLifetime = 1.65f;
        private const float IgnitionTime = 0.045f;
        private const int WingCount = 2;
        private const float PlumeClearance = 2.6f;

        [SerializeField] private ParticleSystem _flash;
        [SerializeField] private ParticleSystem _dust;
        [SerializeField] private MeshRenderer[] _fragments;

        private readonly int _lightId = Shader.PropertyToID("_WFImpact");
        private readonly int _ageId = Shader.PropertyToID("_Age");
        private Vector3[] _velocities;
        private Vector3[] _turns;
        private Mesh _shape;
        private Material _fire;
        private Transform _plume;
        private Vector3 _lightOrigin;
        private float _age = FragmentLifetime;

        private void Awake()
        {
            _velocities = new Vector3[_fragments.Length];
            _turns = new Vector3[_fragments.Length];
            _shape = new ImpactMesh().Create();
            _fire = new Material(Resources.Load<Material>("WarmFrontImpactPlume"));
            _plume = AirspaceModel.Place(transform, _shape, _fire);
            _plume.gameObject.SetActive(false);

            ParticleSystem.MainModule sparks = _flash.main;
            sparks.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.39f);
            ParticleSystemRenderer streaks = _flash.GetComponent<ParticleSystemRenderer>();
            streaks.renderMode = ParticleSystemRenderMode.Stretch;
            streaks.velocityScale = 0.055f;
            streaks.lengthScale = 1.4f;
        }

        private void OnDestroy()
        {
            Shader.SetGlobalVector(_lightId, Vector4.zero);
            Destroy(_fire);
            Destroy(_shape);
        }

        public void SetUp(ParticleSystem flash, ParticleSystem dust, MeshRenderer[] fragments)
        {
            _flash = flash;
            _dust = dust;
            _fragments = fragments;
        }

        public void Burst(Vector3 location, Vector3 velocity, GliderDisplay glider, Transform observer)
        {
            _age = IgnitionTime;
            Vector3 center = Vector3.Lerp(glider.transform.position, location, 0.15f);
            center += observer.rotation * new Vector3(0f, 0.65f, -2.15f);
            center.y = Mathf.Max(2f, center.y);
            _lightOrigin = center;
            float energy = Mathf.InverseLerp(16f, 70f, velocity.magnitude);
            float scale = ReadClearance(observer.position, center);
            Vector3 visible = Vector3.Lerp(observer.position, center, scale);
            _plume.SetPositionAndRotation(visible, observer.rotation);
            _plume.localScale = Vector3.one * (Mathf.Lerp(0.94f, 1.14f, energy) * scale);
            Illuminate();
            _plume.gameObject.SetActive(true);
            _flash.transform.position = visible;
            _dust.transform.position = center + Vector3.forward * 1.2f;
            _flash.Play();
            _dust.Play();
            _flash.Emit(24);
            _dust.Emit(7);

            EjectWing(glider, 0, -1f);
            EjectWing(glider, 1, 1f);
            ScatterShards(center, glider.Paint, energy);
        }

        public void Advance(float seconds)
        {
            if (_age >= FragmentLifetime)
            {
                return;
            }

            _age += seconds;
            if (_age >= FragmentLifetime)
            {
                Clear();
                return;
            }

            Illuminate();
            float wingScale = Mathf.Exp(-seconds * 0.45f);
            float shardScale = Mathf.Exp(-seconds * 1.33f);
            for (int index = 0; index < _fragments.Length; index++)
            {
                Transform part = _fragments[index].transform;
                _velocities[index] += Vector3.down * (25f * seconds);
                part.position += _velocities[index] * seconds;
                part.Rotate(_turns[index] * seconds, Space.Self);
                if (index < WingCount)
                {
                    part.localScale *= wingScale;
                }
                else
                {
                    part.localScale *= shardScale;
                }
            }
        }

        public void Clear()
        {
            _age = FragmentLifetime;
            Shader.SetGlobalVector(_lightId, Vector4.zero);
            _plume.gameObject.SetActive(false);
            _flash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (MeshRenderer fragment in _fragments)
            {
                fragment.gameObject.SetActive(false);
            }
        }

        private static float ReadClearance(Vector3 eye, Vector3 center)
        {
            Vector3 ray = center - eye;
            float length = ray.magnitude;
            if (length < PlumeClearance || Physics.SphereCast(eye, PlumeClearance, ray / length, out RaycastHit hit,
                    length, EndlessLandscape.TerrainMask, QueryTriggerInteraction.Ignore) == false)
            {
                return 1f;
            }

            return Mathf.Clamp(hit.distance / length, 0.43f, 1f);
        }

        private void Illuminate()
        {
            _fire.SetFloat(_ageId, _age);
            float light = 1f - Mathf.SmoothStep(0f, 1f, _age / 0.69f);
            Vector3 center = _lightOrigin;
            Shader.SetGlobalVector(_lightId, new Vector4(center.x, center.y, center.z, light));
        }

        private void EjectWing(GliderDisplay glider, int index, float side)
        {
            MeshRenderer fragment = _fragments[index];
            glider.CopyWingTo(index, fragment);
            _velocities[index] = new Vector3(8.9f * side, 11.6f - side * 2.85f, -5.3f + side * 1.9f);
            _turns[index] = new Vector3(171f + 84f * side, 98f * side, side * 158f);
            fragment.gameObject.SetActive(true);
        }

        private void ScatterShards(Vector3 center, Material paint, float energy)
        {
            const float GoldenAngle = 2.399963f;
            for (int index = WingCount; index < _fragments.Length; index++)
            {
                float angle = GoldenAngle * index;
                float variation = Mathf.Repeat(index * 0.7548777f, 1f);
                Vector3 scatter = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), -variation * 0.74f);
                float speed = 10f + variation * 13f + energy * 4f;
                _velocities[index] = scatter * speed + Vector3.up * 6.7f;
                _turns[index] = new Vector3(scatter.y, 0.58f - variation, scatter.x) * 430f;
                MeshRenderer fragment = _fragments[index];
                fragment.sharedMaterial = paint;
                Quaternion rotation = Quaternion.Euler(_turns[index]);
                fragment.transform.SetPositionAndRotation(center + scatter * 0.85f, rotation);
                fragment.transform.localScale = Vector3.one * (0.74f + variation * 1.47f);
                fragment.gameObject.SetActive(true);
            }
        }
    }
}
