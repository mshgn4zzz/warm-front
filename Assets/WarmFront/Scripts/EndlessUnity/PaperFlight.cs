using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace WarmFront.Endless.Unity
{
    public class PaperFlight : MonoBehaviour
    {
        private const float LapSeconds = 4.9f;
        private const float Radius = 3.1f;
        private const float Height = 1.25f;
        private const float Slope = 0.255f;
        private const float EntryPhase = 0.135f;
        private const float Sweep = 0.22f;
        private const int TrailSamples = 24;
        private const float TrailArc = 0.97f;

        [SerializeField] private Transform _port;
        [SerializeField] private Transform _starboard;
        [SerializeField] private Material _vapor;
        [SerializeField] private float _phase;
        [SerializeField] private float _span;
        [SerializeField] private float _lane;

        private readonly Vector3[] _path = new Vector3[TrailSamples];
        private Vector3 _paperScale;
        private LineRenderer _trail;
        private float _enteredAt;

        private void Awake()
        {
            if (_port == null || _starboard == null || _vapor == null)
            {
                throw new InvalidOperationException("The paper glider needs two wing hinges and a vapor material.");
            }

            _paperScale = transform.localScale;
            _trail = gameObject.AddComponent<LineRenderer>();
            _trail.useWorldSpace = true;
            _trail.sharedMaterial = _vapor;
            _trail.positionCount = TrailSamples;
            _trail.shadowCastingMode = ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.startColor = new Color(1f, 1f, 1f, 0.86f);
            _trail.endColor = Color.clear;
            _trail.endWidth = 0.005f;
        }

        private void OnEnable()
        {
            _enteredAt = Time.unscaledTime;
            Fly();
        }

        private void Update()
        {
            Fly();
        }

        public void SetUp(Transform port, Transform starboard, Material vapor, float phase, float span, float lane)
        {
            _port = port;
            _starboard = starboard;
            _vapor = vapor;
            _phase = phase;
            _span = span;
            _lane = lane;
        }

        private Vector3 SampleArc(float angle)
        {
            float sine = Mathf.Sin(angle);
            float x = Radius * sine * (1f - Sweep + Sweep * sine * sine);
            float y = Mathf.Cos(angle) * Height + x * Slope;
            return new Vector3(x, y, 5f + _lane * 0.25f);
        }

        private void Fly()
        {
            float lap = (Time.unscaledTime - _enteredAt) / LapSeconds;
            float angle = (lap + _phase - EntryPhase) * Mathf.PI * 2f;
            Vector3 position = SampleArc(angle);
            Vector3 tangent = SampleArc(angle + 0.01f) - SampleArc(angle - 0.01f);
            Quaternion facing = Quaternion.LookRotation(tangent, Vector3.back);
            float edge = Mathf.InverseLerp(0.52f, 0.99f, Mathf.Abs(Mathf.Sin(angle)));
            float corner = Mathf.SmoothStep(0f, 1f, edge);
            float roll = 46f + 6f * Mathf.Sin(angle * 2f) + corner * 14f;
            transform.SetPositionAndRotation(position, facing * Quaternion.AngleAxis(roll, Vector3.forward));

            float scale = Mathf.Lerp(0.52f, 1.08f, Mathf.Cos(angle) * 0.5f + 0.5f);
            transform.localScale = _paperScale * scale;
            float fold = 12f + corner * 12f * _span;
            _port.localRotation = Quaternion.Euler(0f, 0f, -fold);
            _starboard.localRotation = Quaternion.Euler(0f, 0f, fold);
            DrawTrail(angle, scale);
        }

        private void DrawTrail(float angle, float scale)
        {
            for (int i = 0; i < TrailSamples; i++)
            {
                float offset = TrailArc * i / (TrailSamples - 1);
                _path[i] = SampleArc(angle - offset) + Vector3.forward;
            }

            _trail.startWidth = 0.089f * _paperScale.x * scale;
            _trail.SetPositions(_path);
        }
    }
}
