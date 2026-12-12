using System;
using UnityEngine;
using WarmFront.Domain.Endless;
using Object = UnityEngine.Object;

namespace WarmFront.EndlessWorld
{
    public class BirdFlock : IDisposable
    {
        private const int Capacity = 7;
        private const float Lead = 285f;
        private const float Clearance = 40f;
        private const float WakeRadius = 10.5f;
        private const float WingContact = 3.5f;
        private const float FoldedContact = 2.1f;

        private readonly Transform[] _gulls = new Transform[Capacity];
        private readonly Transform[] _streams = new Transform[2];
        private readonly Mesh _wake = LandscapeGeometry.CreateWingVortex();
        private readonly Mesh _bird = LandscapeGeometry.CreateGull();
        private readonly Mesh _feather = LandscapeGeometry.CreateFeather();
        private readonly FeatherBurst _burst;
        private LandscapeLayout _layout;
        private int _chunk;
        private int _size;
        private float _direction;
        private Vector3 _center;
        private float _minimum;
        private float _evadeTime;
        private bool _isResolved;
        private bool _isScattering;

        public BirdFlock(Transform parent, Material material)
        {
            for (int index = 0; index < Capacity; index++)
            {
                _gulls[index] = AirspaceModel.Place(parent, _bird, material);
            }

            for (int index = 0; index < _streams.Length; index++)
            {
                _streams[index] = AirspaceModel.Place(parent, _wake, material);
            }

            _burst = new FeatherBurst(parent, _feather, material);
        }

        public void Begin(LandscapeLayout layout)
        {
            _layout = layout;
            _burst.Clear();
            Prepare(0);
        }

        public void Advance(Vector3 player, float elapsed)
        {
            _burst.Advance(elapsed);
            if (player.z > _center.z + Clearance ||
                player.z < _chunk * LandscapeLayout.ChunkLength - LandscapeLayout.ChunkLength)
            {
                int chunk = Mathf.Max(0, LandscapeLayout.GetChunk(player.z));
                if (chunk <= _chunk && player.z > _center.z)
                {
                    chunk = _chunk + 1;
                }

                Prepare(chunk);
                if (player.z > _center.z + Clearance)
                {
                    Prepare(chunk + 1);
                }
            }

            float gap = _center.z - player.z;
            if (gap > Lead)
            {
                return;
            }

            Vector3 offset = new Vector3(-_direction * gap * 0.15f, Mathf.Sin(elapsed * 1.8f) * 2.4f, gap * 0.19f);
            float fade = Mathf.InverseLerp(Lead, Lead - 36f, gap) * Mathf.InverseLerp(-Clearance, -16f, gap);
            for (int index = 0; index < _size; index++)
            {
                PlaceBird(index, _center + offset, elapsed, fade);
            }
        }

        public FlockPass CheckPass(Vector3 from, Vector3 to, float fold, float elapsed, float speed)
        {
            if (_isResolved || to.z < _center.z - 13f)
            {
                return FlockPass.None;
            }

            Vector3 travel = to - from;
            float inverse = 1f / Mathf.Max(travel.sqrMagnitude, 0.0001f);
            float reach = Mathf.Lerp(WingContact, FoldedContact, fold);
            for (int index = 0; index < _size; index++)
            {
                Vector3 offset = _gulls[index].position - from;
                float t = Mathf.Clamp01(Vector3.Dot(travel, offset) * inverse);
                float distance = (offset - travel * t).sqrMagnitude;
                if (index >= _size - _streams.Length)
                {
                    _minimum = Mathf.Min(distance, _minimum);
                }

                if (distance <= reach * reach)
                {
                    _isScattering = true;
                    _evadeTime = elapsed;
                    _isResolved = true;
                    HideStreams();
                    _burst.Release(_gulls[index].position, elapsed, speed);
                    return FlockPass.Feathers;
                }
            }

            if (to.z >= _center.z + 18f)
            {
                _isResolved = true;
                if (_minimum < WakeRadius * WakeRadius)
                {
                    return FlockPass.Slipstream;
                }
            }

            return FlockPass.None;
        }

        public void Dispose()
        {
            Object.Destroy(_bird);
            Object.Destroy(_feather);
            Object.Destroy(_wake);
        }

        private void Prepare(int chunk)
        {
            _chunk = chunk;
            _isResolved = false;
            _isScattering = false;
            _minimum = float.PositiveInfinity;
            float z = chunk * LandscapeLayout.ChunkLength + Mathf.Lerp(177f, 204f, _layout.Sample(chunk, 1710));
            if (chunk % 2 == 1)
            {
                z += 135f;
            }

            _center = _layout.GetRoute(z);
            _center.y += Mathf.Lerp(-13f, 16f, _layout.Sample(chunk, 1711));
            _center.x += Mathf.Lerp(-22f, 22f, _layout.Sample(chunk, 1712));
            _size = 4 + Mathf.FloorToInt(_layout.Sample(chunk, 1713) * 4f);
            _direction = Mathf.Sign(_layout.Sample(chunk, 1714) - 0.5f);
            HideStreams();
            foreach (Transform gull in _gulls)
            {
                gull.gameObject.SetActive(false);
            }
        }

        private void HideStreams()
        {
            foreach (Transform stream in _streams)
            {
                stream.gameObject.SetActive(false);
            }
        }

        private void PlaceBird(int index, Vector3 center, float elapsed, float fade)
        {
            Transform gull = _gulls[index];
            if (gull.gameObject.activeSelf == false)
            {
                gull.gameObject.SetActive(true);
            }

            float branch = (index + 1) / 2;
            float side = 1f;
            if (index % 2 == 1)
            {
                side = -1f;
            }

            float flap = elapsed * 2.6f + index * 1.73f;
            float scatter = 0f;
            if (_isScattering)
            {
                scatter = Mathf.Clamp01((elapsed - _evadeTime) * 2.1f);
            }

            float spread = side * (branch * 6.7f + scatter * 8f);
            float lift = Mathf.Sin(flap) * 0.69f + branch * 0.8f + scatter * (3f + index);
            float back = branch * 2.75f + scatter * 1.8f;
            Vector3 offset = new Vector3(spread, lift, back + _direction * 0.31f * spread);
            float bank = -side * scatter * 39f + Mathf.Cos(flap) * 8f;
            float yaw = 180f - 32f * _direction - side * scatter * 61f;
            Quaternion pose = Quaternion.Euler(-9f * scatter, yaw, bank);
            gull.SetPositionAndRotation(center + offset, pose);
            float scale = fade * (0.87f + 0.07f * (index % 3));
            gull.localScale = Vector3.one * scale;
            int edge = index - (_size - _streams.Length);
            if (edge < 0 || _isScattering)
            {
                return;
            }

            Transform stream = _streams[edge];
            if (stream.gameObject.activeSelf == false)
            {
                stream.gameObject.SetActive(true);
            }

            stream.position = gull.position;
            stream.localScale = new Vector3(side, 1f, 1f) * scale;
        }
    }
}
