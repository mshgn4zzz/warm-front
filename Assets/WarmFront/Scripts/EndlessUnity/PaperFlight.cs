using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class PaperFlight : MonoBehaviour
    {
        private const float LapSeconds = 4.9f;

        [SerializeField] private Transform _port;
        [SerializeField] private Transform _starboard;
        [SerializeField] private float _phase;
        [SerializeField] private float _span;
        [SerializeField] private float _lane;

        private void Update()
        {
            float turn = (Time.unscaledTime / LapSeconds + _phase) * Mathf.PI * 2f;
            float cosine = Mathf.Cos(turn);
            float sine = Mathf.Sin(turn);
            const float Radius = 3.10f;
            const float Height = 1.36f;
            const float Slope = 0.21f;
            float x = sine * Radius;
            Vector3 position = new Vector3(x, cosine * Height + x * Slope, 5f + _lane * 0.25f);
            Vector3 tangent = new Vector3(cosine * Radius, -sine * Height + cosine * Radius * Slope, 0f);
            Quaternion facing = Quaternion.LookRotation(tangent, Vector3.back);
            float corner = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.99f, Mathf.Abs(sine)));
            float roll = 9f * Mathf.Sin(turn * 2f) + corner * 39f;
            transform.SetPositionAndRotation(position, facing * Quaternion.AngleAxis(roll, Vector3.forward));

            float fold = 4f + corner * 17f * _span;
            _port.localRotation = Quaternion.Euler(0f, 0f, -fold);
            _starboard.localRotation = Quaternion.Euler(0f, 0f, fold);
        }

        public void SetUp(Transform port, Transform starboard, float phase, float span, float lane)
        {
            _port = port;
            _starboard = starboard;
            _phase = phase;
            _span = span;
            _lane = lane;
        }
    }
}
