using System.Collections.Generic;
using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class LandscapeChunk
    {
        private readonly GameObject _root;
        private readonly List<Mesh> _meshes = new List<Mesh>(8);
        private readonly List<AirTraffic> _traffic = new List<AirTraffic>(2);
        private readonly LandscapePickups _pickups;
        private readonly List<WindRotor> _rotors = new List<WindRotor>(WindRotor.Count);

        public LandscapeChunk(Transform parent, LandscapeLayout layout, int index, LandscapeAssets assets, int layer)
        {
            _root = new GameObject("Airspace " + index + " " + layout.GetBiome(index).Name);
            _root.transform.SetParent(parent, true);
            LandscapeGeometry geometry = new LandscapeGeometry(layout, index);
            LandscapeMesh draft = assets.Draft;
            geometry.BuildSolid(draft);
            Mesh terrain = draft.CreateTerrain(out Mesh collision);
            AddVisibleMesh(terrain, assets.Terrain);
            _meshes.Add(collision);
            GameObject ground = new GameObject(collision.name);
            ground.transform.SetParent(_root.transform, false);
            ground.layer = layer;
            ground.AddComponent<MeshCollider>().sharedMesh = collision;

            geometry.BuildClouds(draft, assets.Particles);
            AddCloudBanks(draft, assets.Terrain);
            if (assets.Particles.VertexCount > 0)
            {
                AddVisibleMesh(assets.Particles.CreateMesh(), assets.Weather);
            }

            AddVisibleMesh(assets.Thermals.CreateMesh(layout, index, geometry), assets.Thermals.Material);

            if (index >= 0)
            {
                _pickups = new LandscapePickups(_root.transform, layout, index, assets.Token, assets.Gold);
            }

            if (layout.HasWindFarm(index))
            {
                SpawnWindFarm(layout, index, assets);
            }
            else
            {
                SpawnTraffic(layout, geometry, index, assets);
            }

            AddCloudPrint(layout, index, assets.Cloud, assets.CloudInk);
        }

        public void Advance(float elapsed, float playerZ)
        {
            if (_pickups != null)
            {
                _pickups.Advance(elapsed, playerZ);
            }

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

        public int Collect(Vector3 start, Vector3 end, TokenCollector collector)
        {
            if (_pickups == null)
            {
                return 0;
            }

            return _pickups.Collect(start, end, collector);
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

        private void AddCloudBanks(LandscapeMesh draft, Material material)
        {
            const float WindAllowance = 28f;
            Mesh mesh = draft.CreateMesh("Cloud banks");
            Bounds bounds = mesh.bounds;
            bounds.Expand(WindAllowance);
            mesh.bounds = bounds;
            AddVisibleMesh(mesh, material);
        }

        private GameObject AddVisibleMesh(Mesh mesh, Material material, bool isShared = false)
        {
            if (isShared == false)
            {
                _meshes.Add(mesh);
            }

            return AirspaceModel.Place(_root.transform, mesh, material).gameObject;
        }

        private void SpawnWindFarm(LandscapeLayout layout, int chunk, LandscapeAssets assets)
        {
            for (int index = 0; index < WindRotor.Count; index++)
            {
                Vector3 center = layout.GetTurbineHub(chunk, index);
                float rate = Mathf.Lerp(33f, 55f, layout.Sample(chunk, 920 + index));
                float phase = layout.Sample(chunk, 925 + index) * 360f;
                Transform blades = AddVisibleMesh(assets.Rotor, assets.Terrain, isShared: true).transform;
                _rotors.Add(new WindRotor(blades, center, phase, rate));
            }
        }

        private void SpawnTraffic(LandscapeLayout layout, LandscapeGeometry geometry, int index, LandscapeAssets assets)
        {
            float difficulty = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 12f, index));
            int amount = 1;
            if (index > 0 && layout.Sample(index, 947) > 0.48f - 0.38f * difficulty)
            {
                amount = 2;
            }

            float entry = Mathf.Sign(layout.Sample(index, 921) - 0.5f);
            for (int slot = 0; slot < amount; slot++)
            {
                int variant = index * 3 + slot;
                float z = index * LandscapeLayout.ChunkLength + 150f + slot * 166f;
                if (index == 0)
                {
                    z = 352f;
                }

                float side = entry;
                if (slot > 0)
                {
                    side *= -1f;
                }

                Vector3 center = layout.GetRoute(z);
                float swing = Mathf.Lerp(21f, 39f, layout.Sample(variant, 957));
                float separation = 21f - 11f * difficulty;
                if (index % LandscapeLayout.ChunksPerRegion == 1)
                {
                    separation = 26f;
                }

                center.x += side * (separation + swing);
                center.y += side * Mathf.Lerp(-7f, 18f, layout.Sample(variant, 951));
                bool isPass = layout.GetBiome(index).IsFault && (slot > 0 || index == 0);
                if (isPass)
                {
                    Vector3 arch = layout.GetRouteAnchor(index * LandscapeLayout.AnchorsPerChunk + 1);
                    float away = Mathf.Sign(arch.x - layout.GetFaultPass(index).x);
                    center.x = arch.x + away * (swing + 31f);
                }

                float phase = layout.Sample(variant, 953) * Mathf.PI * 2f;
                float frequency = Mathf.Lerp(0.20f, 0.35f, layout.Sample(variant, 959)) + difficulty * 0.12f;
                AddBalloon(layout, geometry, assets, variant, center, phase, swing, frequency);
            }

            bool isRecovery = index % 5 == 4;
            if (index >= 2 && isRecovery == false && layout.Sample(index, 975) < 0.51f + difficulty * 0.49f)
            {
                int variant = index * 3 + 2;
                float z = index * LandscapeLayout.ChunkLength + 72f;
                Vector3 center = layout.GetRoute(z);
                float height = Mathf.Lerp(37f, 70f, layout.Sample(index, 971));
                center.y = Mathf.Clamp(center.y + height, 143f, 171f);
                float phase = layout.Sample(variant, 976) * Mathf.PI * 2f;
                AddBalloon(layout, geometry, assets, variant, center, phase, 35f, 0.26f + 0.12f * difficulty);
            }
        }

        private void AddBalloon(LandscapeLayout layout, LandscapeGeometry geometry, LandscapeAssets assets,
            int variant, Vector3 center, float phase, float swing, float frequency)
        {
            center.y = Mathf.Max(center.y, layout.GetHeight(center.x, center.z) + 35f);
            geometry.BuildBalloon(assets.Draft, variant);
            Mesh hull = assets.Draft.CreateMesh("Drifting survey balloon");
            GameObject balloon = AddVisibleMesh(hull, assets.Terrain);
            _traffic.Add(new AirTraffic(balloon.transform, center, phase, swing, frequency));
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
