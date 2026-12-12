using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class FlightChaseCamera : MonoBehaviour
    {
        private const float RecoilDuration = 0.62f;
        private const float ExtraViewAngle = 2.4f;
        private const float ExtraDistance = 1.15f;
        private const float ChaseHeight = 5.4f;
        private const float SlowFlightSpeed = 32f;
        private const float FastFlightSpeed = 68f;
        private const float HeadingResponse = 3.9f;
        private const float FramingResponse = 2.8f;
        private const float PitchFollow = 0.17f;
        private const float RollFollow = 0.022f;
        private const float PitchRate = 14f * Mathf.Deg2Rad;
        private const float MaximumLead = 1.1f;

        [SerializeField] private Camera _camera;
        [SerializeField] private ParticleSystem _airTraces;

        private AirRush _rush;
        private Vector3 _course;
        private float _cameraBank;
        private float _lateralLead;
        private float _framingPace;
        private float _rushBlend;
        private float _traceClock;
        private float _shakeTime;
        private Vector3 _impactPosition;
        private Quaternion _impactRotation;
        private float _impactFieldOfView;

        private void OnDestroy()
        {
            _rush?.Dispose();
        }

        public void SetUp(Camera camera, ParticleSystem airTraces)
        {
            _camera = camera;
            _airTraces = airTraces;
        }

        public void ResetTo(Vector3 location, Vector3 forward, float airframeRadius)
        {
            if (_rush == null)
            {
                _rush = new AirRush(transform);
            }

            _shakeTime = 0f;
            _traceClock = 0f;
            _cameraBank = 0f;
            _lateralLead = 0f;
            _framingPace = 0f;
            _rushBlend = 0f;
            _course = forward.normalized;
            _airTraces.Clear();
            _airTraces.Play();
            Follow(location, forward, forward * 30f, 0f, 0f, airframeRadius, 1f);
        }

        public void Follow(Vector3 location, Vector3 forward, Vector3 velocity, float bank, float pressure,
            float airframeRadius, float seconds)
        {
            Vector3 direction = new Vector3(0f, forward.y, forward.z);
            direction.y *= PitchFollow;
            float headingBlend = 1f - Mathf.Exp(-seconds * HeadingResponse);
            float framingBlend = 1f - Mathf.Exp(-seconds * FramingResponse);
            Vector3 course = Vector3.Slerp(_course, direction.normalized, headingBlend);
            _course = Vector3.RotateTowards(_course, course, PitchRate * seconds, 0f).normalized;
            float pace = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SlowFlightSpeed, FastFlightSpeed, velocity.z));
            _cameraBank = Mathf.Lerp(_cameraBank, -bank * RollFollow, framingBlend);
            _framingPace = Mathf.Lerp(_framingPace, pace, framingBlend);
            _rushBlend = Mathf.Lerp(_rushBlend, pressure, framingBlend);
            Vector3 up = Quaternion.AngleAxis(_cameraBank * Mathf.Rad2Deg, _course) * Vector3.up;
            Vector3 across = Vector3.Cross(up, _course).normalized;
            float fieldOfView = Mathf.Lerp(64f, 70f, _framingPace) + ExtraViewAngle * _rushBlend;
            float portraitAspect = Mathf.Min(_camera.aspect, 9f / 16f);
            float halfViewWidth = Mathf.Tan(fieldOfView * Mathf.Deg2Rad * 0.5f) * portraitAspect;
            float framingDistance = airframeRadius * 1.16f / Mathf.Max(0.13f, halfViewWidth);
            float distance = Mathf.Max(Mathf.Lerp(22.8f, 23.8f, _framingPace), framingDistance);
            distance += ExtraDistance * _rushBlend;
            Vector3 position = location - _course * distance + Vector3.up * ChaseHeight
                + across * (Mathf.Sin(_cameraBank) * 3f);
            Vector3 aim = location + _course * 32f + Vector3.up * 3.4f;
            float lead = Mathf.Clamp(velocity.x * 0.034f, -MaximumLead, MaximumLead);
            _lateralLead = Mathf.Lerp(_lateralLead, lead, 1f - Mathf.Exp(-seconds * 4.5f));
            aim += Vector3.right * _lateralLead;
            Quaternion look = Quaternion.LookRotation(aim - position, up);
            transform.SetPositionAndRotation(position, look);

            _camera.fieldOfView = fieldOfView;
            EmitAirTraces(pace, seconds);
            _rush.Advance(pressure, velocity, seconds);
        }

        public Vector3 Project(Vector3 point)
        {
            return _camera.WorldToViewportPoint(point);
        }

        public void StartImpact()
        {
            _airTraces.Clear();
            _rush.Clear();
            _impactPosition = transform.position;
            _impactRotation = transform.rotation;
            _impactFieldOfView = _camera.fieldOfView;
            _shakeTime = RecoilDuration;
        }

        public void Shake(float seconds)
        {
            if (_shakeTime <= 0f)
            {
                return;
            }

            _shakeTime = Mathf.Max(0f, _shakeTime - seconds);
            float elapsed = RecoilDuration - _shakeTime;
            float fade = _shakeTime / RecoilDuration;
            float vibration = fade * fade;
            float pull = Mathf.SmoothStep(0f, 1f, elapsed / 0.13f) * fade;
            Vector3 offset = new Vector3(0f, vibration * Mathf.Sin(elapsed * 53f) * 0.14f, -1.72f * pull);
            Quaternion shake = Quaternion.Euler(vibration * Mathf.Sin(elapsed * 47f) * 1.18f,
                vibration * Mathf.Sin(elapsed * 69f) * 0.57f, vibration * Mathf.Sin(elapsed * 36f) * 1.33f);
            transform.SetPositionAndRotation(_impactPosition + _impactRotation * offset, _impactRotation * shake);
            _camera.fieldOfView = _impactFieldOfView + pull * 2.6f;
        }

        private void EmitAirTraces(float pace, float seconds)
        {
            float frequency = Mathf.Lerp(3.2f, 38f, pace * pace);
            _traceClock += frequency * Mathf.Min(seconds, 0.1f);
            while (_traceClock >= 1f)
            {
                _traceClock -= 1f;
                float side = Mathf.Sign(Random.Range(-1f, 1f));
                ParticleSystem.EmitParams trace = new()
                {
                    position = new Vector3(side * Random.Range(6.6f, 10.2f), Random.Range(-12f, 12f), 29f),
                    velocity = Vector3.back * Mathf.Lerp(42f, 112f, pace),
                    startColor = new Color(0.77f, 0.92f, 0.93f, Mathf.Lerp(0.24f, 0.57f, pace))
                };

                _airTraces.Emit(trace, 1);
            }
        }
    }
}
