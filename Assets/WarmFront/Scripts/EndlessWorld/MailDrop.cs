using System;
using UnityEngine;
using WarmFront.Domain.Endless;
using Object = UnityEngine.Object;

namespace WarmFront.EndlessWorld
{
    public class MailDrop : IDisposable
    {
        public const float HarnessLength = 9.84f;

        private const float ReleaseDuration = 1.65f;
        private const float ParcelScale = 0.88f;

        private readonly Mesh[] _letters = new Mesh[(int)ParcelKind.Golden + 1];
        private readonly Mesh[] _canopies = new Mesh[(int)ParcelKind.Golden + 1];
        private readonly MeshFilter _paper;
        private readonly MeshFilter _silk;
        private readonly Transform _letter;
        private readonly Transform _chute;

        private Vector3 _position;
        private Vector3 _previous;
        private Vector3 _release;
        private Quaternion _tilt;
        private Quaternion _rig;
        private float _takenAt;
        private bool _isTaken;

        public MailDrop(Transform parent, Material material)
        {
            for (int index = 0; index < _letters.Length; index++)
            {
                _letters[index] = LandscapeGeometry.CreateLetter((ParcelKind)index);
                _canopies[index] = LandscapeGeometry.CreateParachute((ParcelKind)index);
            }

            _letter = AirspaceModel.Place(parent, _letters[0], material);
            _chute = AirspaceModel.Place(parent, _canopies[0], material);
            _paper = _letter.GetComponent<MeshFilter>();
            _silk = _chute.GetComponent<MeshFilter>();
            Cargo = new MailCargo(parent, material, _letters[0], _canopies[0]);
            Clear();
        }

        public MailCargo Cargo { get; }

        public void Clear()
        {
            _isTaken = false;
            _letter.gameObject.SetActive(false);
            _chute.gameObject.SetActive(false);
            _letter.localScale = Vector3.one * ParcelScale;
            _chute.localScale = Vector3.one;
        }

        public bool TryReadTarget(out Vector3 target)
        {
            target = _position;
            return _isTaken == false && _letter.gameObject.activeSelf;
        }

        public bool TryTouch(in GliderSweep pilot)
        {
            if (_isTaken || _letter.gameObject.activeSelf == false || Mathf.Abs(pilot.Position.z - _position.z) > 16f)
            {
                return false;
            }

            return pilot.IsTouching(_previous, _position, _tilt, new Vector3(5.45f, 3.55f, 1.68f) * ParcelScale);
        }

        public void Step(Vector3 point, Vector3 pilot, float time, float speed, ExpressChase chase)
        {
            if (_isTaken == false)
            {
                if (_paper.sharedMesh != _letters[(int)chase.Order.Parcel])
                {
                    _paper.sharedMesh = _letters[(int)chase.Order.Parcel];
                    _silk.sharedMesh = _canopies[(int)chase.Order.Parcel];
                }

                if (chase.IsActive == false)
                {
                    Float(point, pilot, time);
                    return;
                }

                _isTaken = true;
                _takenAt = time;
                _release = _chute.position;
                Cargo.Load(_letter, pilot, speed, time, _paper.sharedMesh, _silk.sharedMesh);
                _letter.gameObject.SetActive(false);
            }

            if (_chute.gameObject.activeSelf)
            {
                Release(time - _takenAt);
            }
        }

        public void Dispose()
        {
            Cargo.Dispose();
            for (int index = 0; index < _letters.Length; index++)
            {
                Object.Destroy(_letters[index]);
                Object.Destroy(_canopies[index]);
            }

            Object.Destroy(_letter.gameObject);
            Object.Destroy(_chute.gameObject);
        }

        private void Float(Vector3 point, Vector3 pilot, float time)
        {
            float gap = point.z - pilot.z;
            float drift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(30f, 393f, gap));
            float passed = Mathf.Max(0f, -gap);
            bool isVisible = gap > -58f && gap < 512f;
            bool isAppearing = _letter.gameObject.activeSelf != isVisible;
            if (isAppearing)
            {
                _letter.gameObject.SetActive(isVisible);
                _chute.gameObject.SetActive(isVisible);
            }

            if (isVisible == false)
            {
                return;
            }

            float swing = Mathf.Sin(1.63f * time);
            float yaw = 8f + 26f * Mathf.Cos(time * 1.28f);
            float pitch = 17f + Mathf.Sin(time * 2.24f) * 6.5f;
            _rig = Quaternion.Euler(3.2f * swing, 0.55f * yaw, 9.4f * swing);
            _tilt = _rig * Quaternion.Euler(pitch, yaw * 0.53f, -4.8f * swing);
            _previous = _position;
            Vector3 line = _rig * Vector3.up * (HarnessLength * ParcelScale);
            point.y += drift * 35f + 0.74f * Mathf.Sin(time * 2.2f) - passed * passed * 0.027f;
            point.x += 0.65f * swing;
            _position = point;
            if (isAppearing)
            {
                _previous = _position;
            }

            float inflation = 1f + 0.024f * Mathf.Sin(time * 4.3f);
            _chute.localScale = new Vector3(inflation, 1f, inflation) * ParcelScale;
            _chute.SetPositionAndRotation(point + line, _rig);
            _letter.SetPositionAndRotation(point, _tilt);
        }

        private void Release(float age)
        {
            if (age > ReleaseDuration)
            {
                _chute.gameObject.SetActive(false);
                return;
            }

            float collapse = Mathf.SmoothStep(0f, 1f, age / 0.63f);
            float flutter = 0.065f * Mathf.Sin(26f * age) * collapse;
            float radius = 1f - 0.76f * collapse + flutter;
            _chute.localScale = new Vector3(radius, 1f - 0.37f * collapse, radius * (1f - 0.45f * collapse));
            float lift = age * age;
            Vector3 point = _release + new Vector3(14f * lift, 36f * lift + 14f * age, -3f * age);
            Quaternion spin = _rig * Quaternion.Euler(26f * age, 44f * age, -45f * age);
            _chute.SetPositionAndRotation(point, spin);
        }
    }
}
