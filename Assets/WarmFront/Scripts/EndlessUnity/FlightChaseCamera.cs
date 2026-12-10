using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class FlightChaseCamera : MonoBehaviour
    {
        private const float ChaseDistance = 22.2f;
        private const float ChaseHeight = 5.4f;

        [SerializeField] private Camera _camera;

        private float _shakeTime;

        public void SetUp(Camera camera)
        {
            _camera = camera;
        }

        public void ResetTo(Vector3 location, Vector3 forward)
        {
            _shakeTime = 0f;
            _camera.fieldOfView = 63f;
            Follow(location, forward, Vector3.up, 34f, 1f);
        }

        public void Follow(Vector3 location, Vector3 forward, Vector3 up, float speed, float seconds)
        {
            Vector3 viewUp = Vector3.Slerp(Vector3.up, up, 0.19f);
            Vector3 desiredPosition = location - forward * ChaseDistance + viewUp * ChaseHeight;
            float blend = 1f - Mathf.Exp(-seconds * 5.5f);
            Vector3 position = Vector3.Lerp(transform.position, desiredPosition, blend);
            Vector3 aim = location + forward * 32f + viewUp * 5f;
            Quaternion look = Quaternion.LookRotation(aim - position, viewUp);

            transform.SetPositionAndRotation(position, Quaternion.Slerp(transform.rotation, look, blend));
            float fieldOfView = Mathf.Lerp(59f, 73f, Mathf.InverseLerp(24f, 88f, speed));
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, fieldOfView, blend);
        }

        public void StartImpact()
        {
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

        public Vector3 Project(Vector3 location)
        {
            return _camera.WorldToViewportPoint(location);
        }
    }
}
