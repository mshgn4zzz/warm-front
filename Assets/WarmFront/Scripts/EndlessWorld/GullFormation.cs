using UnityEngine;
using Object = UnityEngine.Object;

namespace WarmFront.EndlessWorld
{
    public class GullFormation
    {
        private const int Capacity = 7;

        private readonly Transform[] _gulls = new Transform[Capacity];
        private readonly Vector3[] _previous = new Vector3[Capacity];
        private readonly Transform[] _streams = new Transform[2];
        private Vector3 _center;
        private int _size;
        private float _direction;
        private float _slope;
        private bool _isCrossing;
        private bool _isRising;

        public GullFormation(Transform parent, Mesh bird, Mesh wake, Material material)
        {
            for (int index = 0; index < _gulls.Length; index++)
            {
                _gulls[index] = AirspaceModel.Place(parent, bird, material);
            }

            for (int index = 0; index < _streams.Length; index++)
            {
                _streams[index] = AirspaceModel.Place(parent, wake, material);
            }
        }

        public void SetUp(Vector3 center, int size, float direction, float slope, bool isCrossing, bool isRising)
        {
            _center = center;
            _size = size;
            _direction = direction;
            _slope = slope;
            _isCrossing = isCrossing;
            _isRising = isRising;
            foreach (Transform gull in _gulls)
            {
                gull.gameObject.SetActive(false);
            }

            HideStreams();
        }

        public void Draw(float gap, float time, float fade, float scatter)
        {
            float drift = 0.123f;
            if (_isCrossing)
            {
                drift = 0.31f;
            }

            Vector3 center = _center;
            center.x -= _direction * drift * gap;
            center.y += Mathf.Sin(time * 1.42f + _direction) * 1.84f;
            center.z += gap * 0.154f;
            float takeoff = 1f;
            if (_isRising)
            {
                takeoff = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(155f, -21f, gap));
                center.y = Mathf.Lerp(1.37f, center.y, takeoff);
            }

            for (int index = 0; index < _size; index++)
            {
                float branch = (index + 1) / 2;
                float side = 1f;
                if (index % 2 == 1)
                {
                    side = -1f;
                }

                float flap = time * 2.71f + index * 1.73f;
                float spread = side * (branch * 6.14f + scatter * 13f);
                float rise = Mathf.Sin(flap) * 1.24f + branch * 0.71f + spread * _slope;
                float back = branch * 2.75f + scatter * 1.8f;
                if (_isCrossing)
                {
                    back = spread * 0.48f * _direction;
                }

                float lift = rise * takeoff + scatter * (6f + index * 1.9f);
                Vector3 point = center + new Vector3(spread, lift, back + _direction * 0.25f * spread);
                float bank = -side * scatter * 47f + Mathf.Cos(flap) * 11f;
                float yaw = 180f - 143f * drift * _direction - side * scatter * 67f;
                Quaternion turn = Quaternion.Euler(-14f * scatter - (1f - takeoff) * 12f, yaw, bank);
                Transform gull = _gulls[index];
                _previous[index] = gull.position;
                if (gull.gameObject.activeSelf == false)
                {
                    gull.gameObject.SetActive(true);
                    _previous[index] = point;
                }

                gull.SetPositionAndRotation(point, turn);
                float scale = fade * (0.91f + 0.072f * (index % 3));
                gull.localScale = Vector3.one * scale;
                int edge = index - (_size - _streams.Length);
                if (edge >= 0 && scatter <= 0f)
                {
                    DrawStream(edge, point, side, scale);
                }
            }
        }

        public bool TryStrike(Vector3 start, Vector3 end, float radius, ref float nearest, out Vector3 hit)
        {
            for (int index = 0; index < _size; index++)
            {
                Transform gull = _gulls[index];
                if (gull.gameObject.activeSelf == false)
                {
                    continue;
                }

                Vector3 from = start - _previous[index];
                Vector3 travel = end - gull.position - from;
                float t = Mathf.Clamp01(-Vector3.Dot(from, travel) / Mathf.Max(travel.sqrMagnitude, 0.0001f));
                float square = (from + travel * t).sqrMagnitude;
                if (index >= _size - _streams.Length)
                {
                    nearest = Mathf.Min(nearest, square);
                }

                if (square <= radius * radius)
                {
                    hit = Vector3.Lerp(_previous[index], gull.position, t);
                    return true;
                }
            }

            hit = default;
            return false;
        }

        public void HideStreams()
        {
            foreach (Transform stream in _streams)
            {
                stream.gameObject.SetActive(false);
            }
        }

        public void Dispose()
        {
            foreach (Transform gull in _gulls)
            {
                Object.Destroy(gull.gameObject);
            }

            foreach (Transform stream in _streams)
            {
                Object.Destroy(stream.gameObject);
            }
        }

        private void DrawStream(int edge, Vector3 point, float side, float scale)
        {
            Transform stream = _streams[edge];
            if (stream.gameObject.activeSelf == false)
            {
                stream.gameObject.SetActive(true);
            }

            stream.position = point;
            stream.localScale = new Vector3(side, 1f, 1f) * scale;
        }
    }
}
