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

        public LandscapeChunk(Transform parent, LandscapeLayout layout, int index, Material worldMaterial, Sprite cloud,
            Material cloudMaterial, Material liftMaterial,
            int collisionLayer, ulong collected)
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
                LandscapeMesh thermals = new LandscapeMesh();
                AddLiftRibbons(thermals, layout, index);
                AddVisibleMesh(thermals.CreateMesh("Thermal ribbons"), liftMaterial);
            }

            _pickups = new LandscapePickups(layout, index, collected);
            AddVisibleMesh(_pickups.Mesh, worldMaterial);
            SpawnTraffic(layout, geometry, index, worldMaterial);
            AddCloudPrint(layout, index, cloud, cloudMaterial);
        }

        public ulong Collected => _pickups.Collected;

        public void Advance(float elapsed)
        {
            foreach (AirTraffic obstacle in _traffic)
            {
                obstacle.Advance(elapsed);
            }
        }

        public bool TryHit(Vector3 start, Vector3 end, float radius, out float fraction)
        {
            fraction = float.PositiveInfinity;
            foreach (AirTraffic obstacle in _traffic)
            {
                if (obstacle.TryHit(start, end, radius, out float collision))
                {
                    fraction = Mathf.Min(fraction, collision);
                }
            }

            return fraction <= 1f;
        }

        public bool Collect(Vector3 start, Vector3 end, out int coins, out int gates)
        {
            return _pickups.Collect(start, end, out coins, out gates);
        }

        public void ReadGuide(Vector3 position, Vector3 forward, ref float best, ref Vector3 guide)
        {
            _pickups.ReadGuide(position, forward, ref best, ref guide);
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
            _meshes.Add(mesh);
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

        private static void AddLiftRibbons(LandscapeMesh mesh, LandscapeLayout layout, int chunk)
        {
            float start = chunk * LandscapeLayout.ChunkLength;
            int first = LandscapeLayout.GetLiftIndex(start);
            int last = LandscapeLayout.GetLiftIndex(start + LandscapeLayout.ChunkLength);
            Color opacity = new Color32(255, 255, 255, 155);
            for (int gate = first; gate <= last; gate++)
            {
                Vector3 center = layout.GetLiftCenter(gate);
                if (gate == 0 || LandscapeLayout.GetChunk(center.z) != chunk)
                {
                    continue;
                }

                for (int ribbon = 0; ribbon < 5; ribbon++)
                {
                    float phase = ribbon * (Mathf.PI * 2f / 5f) + layout.Sample(gate, 973);
                    for (int fragment = 0; fragment < 3; fragment++)
                    {
                        int step = fragment * 3 + ribbon % 3;
                        Vector3 bottom = GetRibbonPoint(center, phase, step);
                        Vector3 top = GetRibbonPoint(center, phase, step + 1);
                        Vector3 thickness = Vector3.Cross(top - bottom, Vector3.up).normalized * 0.46f;
                        mesh.AddThermalRibbon(bottom, top, thickness, opacity);
                    }
                }
            }
        }

        private static Vector3 GetRibbonPoint(Vector3 center, float phase, int step)
        {
            float angle = phase + step * 0.29f;
            float radius = 23f + step * 1.8f;
            return center + new Vector3(Mathf.Sin(angle) * radius, -24f + step * 8f, Mathf.Cos(angle) * radius);
        }
    }
}
