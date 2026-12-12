using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class TokenCatch
    {
        private const float PullTime = 0.145f;
        private const float GleamTime = 0.26f;

        private readonly Transform _glint;
        private readonly Transform _spark;
        private Transform _coin;
        private Vector3 _offset;
        private Quaternion _spin;
        private float _start;
        private float _side;
        private bool _isPlaying;

        public TokenCatch(Transform parent, Mesh star, Material gold)
        {
            _glint = AirspaceModel.Place(parent, star, gold);
            _spark = AirspaceModel.Place(parent, star, gold);
            Clear();
        }

        public void Clear()
        {
            _glint.gameObject.SetActive(false);
            _spark.gameObject.SetActive(false);
            if (_coin != null)
            {
                _coin.gameObject.SetActive(false);
                _coin = null;
            }

            _isPlaying = false;
        }

        public void Play(Transform coin, Vector3 pilot, float time)
        {
            if (_isPlaying)
            {
                Clear();
            }

            _coin = coin;
            _offset = coin.position - pilot;
            _spin = coin.rotation;
            _side = Mathf.Sign(_offset.x);
            _start = time;
            _isPlaying = true;
            _glint.gameObject.SetActive(true);
            _spark.gameObject.SetActive(true);
            Advance(pilot, time);
        }

        public void Advance(Vector3 pilot, float time)
        {
            if (_isPlaying == false)
            {
                return;
            }

            float age = Mathf.Max(0f, time - _start);
            if (age >= GleamTime)
            {
                Clear();
                return;
            }

            Vector3 cockpit = pilot + new Vector3(0f, 0.67f, 1.45f);
            if (_coin != null)
            {
                DrawCoin(pilot, cockpit, age);
            }

            float t = age / GleamTime;
            float radius = 1.3f + 3.2f * (1f - (1f - t) * (1f - t));
            Vector3 focus = cockpit + _offset * (0.32f * (1f - t));
            _glint.position = focus + new Vector3(_side * radius, 0.52f * radius, 0f);
            _spark.position = focus + new Vector3(-_side * radius * 0.71f, 0.77f * radius, 0f);
            _glint.localScale = Vector3.one * (0.85f * Mathf.Sin(Mathf.PI * t));
            _spark.localScale = Vector3.one * (0.49f * Mathf.Sin(Mathf.PI * t));
            _glint.localRotation = Quaternion.AngleAxis(_side * (19f - 43f * t), Vector3.forward);
            _spark.localRotation = Quaternion.Inverse(_glint.localRotation);
        }

        private void DrawCoin(Vector3 pilot, Vector3 cockpit, float age)
        {
            if (age >= PullTime)
            {
                _coin.gameObject.SetActive(false);
                _coin = null;
                return;
            }

            float progress = age / PullTime;
            float ease = Mathf.SmoothStep(0f, 1f, progress);
            Vector3 location = Vector3.Lerp(pilot + _offset, cockpit, ease);
            location.y += Mathf.Sin(progress * Mathf.PI) * 0.84f;
            Quaternion angle = _spin * Quaternion.AngleAxis(progress * 118f, Vector3.up);
            _coin.SetPositionAndRotation(location, angle);
            _coin.localScale = Vector3.one * (1f - ease);
        }
    }
}
