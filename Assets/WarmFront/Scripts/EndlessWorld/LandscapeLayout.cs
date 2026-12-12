using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class LandscapeLayout
    {
        public const float ChunkLength = 450f;
        public const float RouteSpacing = ChunkLength / 3f;
        public const float FirstAnchor = 116f;
        public const float GroundHalfWidth = 640f;
        public const int AnchorsPerChunk = 3;

        private readonly int _seed;
        private readonly float _noiseOffset;

        public LandscapeLayout(int seed)
        {
            _seed = seed;
            _noiseOffset = Sample(0, 991) * 62f + 2f;
        }

        public static int GetChunk(float z)
        {
            return Mathf.FloorToInt(z / ChunkLength);
        }

        public static int GetLiftIndex(float z)
        {
            return Mathf.RoundToInt((z - FirstAnchor + 53f) / RouteSpacing);
        }

        public Vector3 GetLiftCenter(int anchor)
        {
            Vector3 route = GetRoute(GetRouteAnchor(anchor).z - 53f);
            const float ThermalOffset = 19f;
            float side = Sample(anchor, 773) * 2f - 1f;
            route.x += side * ThermalOffset;
            return route;
        }

        public static FlightBiome GetBiome(int chunk)
        {
            int region = Mathf.FloorToInt(chunk * 0.5f);
            if (chunk < 0)
            {
                region = Mathf.FloorToInt((chunk + 1) * 0.5f);
            }

            const int Count = (int)FlightBiome.Harbor + 1;
            int index = (region % Count + Count) % Count;
            return (FlightBiome)index;
        }

        public Vector3 GetRouteAnchor(int anchor)
        {
            if (anchor == 0)
            {
                return new Vector3(0f, 104f, FirstAnchor);
            }

            float z = FirstAnchor + anchor * RouteSpacing;
            FlightBiome biome = GetBiome(GetChunk(z));
            float baseline = 109f;
            float swing = 32f;
            switch (biome)
            {
                case FlightBiome.Fields:
                    baseline = 87f;
                    swing = 39f;
                    break;

                case FlightBiome.Ocean:
                    baseline = 100f;
                    swing = 43f;
                    break;

                case FlightBiome.Glacier:
                    baseline = 122f;
                    swing = 27f;
                    break;

                case FlightBiome.Mesa:
                    baseline = 104f;
                    swing = 32f;
                    break;

                case FlightBiome.Harbor:
                    baseline = 89f;
                    swing = 26f;
                    break;
            }

            float heading = anchor * 0.68f + Sample(0, 413) * Mathf.PI;
            float lateral = Mathf.Sin(heading) * 62f + Mathf.Sin(anchor * 1.33f) * 32f;
            float height = baseline + Mathf.Sin(anchor * 0.63f + 0.8f) * swing;
            height += (Sample(anchor, 422) - 0.5f) * 16f;
            return new Vector3(lateral, height, z);
        }

        public static bool HasWindFarm(int chunk)
        {
            FlightBiome biome = GetBiome(chunk);
            return biome == FlightBiome.Fields || (biome == FlightBiome.Ocean && chunk % 2 != 0);
        }

        public Vector3 GetTurbineHub(int chunk, int index)
        {
            float z = chunk * ChunkLength + 88f + index * 138f;
            Vector3 center = GetRoute(z);
            float side = Mathf.Sign(Sample(chunk, 813) - 0.5f);
            if (index % 2 == 0)
            {
                side *= -1f;
            }

            center.x += side * 49f;
            center.y = Mathf.Max(center.y, GetHeight(center.x, z) + WindRotor.Length + 7f);
            return center;
        }

        public Vector3 GetCrossing(int chunk)
        {
            float z = chunk * ChunkLength + 236f;
            Vector3 route = GetRoute(z);
            if (GetBiome(chunk) == FlightBiome.Mesa)
            {
                route.y += 21f;
            }
            else
            {
                route.y -= 24f;
            }

            return route;
        }

        public Vector3 GetBonusPoint(int chunk, float offset)
        {
            Vector3 crossing = GetCrossing(chunk);
            float z = crossing.z + offset;
            Vector3 route = GetRoute(z);
            float blend = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15f, 144f, Mathf.Abs(offset)));
            float target = crossing.y - 20f;
            if (GetBiome(chunk) == FlightBiome.Mesa)
            {
                target = crossing.y + 16f;
            }

            route.y = Mathf.Lerp(route.y, target, blend);
            return route;
        }

        public Vector3 GetFaultPass(int chunk)
        {
            Vector3 route = GetRouteAnchor(chunk * AnchorsPerChunk + 2);
            route.z -= 11f;
            float side = Mathf.Sign(Sample(chunk, 587) - 0.5f);
            route.x += side * 72f;
            route.y = Mathf.Max(route.y - 36f, GetHeight(route.x, route.z) + 32f);
            return route;
        }

        public Vector3 GetRoute(float z)
        {
            if (z >= 0f && z <= FirstAnchor)
            {
                float height = Mathf.Lerp(108f, 104f, z / FirstAnchor);
                return new Vector3(0f, height, z);
            }

            float index = (z - FirstAnchor) / RouteSpacing;
            int anchor = Mathf.FloorToInt(index);
            float t = index - anchor;
            Vector3 a = GetRouteAnchor(anchor - 1);
            Vector3 b = GetRouteAnchor(anchor);
            Vector3 c = GetRouteAnchor(anchor + 1);
            Vector3 d = GetRouteAnchor(anchor + 2);
            Vector3 startTangent = (c - a) * 0.5f;
            Vector3 endTangent = (d - b) * 0.5f;
            float squared = t * t;
            float cubed = squared * t;
            Vector3 route = (2f * cubed - 3f * squared + 1f) * b + (cubed - 2f * squared + t) * startTangent;
            route += (-2f * cubed + 3f * squared) * c + (cubed - squared) * endTangent;
            route.z = z;
            return route;
        }

        public float GetHeight(float x, float z)
        {
            int chunk = GetChunk(z);
            float along = (z - chunk * ChunkLength) / ChunkLength;
            float variation = Mathf.PerlinNoise(x * 0.0071f + _noiseOffset, z * 0.0059f + _noiseOffset);
            float detail = Mathf.PerlinNoise(x * 0.016f + _noiseOffset, z * 0.013f + _noiseOffset);
            float clearance = Mathf.Abs(x - GetRoute(z).x);
            FlightBiome biome = GetBiome(chunk);
            float surface = GetBiomeHeight(biome, clearance, x, variation, detail);
            const float Transition = 0.16f;
            if (along < Transition)
            {
                float previous = GetBiomeHeight(GetBiome(chunk - 1), clearance, x, variation, detail);
                return Mathf.Lerp(previous, surface, Mathf.SmoothStep(0.5f, 1f, along / Transition));
            }

            if (along > 1f - Transition)
            {
                float next = GetBiomeHeight(GetBiome(chunk + 1), clearance, x, variation, detail);
                return Mathf.Lerp(surface, next, Mathf.SmoothStep(0f, 0.5f, (along - 1f + Transition) / Transition));
            }

            return surface;
        }

        public float Sample(int index, int salt)
        {
            uint bits;
            unchecked
            {
                bits = (uint)_seed * 0x9E3779B9u + (uint)index * 0x85EBCA6Bu + (uint)salt * 0xC2B2AE35u;
                bits = ((bits >> 16) ^ bits) * 0x45D9F3Bu;
                bits = ((bits >> 16) ^ bits) * 0x45D9F3Bu;
                bits = (bits >> 16) ^ bits;
            }

            return (bits & 0xFFFFFFu) / 16777216f;
        }

        private static float GetBiomeHeight(FlightBiome biome, float clearance, float x, float broad, float detail)
        {
            float edge = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(460f, GroundHalfWidth, Mathf.Abs(x)));
            switch (biome)
            {
                case FlightBiome.Fields:
                    return Mathf.Lerp(-14f, 7f + broad * 25f + detail * 9f, edge);

                case FlightBiome.Glacier:
                    float valley = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(34f, 240f, clearance));
                    return Mathf.Lerp(-14f, 20f + detail * 15f + valley * (broad * 115f + 32f), edge);

                case FlightBiome.Mesa:
                    float dune = Mathf.Abs(0.5f - broad) * 63f;
                    return Mathf.Lerp(-14f, 8f + dune + detail * 17f, edge);

                case FlightBiome.Harbor:
                case FlightBiome.Ocean:
                    return -14f + detail * 3f;

                default:
                    float slope = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(50f, 350f, clearance));
                    return Mathf.Lerp(-14f, 5f + detail * 9f + slope * (broad * 152f + 41f), edge);
            }
        }
    }
}
