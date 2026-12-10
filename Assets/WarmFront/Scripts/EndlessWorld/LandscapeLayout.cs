using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class LandscapeLayout
    {
        public const float ChunkLength = 450f;
        public const float RouteSpacing = ChunkLength / 3f;
        public const float FirstGate = 116f;
        public const float GroundHalfWidth = 640f;
        public const int GatesPerChunk = 3;
        public const float GateRimWidth = 2.1f;
        public const float GateMarkerHeight = 1.65f;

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
            return Mathf.RoundToInt((z - FirstGate + 53f) / RouteSpacing);
        }

        public Vector3 GetLiftCenter(int gate)
        {
            Vector3 route = GetRoute(GetGate(gate).z - 53f);
            const float ThermalOffset = 19f;
            float side = Sample(gate, 773) * 2f - 1f;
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

            int index = (region % 3 + 3) % 3;
            return (FlightBiome)index;
        }

        public Vector3 GetGate(int gate)
        {
            if (gate == 0)
            {
                return new Vector3(0f, 104f, FirstGate);
            }

            float z = FirstGate + gate * RouteSpacing;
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
                    swing = 51f;
                    break;
            }

            float heading = gate * 0.68f + Sample(0, 413) * Mathf.PI;
            float lateral = Mathf.Sin(heading) * 62f + Mathf.Sin(gate * 1.33f) * 32f;
            float height = baseline + Mathf.Sin(gate * 0.63f + 0.8f) * swing;
            height += (Sample(gate, 422) - 0.5f) * 16f;
            return new Vector3(lateral, height, z);
        }

        public float GetGateClearRadius(int gate)
        {
            if (gate == 0)
            {
                return 22.8f;
            }

            return Mathf.Lerp(14f, 22.8f, Sample(gate, 809));
        }

        public Vector3 GetFaultPass(int chunk)
        {
            Vector3 route = GetGate(chunk * GatesPerChunk + 2);
            route.z -= 11f;
            float side = Mathf.Sign(Sample(chunk, 587) - 0.5f);
            route.x += side * 72f;
            route.y = Mathf.Max(route.y - 36f, GetHeight(route.x, route.z) + 32f);
            return route;
        }

        public Vector3 GetRoute(float z)
        {
            if (z >= 0f && z <= FirstGate)
            {
                float height = Mathf.Lerp(108f, 104f, z / FirstGate);
                return new Vector3(0f, height, z);
            }

            float index = (z - FirstGate) / RouteSpacing;
            int gate = Mathf.FloorToInt(index);
            float t = index - gate;
            Vector3 a = GetGate(gate - 1);
            Vector3 b = GetGate(gate);
            Vector3 c = GetGate(gate + 1);
            Vector3 d = GetGate(gate + 2);
            Vector3 startTangent = (c - a) * 0.5f;
            Vector3 endTangent = (d - b) * 0.5f;
            float squared = t * t;
            float cubed = squared * t;
            Vector3 route = (2f * cubed - 3f * squared + 1f) * b + (cubed - 2f * squared + t) * startTangent;
            route += (-2f * cubed + 3f * squared) * c + (cubed - squared) * endTangent;
            route.z = z;
            return route;
        }

        public Vector3 GetRouteDirection(float z)
        {
            return (GetRoute(z + 3f) - GetRoute(z - 3f)).normalized;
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

                case FlightBiome.Ocean:
                    return -14f + detail * 3f;

                default:
                    float slope = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(50f, 350f, clearance));
                    return Mathf.Lerp(-14f, 5f + detail * 9f + slope * (broad * 152f + 41f), edge);
            }
        }
    }
}
