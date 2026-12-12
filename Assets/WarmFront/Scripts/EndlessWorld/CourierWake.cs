using UnityEngine;
using UnityEngine.Rendering;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public class CourierWake
    {
        private const int Capacity = 68;
        private const float NearSea = 43f;

        private readonly Transform _hull;
        private readonly TrailRenderer[] _traces = new TrailRenderer[2];
        private readonly ParticleSystem.Particle[] _drops = new ParticleSystem.Particle[Capacity];
        private readonly ParticleSystem _plume;
        private CourierKind _kind;
        private bool _isTrailing;
        private bool _isSpraying;

        public CourierWake(Transform parent)
        {
            _hull = parent;
            Material ribbon = Resources.Load<Material>("CourierTrace");
            for (int index = 0; index < _traces.Length; index++)
            {
                GameObject trail = new GameObject("Courier wake");
                trail.transform.SetParent(parent, false);
                TrailRenderer trace = trail.AddComponent<TrailRenderer>();
                trace.sharedMaterial = ribbon;
                trace.time = 0.62f;
                trace.minVertexDistance = 1.15f;
                trace.shadowCastingMode = ShadowCastingMode.Off;
                trace.receiveShadows = false;
                trace.emitting = false;
                trace.startWidth = 0.21f;
                trace.endWidth = 0.86f;
                trace.startColor = new Color(0.94f, 0.95f, 0.99f, 0.69f);
                trace.endColor = new Color(0.86f, 0.94f, 0.99f, 0f);
                _traces[index] = trace;
            }

            GameObject mist = new GameObject("Prop wash");
            mist.transform.SetParent(parent, false);
            _plume = mist.AddComponent<ParticleSystem>();
            _plume.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _plume.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Capacity;
            ParticleSystem.EmissionModule emission = _plume.emission;
            emission.enabled = false;
            ParticleSystemRenderer renderer = mist.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("CourierMist");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void Begin(CourierKind kind)
        {
            _kind = kind;
            _isTrailing = false;
            _isSpraying = false;
            _plume.Clear();
            _plume.gameObject.SetActive(kind == CourierKind.Floatplane || kind == CourierKind.Helicopter);
            float offset = 0.76f;
            switch (kind)
            {
                case CourierKind.Floatplane:
                    offset = 2.11f;
                    break;

                case CourierKind.Airship:
                    offset = 4.35f;
                    break;

                case CourierKind.Racer:
                    offset = 7.59f;
                    break;
            }

            for (int index = 0; index < _traces.Length; index++)
            {
                TrailRenderer trace = _traces[index];
                trace.Clear();
                trace.emitting = false;
                trace.enabled = kind != CourierKind.Helicopter && kind != CourierKind.Balloon;
                trace.transform.localPosition = new Vector3(offset * (2 * index - 1), -0.46f, -2.18f);
            }
        }

        public void Draw(float time)
        {
            if (_isTrailing == false && _traces[0].enabled)
            {
                _isTrailing = true;
                foreach (TrailRenderer trace in _traces)
                {
                    trace.Clear();
                    trace.emitting = true;
                }
            }

            bool isRotor = _kind == CourierKind.Helicopter;
            Vector3 center = _hull.position;
            if (isRotor == false && (_kind != CourierKind.Floatplane || center.y > NearSea))
            {
                if (_isSpraying)
                {
                    _plume.Clear();
                    _isSpraying = false;
                }

                return;
            }

            _isSpraying = true;
            for (int index = 0; index < Capacity; index++)
            {
                float t = Mathf.Repeat(time * 1.13f + index * 0.618f, 1f);
                float angle = time * 5.84f + index * 2.29f;
                float alpha = 4f * t * (1f - t);
                Vector3 point;
                if (isRotor)
                {
                    float radius = 4.5f + t * 7.2f;
                    point = center + new Vector3(radius * Mathf.Cos(angle), 0.67f - 19f * t,
                        radius * Mathf.Sin(angle));
                    alpha *= 0.53f;
                }
                else
                {
                    float side = index % 2 * 2f - 1f;
                    point = center + new Vector3(side * (2f + 12.6f * t + Mathf.Cos(angle)),
                        0f, -29f * t + Mathf.Sin(angle) * 2.7f);
                    point.y = 0.8f + alpha * (index % 7 + 1.9f);
                    alpha *= Mathf.InverseLerp(NearSea, 25f, center.y);
                }

                _drops[index].position = point;
                _drops[index].startColor = new Color(0.88f, 0.98f, 1f, alpha);
                _drops[index].startSize = 0.8f + 1.45f * alpha;
                _drops[index].startLifetime = 1f;
                _drops[index].remainingLifetime = 1f - t;
            }

            _plume.SetParticles(_drops, Capacity);
        }
    }
}
