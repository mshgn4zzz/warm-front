using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class FlightChaseCamera : MonoBehaviour
    {
        private const float ChaseHeight = 5.4f;

        [SerializeField] private Camera _camera;
        [SerializeField] private ParticleSystem _airTraces;

        private Vector3 _course;
        private float _cameraBank;
        private float _travelFov;
        private float _traceClock;
        private float _shakeTime;

        public void SetUp(Camera camera, ParticleSystem airTraces)
        {
            _camera = camera;
            _airTraces = airTraces;
        }

        public void ResetTo(Vector3 location, Vector3 forward, float airframeRadius)
        {
            _shakeTime = 0f;
            _traceClock = 0f;
            _cameraBank = 0f;
            _travelFov = 58f;
            _course = forward.normalized;
            _airTraces.Clear();
            _airTraces.Play();
            Follow(location, forward, forward * 30f, 0f, 30f, airframeRadius, 1f);
        }

        public void Follow(Vector3 location, Vector3 forward, Vector3 velocity, float bank, float speed,
            float airframeRadius, float seconds)
        {
            Vector3 direction = Vector3.Slerp(velocity.normalized, forward, 0.30f);
            float headingResponse = 1f - Mathf.Exp(-seconds * 6.4f);
            _course = Vector3.Slerp(_course, direction, headingResponse).normalized;
            float pace = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(24f, 51f, speed));
            _cameraBank = Mathf.Lerp(_cameraBank, -bank * 0.24f, headingResponse);
            Vector3 up = Quaternion.AngleAxis(_cameraBank * Mathf.Rad2Deg, _course) * Vector3.up;
            Vector3 across = Vector3.Cross(up, _course).normalized;
            _travelFov = Mathf.Lerp(_travelFov, Mathf.Lerp(54f, 78f, pace), headingResponse);
            float portraitAspect = Mathf.Min(_camera.aspect, 9f / 16f);
            float halfViewWidth = Mathf.Tan(_travelFov * Mathf.Deg2Rad * 0.5f) * portraitAspect;
            float framingDistance = airframeRadius * 1.09f / Mathf.Max(0.13f, halfViewWidth);
            float distance = Mathf.Max(Mathf.Lerp(20.8f, 24f, pace), framingDistance);
            Vector3 position = location - _course * distance + Vector3.up * ChaseHeight
                - across * (Mathf.Sin(bank) * 1.65f);
            Vector3 aim = location + _course * 25f + Vector3.up * 3.2f;
            Quaternion look = Quaternion.LookRotation(aim - position, up);
            transform.SetPositionAndRotation(position, look);

            _camera.fieldOfView = _travelFov;
            EmitAirTraces(pace, seconds);
        }

        public void StartImpact()
        {
            _airTraces.Clear();
            _shakeTime = 0.55f;
        }

        public void Shake(float seconds)
        {
            if (_shakeTime <= 0f)
            {
                return;
            }

            _shakeTime = Mathf.Max(0f, _shakeTime - seconds);
            float strength = _shakeTime * _shakeTime * 10f;
            float vibration = _shakeTime * 68f;
            transform.Rotate(Mathf.Sin(vibration) * strength * seconds, 0f,
                Mathf.Cos(vibration) * strength * seconds, Space.Self);
        }

        private void EmitAirTraces(float pace, float seconds)
        {
            _traceClock += Mathf.InverseLerp(0.45f, 1f, pace) * seconds * 22f;
            while (_traceClock >= 1f)
            {
                _traceClock -= 1f;
                float side = Mathf.Sign(Random.Range(-1f, 1f));
                ParticleSystem.EmitParams trace = new()
                {
                    position = new Vector3(side * Random.Range(7f, 12f), Random.Range(-11f, 11f), 28f),
                    velocity = Vector3.back * Mathf.Lerp(54f, 91f, pace),
                    startColor = new Color(0.77f, 0.92f, 0.93f, pace * 0.36f)
                };

                _airTraces.Emit(trace, 1);
            }
        }
    }
}
