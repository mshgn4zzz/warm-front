using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WarmFront.EndlessWorld
{
    [DisallowMultipleComponent]
    public class EndlessLandscape : MonoBehaviour
    {
        private const int CollisionLayer = 30;
        private const int FirstChunkOffset = -2;
        private const int LastChunkOffset = 2;

        [SerializeField] private Material _worldMaterial;
        [SerializeField] private Sprite _cloudSprite;
        [SerializeField] private Material _cloudMaterial;
        [SerializeField] private Material _thermalMaterial;

        private readonly Dictionary<int, LandscapeChunk> _chunks = new Dictionary<int, LandscapeChunk>();
        private readonly Dictionary<int, ulong> _collected = new Dictionary<int, ulong>();
        private readonly List<int> _expired = new List<int>();

        private LandscapeLayout _layout;
        private Material _fallbackMaterial;
        private Material _fallbackThermalMaterial;
        private Mesh _oceanMesh;
        private Transform _ocean;
        private int _centerChunk = int.MinValue;

        private void OnDestroy()
        {
            ClearChunks();
            if (_oceanMesh != null)
            {
                Destroy(_oceanMesh);
            }

            if (_fallbackMaterial != null)
            {
                Destroy(_fallbackMaterial);
            }

            if (_fallbackThermalMaterial != null)
            {
                Destroy(_fallbackThermalMaterial);
            }
        }

        public void SetUp(Material worldMaterial, Sprite cloudSprite, Material cloudMaterial,
            Material thermalMaterial = null)
        {
            _worldMaterial = worldMaterial;
            _cloudSprite = cloudSprite;
            _cloudMaterial = cloudMaterial;
            _thermalMaterial = thermalMaterial;
        }

        public void Begin(int seed)
        {
            ClearChunks();
            _collected.Clear();
            _layout = new LandscapeLayout(seed);
            if (_ocean == null)
            {
                CreateOcean();
            }

            Advance(new Vector3(0f, 108f, 0f), 0f);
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

            foreach (LandscapeChunk chunk in _chunks.Values)
            {
                chunk.Advance(elapsed);
            }
        }

        public Vector3 ReadWind(Vector3 position)
        {
            return LandscapeAir.ReadWind(position);
        }

        public float ReadLift(Vector3 position)
        {
            if (_layout == null)
            {
                return 0f;
            }

            return LandscapeAir.ReadLift(_layout, position);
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

            if (Physics.CheckSphere(start, radius, 1 << CollisionLayer, QueryTriggerInteraction.Ignore))
            {
                result = 0f;
            }

            if (result > 0f && distance > 0.0001f && Physics.SphereCast(start, radius, travel / distance,
                    out RaycastHit terrain, distance, 1 << CollisionLayer, QueryTriggerInteraction.Ignore))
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

        public void Collect(Vector3 start, Vector3 end, out int coins, out int gates)
        {
            coins = 0;
            gates = 0;
            int from = LandscapeLayout.GetChunk(Mathf.Min(start.z, end.z) - LandscapePickups.DepthPadding);
            int to = LandscapeLayout.GetChunk(Mathf.Max(start.z, end.z) + LandscapePickups.DepthPadding);
            for (int index = from; index <= to; index++)
            {
                if (_chunks.TryGetValue(index, out LandscapeChunk chunk) &&
                    chunk.Collect(start, end, out int chunkCoins, out int chunkGates))
                {
                    _collected[index] = chunk.Collected;
                    coins += chunkCoins;
                    gates += chunkGates;
                }
            }
        }

        public bool TryReadGuide(Vector3 position, Vector3 forward, out Vector3 guide)
        {
            float best = float.PositiveInfinity;
            guide = Vector3.zero;
            foreach (LandscapeChunk chunk in _chunks.Values)
            {
                chunk.ReadGuide(position, forward, ref best, ref guide);
            }

            return best < float.PositiveInfinity;
        }

        private void CreateOcean()
        {
            _oceanMesh = LandscapeGeometry.CreateOcean();
            GameObject ocean = new GameObject(_oceanMesh.name);
            ocean.transform.SetParent(transform, false);
            _ocean = ocean.transform;
            MeshFilter filter = ocean.AddComponent<MeshFilter>();
            filter.sharedMesh = _oceanMesh;
            MeshRenderer renderer = ocean.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GetMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private Material GetMaterial()
        {
            if (_worldMaterial != null)
            {
                return _worldMaterial;
            }

            if (_fallbackMaterial == null)
            {
                _fallbackMaterial = new Material(Shader.Find("WarmFront/Endless Landscape"));
                _fallbackMaterial.name = "Endless Landscape Runtime";
            }

            return _fallbackMaterial;
        }

        private Material GetThermalMaterial()
        {
            if (_thermalMaterial != null)
            {
                return _thermalMaterial;
            }

            if (_fallbackThermalMaterial == null)
            {
                Shader shader = Shader.Find("Warm Front/Wing Trace");
                if (shader == null)
                {
                    return null;
                }

                _fallbackThermalMaterial = new Material(shader);
                _fallbackThermalMaterial.name = "Thermal Flow Runtime";
                _fallbackThermalMaterial.SetColor("_BaseColor", new Color32(158, 234, 227, 255));
            }

            return _fallbackThermalMaterial;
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

            Material material = GetMaterial();
            Material thermal = GetThermalMaterial();
            for (int index = center + FirstChunkOffset; index <= center + LastChunkOffset; index++)
            {
                if (_chunks.ContainsKey(index))
                {
                    continue;
                }

                _collected.TryGetValue(index, out ulong collected);
                _chunks.Add(index, new LandscapeChunk(transform, _layout, index, material, _cloudSprite,
                    _cloudMaterial, thermal, CollisionLayer, collected));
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
