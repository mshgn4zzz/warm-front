using System.Collections.Generic;
using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class LandscapePickups
    {
        public const float PickupRadius = 5.65f;
        public const int FaultTrailCount = 11;

        private const float SpinDegreesPerSecond = 92f;
        private const float PhasePerCoin = 31f;

        private readonly Transform[] _tokens;
        private readonly Vector3[] _centers;
        private readonly bool[] _isVisible;

        public LandscapePickups(Transform parent, LandscapeLayout layout, int chunk, Mesh mesh, Material material)
        {
            List<Vector3> locations = new List<Vector3>(48);
            FlightBiome biome = layout.GetBiome(chunk);
            int first = chunk * LandscapeLayout.AnchorsPerChunk;
            for (int anchor = first; anchor < first + LandscapeLayout.AnchorsPerChunk; anchor++)
            {
                CoinTrail trail = new CoinTrail(layout, anchor);
                trail.AddTo(locations);
            }

            if (biome.Crossing != 0f)
            {
                for (int step = -4; step <= 4; step++)
                {
                    locations.Add(layout.GetBonusPoint(chunk, step * 14f));
                }
            }

            if (biome.IsFault)
            {
                AddFaultTrail(layout, chunk, locations);
            }

            _centers = locations.ToArray();
            _tokens = new Transform[_centers.Length];
            _isVisible = new bool[_centers.Length];
            for (int index = 0; index < _tokens.Length; index++)
            {
                _tokens[index] = CreateToken(parent, _centers[index], mesh, material);
            }
        }

        public void Advance(float elapsed, float playerZ)
        {
            float yaw = Mathf.Repeat(elapsed * SpinDegreesPerSecond, 360f);
            for (int index = 0; index < _tokens.Length; index++)
            {
                float depth = _centers[index].z - playerZ;
                bool isVisible = depth > -5f && depth < 350f;
                if (isVisible == false && _isVisible[index] == false)
                {
                    continue;
                }

                Transform token = _tokens[index];
                if (token == null)
                {
                    continue;
                }

                if (_isVisible[index] != isVisible)
                {
                    token.gameObject.SetActive(isVisible);
                    _isVisible[index] = isVisible;
                }

                if (isVisible == false)
                {
                    continue;
                }

                float foreground = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-5f, 9f, depth));
                foreground *= Mathf.SmoothStep(0.66f, 1f, Mathf.InverseLerp(0f, 31f, depth));
                float horizon = Mathf.InverseLerp(350f, 295f, depth);
                token.localScale = Vector3.one * (foreground * horizon);
                token.rotation = Quaternion.AngleAxis(yaw + index * PhasePerCoin, Vector3.up);
            }
        }

        public int Collect(Vector3 start, Vector3 end)
        {
            Vector3 travel = end - start;
            float inverseLength = 1f / Mathf.Max(travel.sqrMagnitude, 0.0001f);
            int coins = 0;
            float near = Mathf.Min(start.z, end.z) - PickupRadius;
            float far = Mathf.Max(start.z, end.z) + PickupRadius;
            for (int index = 0; index < _tokens.Length; index++)
            {
                float depth = _centers[index].z;
                if (depth < near || depth > far)
                {
                    continue;
                }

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

                token.gameObject.SetActive(false);
                _isVisible[index] = false;
                _tokens[index] = null;
                coins++;
            }

            return coins;
        }

        private static Transform CreateToken(Transform parent, Vector3 center, Mesh mesh, Material material)
        {
            Transform token = AirspaceModel.Place(parent, mesh, material);
            token.name = "Flight token";
            token.position = center;
            token.gameObject.SetActive(false);
            return token;
        }

        private static void AddFaultTrail(LandscapeLayout layout, int chunk, List<Vector3> locations)
        {
            const int ApproachTokens = FaultTrailCount - 2;
            Vector3 pass = layout.GetFaultPass(chunk);
            for (int index = 0; index < ApproachTokens; index++)
            {
                float fraction = (float)index / (ApproachTokens - 1);
                float lead = Mathf.Lerp(LandscapeLayout.FaultLead, LandscapeLayout.FaultAlignment, fraction);
                locations.Add(layout.GetFaultApproach(chunk, pass.z - lead));
            }

            locations.Add(pass);
            locations.Add(pass + Vector3.forward * LandscapeLayout.FaultExit);
        }
    }
}
