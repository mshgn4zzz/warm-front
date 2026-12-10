using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class PaperFlight : MonoBehaviour
    {
        private const float LapSeconds = 13f;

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
            float height = 0.66f + _span * 0.22f;
            Vector3 position = new(sine * _span, cosine * height + _lane, 5f + sine * 0.23f);
            Vector3 tangent = new(cosine * _span, -sine * height, cosine * 0.23f);
            Quaternion facing = Quaternion.LookRotation(tangent, Vector3.back);
            float roll = Mathf.Sin(turn * 2f - 0.6f) * 17f;
            transform.SetPositionAndRotation(position, facing * Quaternion.AngleAxis(roll, Vector3.forward));

            float fold = Mathf.SmoothStep(2f, 27f, Mathf.InverseLerp(0.35f, 0.93f, cosine));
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
