using System;
using UnityEngine;
using WarmFront.Domain.Endless;
using Object = UnityEngine.Object;

namespace WarmFront.EndlessWorld
{
    public class BirdFlock : IDisposable
    {
        private const float Lead = 285f;
        private const float Clearance = 57f;
        private const float WakeRadius = 10.5f;
        private const float WingContact = 3.45f;
        private const float FoldedContact = 2.1f;

        private readonly Mesh _wake = LandscapeGeometry.CreateWingVortex();
        private readonly Mesh _bird = LandscapeGeometry.CreateGull();
        private readonly Mesh _feather = LandscapeGeometry.CreateFeather();
        private readonly FeatherBurst _burst;
        private readonly GullFormation _lead;
        private readonly GullFormation _second;
        private LandscapeLayout _layout;
        private int _chunk;
        private float _depth;
        private float _minimum;
        private float _evadeTime;
        private float _gap;
        private bool _isWarned;
        private bool _isResolved;
        private bool _isScattering;

        public BirdFlock(Transform parent, Material material)
        {
            _lead = new GullFormation(parent, _bird, _wake, material);
            _second = new GullFormation(parent, _bird, _wake, material);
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
            if (player.z > _depth + Clearance ||
                player.z < _chunk * LandscapeLayout.ChunkLength - LandscapeLayout.ChunkLength)
            {
                int chunk = Mathf.Max(0, LandscapeLayout.GetChunk(player.z));
                if (chunk <= _chunk && player.z > _depth)
                {
                    chunk = _chunk + 1;
                }

                Prepare(chunk);
                if (player.z > _depth + Clearance)
                {
                    Prepare(chunk + 1);
                }
            }

            _gap = _depth - player.z;
            if (_gap > Lead)
            {
                return;
            }

            float fade = Mathf.InverseLerp(Lead, Lead - 36f, _gap) * Mathf.InverseLerp(-Clearance, -28f, _gap);
            float scatter = 0f;
            if (_isScattering)
            {
                scatter = Mathf.SmoothStep(0f, 1f, (elapsed - _evadeTime) * 1.51f);
            }

            _lead.Draw(_gap, elapsed, fade, scatter);
            _second.Draw(_gap, elapsed, fade, scatter);
        }

        public bool TryWarn(float speed)
        {
            float distance = Mathf.Clamp(speed * 2.68f, 96f, 181f);
            if (_isWarned || _gap > distance || _gap < 19f)
            {
                return false;
            }

            _isWarned = true;
            return true;
        }

        public FlockPass CheckPass(Vector3 from, Vector3 to, float fold, float elapsed, float speed)
        {
            if (_isResolved || to.z < _depth - 19f)
            {
                return FlockPass.None;
            }

            float reach = Mathf.Lerp(WingContact, FoldedContact, fold);
            if (_lead.TryStrike(from, to, reach, ref _minimum, out Vector3 hit) ||
                _second.TryStrike(from, to, reach, ref _minimum, out hit))
            {
                _isScattering = true;
                _evadeTime = elapsed;
                _isResolved = true;
                _lead.HideStreams();
                _second.HideStreams();
                _burst.Release(hit, elapsed, speed);
                return FlockPass.Feathers;
            }

            if (to.z >= _depth + 33f)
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
            _lead.Dispose();
            _second.Dispose();
            Object.Destroy(_bird);
            Object.Destroy(_feather);
            Object.Destroy(_wake);
        }

        private void Prepare(int chunk)
        {
            _chunk = chunk;
            _isResolved = false;
            _isWarned = false;
            _isScattering = false;
            _minimum = float.PositiveInfinity;
            float start = chunk * LandscapeLayout.ChunkLength;
            _depth = start + Mathf.Lerp(142f, 189f, _layout.Sample(chunk, 1710));
            if (chunk % 2 == 1)
            {
                _depth += 139f;
            }

            Vector3 route = _layout.GetRoute(_depth);
            float side = Mathf.Sign(_layout.Sample(chunk, 1714) - 0.5f);
            float level = Mathf.Sign(_layout.Sample(chunk, 1718) - 0.5f);
            float height = Mathf.Lerp(1.5f, 11.6f, _layout.Sample(chunk, 1711));
            bool isPair = chunk > 0 && _layout.Sample(chunk, 1719) < 0.64f;
            bool isCrossing = _layout.Sample(chunk, 1720) < 0.41f;
            bool isSea = _layout.GetBiome(chunk).Name == "Ocean";
            Vector3 first = route + new Vector3(side * _layout.Sample(chunk, 1712) * 12f, level * height, 0f);
            int size = 3 + Mathf.Min(4, Mathf.FloorToInt(_layout.Sample(chunk, 1713) * 5f));
            int companions = 0;
            if (isPair || isSea)
            {
                companions = 3 + Mathf.Min(2, Mathf.FloorToInt(_layout.Sample(chunk, 1721) * 3f));
                size = Mathf.Min(size, 5);
            }

            float slope = _layout.Sample(chunk, 1722) * 0.62f - 0.31f;
            _lead.SetUp(first, size, side, slope, isCrossing, false);
            Vector3 next = route + new Vector3(-side * 9.4f, -level * (21f - height * 0.4f), 18f);
            if (isSea)
            {
                next.y = 31f;
            }

            _second.SetUp(next, companions, -side, -slope, isCrossing == false, isSea);
        }
    }
}
