using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WarmFront.EndlessWorld
{
    public class MailBurst : IDisposable
    {
        private const float Duration = 0.91f;
        private const int Chips = 18;

        private readonly Mesh[] _meshes = new Mesh[4];
        private readonly Transform[] _bits = new Transform[Chips + 7];
        private Vector3 _center;
        private float _started;
        private float _speed;
        private float _energy;
        private bool _isAlive;

        public MailBurst(Transform parent, Material material)
        {
            for (int index = 0; index < 3; index++)
            {
                _meshes[index] = LandscapeGeometry.CreatePaperFleck(index);
            }

            _meshes[3] = LandscapeGeometry.CreateSealGlint();
            for (int index = 0; index < _bits.Length; index++)
            {
                int mesh = index % 3;
                if (index >= Chips)
                {
                    mesh = 3;
                }

                _bits[index] = AirspaceModel.Place(parent, _meshes[mesh], material);
            }

            Clear();
        }

        public void Clear()
        {
            _isAlive = false;
            foreach (Transform bit in _bits)
            {
                bit.gameObject.SetActive(false);
            }
        }

        public void Release(Vector3 center, float speed, float time, float energy)
        {
            _center = center;
            _started = time;
            _speed = speed;
            _energy = energy;
            _isAlive = true;
            foreach (Transform bit in _bits)
            {
                bit.gameObject.SetActive(true);
            }
        }

        public void Draw(float time)
        {
            if (_isAlive == false)
            {
                return;
            }

            float age = Mathf.Max(0f, time - _started);
            float progress = age / Duration;
            if (progress >= 1f)
            {
                Clear();
                return;
            }

            float spread = (1f - (1f - progress) * (1f - progress)) * _energy;
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.44f, 1f, progress));
            float forward = _speed * age * (1f - 0.27f * age);
            for (int index = 0; index < _bits.Length; index++)
            {
                float angle = 2.4f * index;
                Vector3 ray = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0.29f * Mathf.Cos(2f * angle));
                float length = spread * (5.4f + 1.36f * (index % 5));
                Vector3 point = _center + ray * length + Vector3.forward * forward;
                point.y += age * (5.1f - 8.2f * age);
                float turn = age * (370f + 42f * index);
                float size = fade * (1.05f + index % 3 * 0.19f);
                Quaternion spin = Quaternion.Euler(turn, angle * 57f + turn * 0.84f, turn * 0.35f);
                if (index >= Chips)
                {
                    float flash = Mathf.Clamp01((progress - index % 3 * 0.085f) * 2f);
                    size = Mathf.Sin(flash * Mathf.PI) * _energy;
                    spin = Quaternion.Euler(0f, 0f, turn * 0.049f);
                }

                Transform bit = _bits[index];
                bit.SetPositionAndRotation(point, spin);
                bit.localScale = Vector3.one * Mathf.Max(0f, size);
            }
        }

        public void Dispose()
        {
            foreach (Transform bit in _bits)
            {
                Object.Destroy(bit.gameObject);
            }

            foreach (Mesh mesh in _meshes)
            {
                Object.Destroy(mesh);
            }
        }
    }
}
