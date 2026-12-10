using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WarmFront.EndlessWorld
{
    public class LandscapePickups
    {
        public const float PickupRadius = 4.65f;

        private const float SpinDegreesPerSecond = 92f;
        private const float PhasePerCoin = 31f;
        private const int TrailSize = 4;
        private const int SideTrailSize = 7;

        private readonly Transform[] _tokens;
        private readonly Vector3[] _centers;

        private ulong _collected;

        public LandscapePickups(Transform parent, LandscapeLayout layout, int chunk, Mesh mesh, Material material,
            ulong collected)
        {
            _collected = collected;
            List<Vector3> locations = new List<Vector3>(32);
            int first = chunk * LandscapeLayout.AnchorsPerChunk;
            for (int anchor = first; anchor < first + LandscapeLayout.AnchorsPerChunk; anchor++)
            {
                AddCoinTrail(layout, anchor, locations);
                if (anchor != 0 && layout.Sample(anchor, 827) > 0.67f)
                {
                    AddCoinBranch(layout, anchor, locations);
                }
            }

            if (LandscapeLayout.GetBiome(chunk) == FlightBiome.Mountains)
            {
                AddFaultTrail(layout, chunk, locations);
            }

            if (locations.Count > 64)
            {
                throw new System.InvalidOperationException("The section exceeded its pickup mask capacity.");
            }

            _centers = locations.ToArray();
            _tokens = new Transform[_centers.Length];
            for (int index = 0; index < _tokens.Length; index++)
            {
                if (IsCollected(index) == false)
                {
                    _tokens[index] = CreateToken(parent, _centers[index], mesh, material);
                }
            }
        }

        public ulong Collected => _collected;

        public void Advance(float elapsed)
        {
            float yaw = Mathf.Repeat(elapsed * SpinDegreesPerSecond, 360f);
            for (int index = 0; index < _tokens.Length; index++)
            {
                Transform token = _tokens[index];
                if (token != null)
                {
                    token.rotation = Quaternion.AngleAxis(yaw + index * PhasePerCoin, Vector3.up);
                }
            }
        }

        public int Collect(Vector3 start, Vector3 end)
        {
            Vector3 travel = end - start;
            float inverseLength = 1f / Mathf.Max(travel.sqrMagnitude, 0.0001f);
            int coins = 0;
            for (int index = 0; index < _tokens.Length; index++)
            {
                Transform token = _tokens[index];
                if (token == null)
                {
                    continue;
                }

                Vector3 offset = _centers[index] - start;
                float closest = Mathf.Clamp01(Vector3.Dot(offset, travel) * inverseLength);
                if ((offset - travel * closest).sqrMagnitude > PickupRadius * PickupRadius)
                {
                    continue;
                }

                _collected |= 1UL << index;
                token.gameObject.SetActive(false);
                _tokens[index] = null;
                coins++;
            }

            return coins;
        }

        private static Transform CreateToken(Transform parent, Vector3 center, Mesh mesh, Material material)
        {
            GameObject token = new GameObject("Flight token");
            token.transform.SetParent(parent, false);
            token.transform.position = center;
            token.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = token.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return token.transform;
        }

        private static void AddCoinTrail(LandscapeLayout layout, int anchor, List<Vector3> locations)
        {
            float stop = layout.GetRouteAnchor(anchor).z;
            float spacing = Mathf.Lerp(7f, 11f, layout.Sample(anchor, 821));
            for (int coin = 0; coin < TrailSize; coin++)
            {
                locations.Add(layout.GetRoute(stop - 10f - spacing * coin));
            }
        }

        private static void AddCoinBranch(LandscapeLayout layout, int anchor, List<Vector3> locations)
        {
            float stop = layout.GetRouteAnchor(anchor).z;
            float side = Mathf.Sign(layout.Sample(anchor, 823) - 0.5f);
            float breadth = Mathf.Lerp(36f, 68f, layout.Sample(anchor, 829)) * side;
            float climb = Mathf.Lerp(-43f, 34f, layout.Sample(anchor, 839));
            for (int coin = 0; coin < SideTrailSize; coin++)
            {
                float z = stop - 83f + coin * 11f;
                Vector3 position = layout.GetRoute(z);
                float arch = Mathf.Sin(coin / (float)SideTrailSize * Mathf.PI);
                position.x += breadth * arch;
                position.y = Mathf.Max(position.y + climb * arch, layout.GetHeight(position.x, z) + 10f);
                locations.Add(position);
            }
        }

        private static void AddFaultTrail(LandscapeLayout layout, int chunk, List<Vector3> locations)
        {
            Vector3 pass = layout.GetFaultPass(chunk);
            Vector3 entrance = layout.GetRoute(pass.z - 81f);
            for (int index = 0; index < SideTrailSize; index++)
            {
                float t = Mathf.SmoothStep(0f, 1f, (index + 1) / 5f);
                Vector3 position = Vector3.Lerp(entrance, pass, t);
                position.z = pass.z - 69f + index * 14f;
                locations.Add(position);
            }
        }

        private bool IsCollected(int index)
        {
            return (_collected & (1UL << index)) != 0;
        }
    }
}
