using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class FlightChaseCamera : MonoBehaviour
    {
        private const float ExtraViewAngle = 4.5f;
        private const float ExtraDistance = 2.2f;
        private const float ChaseHeight = 5.4f;
        private const float SlowFlightSpeed = 31f;
        private const float FastFlightSpeed = 65f;
        private const float HeadingResponse = 4.8f;
        private const float FramingResponse = 3.6f;
        private const float PitchFollow = 0.47f;
        private const float RollFollow = 0.08f;

        [SerializeField] private Camera _camera;
        [SerializeField] private ParticleSystem _airTraces;

        private AirRush _rush;
        private Vector3 _course;
        private float _cameraBank;
        private float _lateralLead;
        private float _framingPace;
        private float _traceClock;
        private float _shakeTime;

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
            _course = Vector3.Slerp(_course, direction.normalized, headingBlend).normalized;
            float pace = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SlowFlightSpeed, FastFlightSpeed, velocity.z));
            _cameraBank = Mathf.Lerp(_cameraBank, -bank * RollFollow, framingBlend);
            _framingPace = Mathf.Lerp(_framingPace, pace, framingBlend);
            Vector3 up = Quaternion.AngleAxis(_cameraBank * Mathf.Rad2Deg, _course) * Vector3.up;
            Vector3 across = Vector3.Cross(up, _course).normalized;
            float fieldOfView = Mathf.Lerp(57f, 82f, _framingPace) + ExtraViewAngle * pressure;
            float portraitAspect = Mathf.Min(_camera.aspect, 9f / 16f);
            float halfViewWidth = Mathf.Tan(fieldOfView * Mathf.Deg2Rad * 0.5f) * portraitAspect;
            float framingDistance = airframeRadius * 1.09f / Mathf.Max(0.13f, halfViewWidth);
            float distance = Mathf.Max(Mathf.Lerp(20.8f, 24f, _framingPace), framingDistance);
            distance += ExtraDistance * pressure;
            Vector3 position = location - _course * distance + Vector3.up * ChaseHeight
                + across * (Mathf.Sin(_cameraBank) * 3f);
            Vector3 aim = location + _course * 32f + Vector3.up * 3.4f;
            float lead = Mathf.Clamp(velocity.x * 0.10f, -3f, 3f);
            _lateralLead = Mathf.Lerp(_lateralLead, lead, 1f - Mathf.Exp(-seconds * 9f));
            aim += Vector3.right * _lateralLead;
            Quaternion look = Quaternion.LookRotation(aim - position, up);
            transform.SetPositionAndRotation(position, look);

            _camera.fieldOfView = fieldOfView;
            EmitAirTraces(pace, seconds);
            _rush.Advance(pressure, velocity, seconds);
        }

        public void StartImpact()
        {
            _airTraces.Clear();
            _rush.Clear();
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
