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
            Vector3 position = ReadPosition(turn);
            Vector3 direction = ReadPosition(turn + 0.015f) - position;
            float roll = Mathf.Sin(turn * 2f - 0.4f) * 44f;
            float foldWave = Mathf.InverseLerp(0.38f, 0.88f, Mathf.Cos(turn - 0.6f));
            float fold = Mathf.SmoothStep(0f, 67f, foldWave);
            Quaternion bank = Quaternion.AngleAxis(roll, Vector3.forward);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction, Vector3.forward) * bank);

            _port.localRotation = Quaternion.Euler(0f, -fold, -8f - fold * 0.12f);
            _starboard.localRotation = Quaternion.Euler(0f, fold, 8f + fold * 0.12f);
        }

        public void SetUp(Transform port, Transform starboard, float phase, float span, float lane)
        {
            _port = port;
            _starboard = starboard;
            _phase = phase;
            _span = span;
            _lane = lane;
        }

        private Vector3 ReadPosition(float turn)
        {
            float x = Mathf.Sin(turn) * _span;
            float y = Mathf.Sin(turn * 2f - 0.48f) * 1.32f + _lane;
            float z = 4.4f + Mathf.Cos(turn) * 0.84f;
            return new Vector3(x, y, z);
        }
    }
}
