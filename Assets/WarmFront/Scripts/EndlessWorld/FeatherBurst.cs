using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class FeatherBurst
    {
        private const int Count = 14;
        private const float Duration = 0.94f;

        private readonly Transform[] _plumes = new Transform[Count];
        private Vector3 _origin;
        private float _start;
        private float _speed;
        private bool _isActive;

        public FeatherBurst(Transform parent, Mesh feather, Material material)
        {
            for (int index = 0; index < _plumes.Length; index++)
            {
                _plumes[index] = AirspaceModel.Place(parent, feather, material);
            }

            Clear();
        }

        public void Clear()
        {
            _isActive = false;
            foreach (Transform plume in _plumes)
            {
                plume.gameObject.SetActive(false);
            }
        }

        public void Release(Vector3 hit, float elapsed, float forwardSpeed)
        {
            _isActive = true;
            _origin = hit;
            _start = elapsed;
            _speed = forwardSpeed;
            foreach (Transform plume in _plumes)
            {
                plume.gameObject.SetActive(true);
            }

            Advance(elapsed);
        }

        public void Advance(float elapsed)
        {
            if (_isActive == false)
            {
                return;
            }

            float age = elapsed - _start;
            float t = Mathf.Clamp01(age / Duration);
            if (t >= 1f)
            {
                Clear();
                return;
            }

            float fraction = 1f - (1f - t) * (1f - t);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.37f, 1f, t));
            for (int index = 0; index < _plumes.Length; index++)
            {
                float angle = index * 2.4f + t * 0.65f;
                float spread = (6f + index % 4 * 1.65f) * fraction;
                float z = _speed * age * (0.91f - 0.37f * t) + spread * Mathf.Cos(index * 2.1f) * 0.41f;
                Vector3 offset = new Vector3(Mathf.Sin(angle) * spread, Mathf.Cos(angle) * spread + t * 2f, z);
                Quaternion pose = Quaternion.Euler(index * 37f + t * 433f, index * 55f, index * 47f - t * 297f);
                _plumes[index].SetPositionAndRotation(_origin + offset, pose);
                _plumes[index].localScale = Vector3.one * ((0.54f + index % 3 * 0.2f) * fade);
            }
        }
    }
}
