using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WarmFront.EndlessWorld
{
    public class LandscapeChunk
    {
        private readonly GameObject _root;
        private readonly List<Mesh> _meshes = new List<Mesh>(5);
        private readonly List<AirTraffic> _traffic = new List<AirTraffic>(2);
        private readonly LandscapePickups _pickups;
        private readonly List<WindRotor> _rotors = new List<WindRotor>(WindRotor.Count);

        public LandscapeChunk(Transform parent, LandscapeLayout layout, int index, Material worldMaterial, Sprite cloud,
            Material cloudMaterial, Material liftMaterial, Mesh coinMesh, int collisionLayer)
        {
            _root = new GameObject("Airspace " + index + " " + LandscapeLayout.GetBiome(index));
            _root.transform.SetParent(parent, true);
            LandscapeGeometry geometry = new LandscapeGeometry(layout, index);
            LandscapeMesh land = new LandscapeMesh();
            geometry.BuildSolid(land);
            Mesh terrain = land.CreateMesh("Terrain and obstacles");
            GameObject ground = AddVisibleMesh(terrain, worldMaterial);
            ground.layer = collisionLayer;
            MeshCollider collider = ground.AddComponent<MeshCollider>();
            collider.sharedMesh = terrain;

            LandscapeMesh sky = new LandscapeMesh();
            geometry.BuildClouds(sky);
            AddVisibleMesh(sky.CreateMesh("Cloud banks"), worldMaterial);
            if (liftMaterial != null)
            {
                AddVisibleMesh(ThermalFlowMesh.Create(layout, index), liftMaterial);
            }

            _pickups = new LandscapePickups(_root.transform, layout, index, coinMesh, worldMaterial);
            if (LandscapeLayout.HasWindFarm(index))
            {
                SpawnWindFarm(layout, index, worldMaterial);
            }
            else
            {
                SpawnTraffic(layout, geometry, index, worldMaterial);
            }

            AddCloudPrint(layout, index, cloud, cloudMaterial);
        }

        public void Advance(float elapsed)
        {
            _pickups.Advance(elapsed);
            foreach (WindRotor rotor in _rotors)
            {
                rotor.Advance(elapsed);
            }

            foreach (AirTraffic obstacle in _traffic)
            {
                obstacle.Advance(elapsed);
            }
        }

        public bool TryHit(Vector3 start, Vector3 end, float radius, out float fraction)
        {
            fraction = float.PositiveInfinity;
            foreach (WindRotor rotor in _rotors)
            {
                if (rotor.TryHit(start, end, radius, out float collision))
                {
                    fraction = Mathf.Min(fraction, collision);
                }
            }

            foreach (AirTraffic obstacle in _traffic)
            {
                if (obstacle.TryHit(start, end, radius, out float collision))
                {
                    fraction = Mathf.Min(fraction, collision);
                }
            }

            return fraction <= 1f;
        }

        public int Collect(Vector3 start, Vector3 end)
        {
            return _pickups.Collect(start, end);
        }

        public void Dispose()
        {
            _root.SetActive(false);
            Object.Destroy(_root);
            foreach (Mesh mesh in _meshes)
            {
                Object.Destroy(mesh);
            }
        }

        private GameObject AddVisibleMesh(Mesh mesh, Material material)
        {
            if (_meshes.Contains(mesh) == false)
            {
                _meshes.Add(mesh);
            }

            GameObject piece = new GameObject(mesh.name);
            piece.transform.SetParent(_root.transform, false);
            MeshFilter filter = piece.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return piece;
        }

        private void SpawnWindFarm(LandscapeLayout layout, int chunk, Material material)
        {
            Mesh rotor = LandscapeGeometry.CreateRotor();
            for (int index = 0; index < WindRotor.Count; index++)
            {
                Vector3 center = layout.GetTurbineHub(chunk, index);
                float rate = Mathf.Lerp(33f, 55f, layout.Sample(chunk, 920 + index));
                float phase = layout.Sample(chunk, 925 + index) * 360f;
                Transform blades = AddVisibleMesh(rotor, material).transform;
                _rotors.Add(new WindRotor(blades, center, phase, rate));
            }
        }

        private void SpawnTraffic(LandscapeLayout layout, LandscapeGeometry geometry, int index, Material material)
        {
            int amount = 1;
            if (index != 0 && layout.Sample(index, 947) > 0.42f)
            {
                amount = 2;
            }

            for (int slot = 0; slot < amount; slot++)
            {
                int variant = index * 2 + slot;
                float z = index * LandscapeLayout.ChunkLength + 150f + slot * 146f;
                if (index == 0)
                {
                    z = 352f;
                }

                Vector3 center = layout.GetRoute(z);
                center.x += (layout.Sample(variant, 949) - 0.5f) * 47f;
                center.y += Mathf.Lerp(-17f, 14f, layout.Sample(variant, 951));
                center.y = Mathf.Max(center.y, layout.GetHeight(center.x, z) + 35f);
                LandscapeMesh craft = new LandscapeMesh();
                geometry.BuildBalloon(craft, variant);
                GameObject balloon = AddVisibleMesh(craft.CreateMesh("Drifting survey balloon"), material);
                float phase = layout.Sample(variant, 953) * Mathf.PI * 2f;
                float swing = Mathf.Lerp(30f, 62f, layout.Sample(variant, 957));
                float frequency = Mathf.Lerp(0.17f, 0.37f, layout.Sample(variant, 959));
                _traffic.Add(new AirTraffic(balloon.transform, center, phase, swing, frequency));
            }
        }

        private void AddCloudPrint(LandscapeLayout layout, int index, Sprite sprite, Material material)
        {
            if (sprite == null)
            {
                return;
            }

            GameObject cloud = new GameObject("Horizon cloud print");
            cloud.transform.SetParent(_root.transform, false);
            float side = Mathf.Sign(layout.Sample(index, 961) - 0.5f);
            cloud.transform.localPosition = new Vector3(side * 505f, 236f, index * LandscapeLayout.ChunkLength + 229f);
            cloud.transform.localRotation = Quaternion.Euler(0, -side * 30f, 0f);
            float scale = 136f / Mathf.Max(sprite.bounds.size.x, 0.01f);
            cloud.transform.localScale = Vector3.one * scale;
            SpriteRenderer renderer = cloud.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color32(237, 247, 244, 205);
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }
        }
    }
}
