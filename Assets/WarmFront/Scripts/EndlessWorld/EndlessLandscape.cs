using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    [DisallowMultipleComponent]
    public class EndlessLandscape : MonoBehaviour
    {
        public const int TerrainMask = 1 << CollisionLayer;

        private const int CollisionLayer = 30;
        private const int FirstChunkOffset = -1;
        private const int LastChunkOffset = 2;

        [SerializeField] private Material _worldMaterial;
        [SerializeField] private Sprite _cloudSprite;
        [SerializeField] private Material _cloudMaterial;
        [SerializeField] private Material _thermalMaterial;

        private readonly Dictionary<int, LandscapeChunk> _chunks = new Dictionary<int, LandscapeChunk>();
        private readonly List<int> _expired = new List<int>();

        private LandscapeLayout _layout;
        private FlightDaylight _daylight;
        private LandscapeAssets _assets;
        private Transform _ocean;
        private BirdFlock _flock;
        private PostalTraffic _post;
        private TokenCollector _collector;
        private int _centerChunk = int.MinValue;

        private void OnDestroy()
        {
            ClearChunks();
            _flock?.Dispose();
            _post?.Dispose();
            _assets?.Dispose();
            _daylight?.Dispose();
        }

        public void SetUp(Material worldMaterial, Sprite cloudSprite, Material cloudMaterial,
            Material thermalMaterial = null)
        {
            _worldMaterial = worldMaterial;
            _cloudSprite = cloudSprite;
            _cloudMaterial = cloudMaterial;
            _thermalMaterial = thermalMaterial;
        }

        public void Begin(LandscapeLayout layout, int record = 0)
        {
            if (layout == null)
            {
                throw new System.ArgumentNullException(nameof(layout));
            }

            ClearChunks();
            _layout = layout;
            if (_daylight == null)
            {
                _daylight = new FlightDaylight(RenderSettings.sun);
            }

            _daylight.Begin(_layout);
            if (_assets == null)
            {
                _assets = new LandscapeAssets(_worldMaterial, _cloudSprite, _cloudMaterial, _thermalMaterial);
                _flock = new BirdFlock(transform, _assets.Terrain);
                _post = new PostalTraffic(transform, _assets.Terrain);
                _collector = new TokenCollector(transform, _assets);
                CreateOcean();
            }

            _collector.Clear();
            _flock.Begin(layout);
            _post.Begin(layout, record);
            Advance(Vector3.up * LandscapeLayout.LaunchAltitude, 0f);
        }

        public void Advance(Vector3 position, float elapsed)
        {
            if (_layout == null)
            {
                return;
            }

            _ocean.position = new Vector3(position.x, 0f, position.z);

            int center = LandscapeLayout.GetChunk(position.z);
            if (center != _centerChunk)
            {
                StreamChunks(center);
            }

            _collector.Advance(position, elapsed);
            _daylight.Advance(elapsed);
            _flock.Advance(position, elapsed);
            _assets.Thermals.Advance(elapsed);
            foreach (LandscapeChunk chunk in _chunks.Values)
            {
                chunk.Advance(elapsed, position.z);
            }
        }

        public bool TryWarnFlock(float speed)
        {
            return _flock.TryWarn(speed);
        }

        public FlockPass CheckFlock(Vector3 start, Vector3 end, float fold, float elapsed, float speed)
        {
            return _flock.CheckPass(start, end, fold, elapsed, speed);
        }

        public bool TryTouchLetter(in GliderSweep pilot)
        {
            return _post.TryTouch(pilot);
        }

        public bool TryReadTarget(bool isChasing, out Vector3 position)
        {
            return _post.TryReadTarget(isChasing, out position);
        }

        public CourierContact UpdateCourier(int leg, ExpressChase chase, in GliderSweep pilot, float elapsed)
        {
            return _post.Advance(leg, chase, pilot, elapsed);
        }

        public void DrawMail(float blend, Pose pilot)
        {
            _post.Draw(blend, pilot);
        }

        public void ClearCargo()
        {
            _post.ClearCargo();
        }

        public Vector3 ReadWind(Vector3 position)
        {
            Vector3 wind = LandscapeAir.ReadWind(position);
            wind.y += _post.ReadDownwash(position);
            return wind;
        }

        public float ReadThermalStrength(Vector3 position)
        {
            if (_layout == null)
            {
                return 0f;
            }

            return LandscapeAir.ReadThermalStrength(_layout, position);
        }

        public bool TryHit(Vector3 start, Vector3 end, float radius, out Vector3 impact)
        {
            Vector3 travel = end - start;
            float distance = travel.magnitude;
            float result = float.PositiveInfinity;
            if (start.y <= radius)
            {
                result = 0f;
            }
            else if (end.y <= radius)
            {
                result = (start.y - radius) / (start.y - end.y);
            }

            if (Physics.CheckSphere(start, radius, TerrainMask, QueryTriggerInteraction.Ignore))
            {
                result = 0f;
            }

            if (result > 0f && distance > 0.0001f && Physics.SphereCast(start, radius, travel / distance,
                    out RaycastHit terrain, distance, TerrainMask, QueryTriggerInteraction.Ignore))
            {
                result = Mathf.Min(result, terrain.distance / distance);
            }

            foreach (LandscapeChunk chunk in _chunks.Values)
            {
                if (chunk.TryHit(start, end, radius, out float fraction))
                {
                    result = Mathf.Min(result, fraction);
                }
            }

            if (result <= 1f)
            {
                impact = start + travel * result;
                return true;
            }

            impact = end;
            return false;
        }

        public int Collect(Vector3 start, Vector3 end)
        {
            int coins = 0;
            int from = LandscapeLayout.GetChunk(Mathf.Min(start.z, end.z) - LandscapePickups.PickupRadius);
            int to = LandscapeLayout.GetChunk(Mathf.Max(start.z, end.z) + LandscapePickups.PickupRadius);
            for (int index = from; index <= to; index++)
            {
                if (_chunks.TryGetValue(index, out LandscapeChunk chunk) == false)
                {
                    continue;
                }

                coins += chunk.Collect(start, end, _collector);
            }

            return coins;
        }

        private void CreateOcean()
        {
            GameObject ocean = new GameObject(_assets.Ocean.name);
            ocean.transform.SetParent(transform, false);
            _ocean = ocean.transform;
            MeshFilter filter = ocean.AddComponent<MeshFilter>();
            filter.sharedMesh = _assets.Ocean;
            MeshRenderer renderer = ocean.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _assets.Terrain;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private void StreamChunks(int center)
        {
            _expired.Clear();
            foreach (int index in _chunks.Keys)
            {
                if (index < center + FirstChunkOffset || index > center + LastChunkOffset)
                {
                    _expired.Add(index);
                }
            }

            foreach (int index in _expired)
            {
                _chunks[index].Dispose();
                _chunks.Remove(index);
            }

            for (int index = center + FirstChunkOffset; index <= center + LastChunkOffset; index++)
            {
                if (_chunks.ContainsKey(index))
                {
                    continue;
                }

                _chunks.Add(index, new LandscapeChunk(transform, _layout, index, _assets, CollisionLayer));
            }

            _centerChunk = center;
            Physics.SyncTransforms();
        }

        private void ClearChunks()
        {
            foreach (LandscapeChunk chunk in _chunks.Values)
            {
                chunk.Dispose();
            }

            _chunks.Clear();
            _centerChunk = int.MinValue;
        }
    }
}
