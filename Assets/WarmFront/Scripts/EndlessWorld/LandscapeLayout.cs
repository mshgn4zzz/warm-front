using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public class LandscapeLayout
    {
        public const float ChunkLength = RouteTicket.RegionLength / (float)ChunksPerRegion;
        public const float RouteSpacing = ChunkLength / 3f;
        public const float LaunchAltitude = 108f;
        public const float FirstAnchor = 116f;
        public const float GroundHalfWidth = 640f;
        public const int AnchorsPerChunk = 3;
        public const int ChunksPerRegion = 2;
        public const float FaultHalfWidth = 10.5f;
        public const float FaultLead = 142f;
        public const float FaultAlignment = 22f;
        public const float FaultExit = 18f;

        private const float TransitionLength = 0.16f * ChunkLength;

        private readonly FlightAtlas _atlas;
        private readonly RegionSequence _regions;
        private readonly RouteSamples _anchors = new RouteSamples();
        private readonly RouteSamples _lifts = new RouteSamples();
        private readonly int _seed;
        private readonly float _bend;
        private readonly float _phase;
        private readonly float _frequency;
        private readonly float _rise;
        private readonly float _noiseOffset;

        public LandscapeLayout(int seed) : this(seed, FlightAtlas.CreateDefault())
        {
        }

        public LandscapeLayout(int seed, FlightAtlas atlas)
        {
            if (atlas == null)
            {
                throw new System.ArgumentNullException(nameof(atlas));
            }

            _seed = seed;
            _atlas = atlas;
            _regions = new RegionSequence(seed, atlas.Count);
            _bend = Mathf.Lerp(44f, 68f, Sample(0, 414));
            _phase = Sample(0, 413) * Mathf.PI * 2f;
            _frequency = Mathf.Lerp(0.52f, 0.79f, Sample(0, 415));
            _rise = Sample(0, 416) * Mathf.PI * 2f;
            _noiseOffset = Sample(0, 991) * 62f + 2f;
        }

        public int BiomeCount => _atlas.Count;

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
            if (_lifts.TryRead(anchor, out Vector3 route))
            {
                return route;
            }

            route = GetRoute(FirstAnchor + anchor * RouteSpacing - 53f);
            const float ThermalOffset = 19f;
            float side = Sample(anchor, 773) * 2f - 1f;
            route.x += side * ThermalOffset;
            _lifts.Store(anchor, route);
            return route;
        }

        public FlightBiome GetBiome(int chunk)
        {
            int region = Mathf.FloorToInt(chunk / (float)ChunksPerRegion);
            return _atlas.Read(_regions.Read(region));
        }

        public Vector3 GetRouteAnchor(int anchor)
        {
            if (anchor == -1)
            {
                return new Vector3(0f, LaunchAltitude, FirstAnchor - RouteSpacing);
            }

            if (anchor == 0)
            {
                return new Vector3(0f, 104f, FirstAnchor);
            }

            if (_anchors.TryRead(anchor, out Vector3 sample))
            {
                return sample;
            }

            float z = FirstAnchor + anchor * RouteSpacing;
            FlightBiome biome = GetBiome(GetChunk(z));
            float heading = anchor * _frequency + _phase;
            float lateral = Mathf.Sin(heading) * _bend + Mathf.Sin(anchor * 1.21f - _phase) * 26f;
            if (anchor == 1)
            {
                lateral *= 0.6f;
            }

            float height = ReadAltitude(anchor, biome);
            if (anchor > 0)
            {
                float previous = ReadAltitude(anchor - 1, GetBiome(GetChunk(z - RouteSpacing)));
                float next = ReadAltitude(anchor + 1, GetBiome(GetChunk(z + RouteSpacing)));
                height = previous * 0.20f + height * 0.60f + next * 0.20f;
            }

            sample = new Vector3(lateral, Mathf.Max(height, 61f), z);
            _anchors.Store(anchor, sample);
            return sample;
        }

        public bool HasWindFarm(int chunk)
        {
            return GetBiome(chunk).HasWindFarm(chunk);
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

        public Vector3 GetPostOffice(int chunk)
        {
            float end = ChunkLength * (chunk + 1);
            Vector3 route = GetRoute(end);
            float side = Mathf.Sign(GetRoute(end - 155f).x - route.x);
            if (GetBiome(chunk).IsFault)
            {
                side = Mathf.Sign(route.x - GetFaultPass(chunk).x);
            }

            float x = route.x + side * 48f;
            float z = end - 7f;
            float floor = Mathf.Max(GetHeight(x, z), 0f);
            return new Vector3(x, Mathf.Max(floor + 37f, route.y - 17f), z);
        }

        public Vector3 GetCrossing(int chunk)
        {
            float z = chunk * ChunkLength + 236f;
            Vector3 route = GetRoute(z);
            route.y += GetBiome(chunk).Crossing;
            return route;
        }

        public Vector3 GetBonusPoint(int chunk, float offset)
        {
            Vector3 crossing = GetCrossing(chunk);
            float z = crossing.z + offset;
            Vector3 route = GetRoute(z);
            float blend = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15f, 144f, Mathf.Abs(offset)));
            float target = crossing.y + GetBiome(chunk).Bypass;
            route.y = Mathf.Lerp(route.y, target, blend);
            return route;
        }

        public Vector3 GetFaultPass(int chunk)
        {
            const float Offset = 41.5f;
            Vector3 arch = GetRouteAnchor(chunk * AnchorsPerChunk + 1);
            Vector3 exit = GetRouteAnchor(chunk * AnchorsPerChunk + 2);
            float side = Mathf.Sign(arch.x - exit.x);
            float x = arch.x + side * Offset;
            float z = exit.z - 4f;
            float ground = GetHeight(x, z);
            float y = Mathf.Max(arch.y - 12f, ground + 33f);
            return new Vector3(x, y, z);
        }

        public Vector3 GetFaultApproach(int chunk, float z)
        {
            const float StartOffset = 5.5f;
            Vector3 pass = GetFaultPass(chunk);
            Vector3 arch = GetRouteAnchor(chunk * AnchorsPerChunk + 1);
            arch.x += Mathf.Sign(pass.x - arch.x) * StartOffset;
            float t = Mathf.InverseLerp(pass.z - FaultLead, pass.z - FaultAlignment, z);
            float progress = Mathf.Lerp(t, Mathf.SmoothStep(0f, 1f, t), 0.18f);
            Vector3 point = Vector3.Lerp(arch, pass, progress);
            point.z = z;
            return point;
        }

        public float ReserveFault(float x, float z, float width, float depth, int side)
        {
            const float Approach = FaultLead + 36f;
            const float Exit = FaultExit + 60f;
            const float Margin = FaultHalfWidth + 21f;
            int first = GetChunk(z - depth - Exit);
            int last = GetChunk(z + depth + Approach);
            for (int index = first; index <= last; index++)
            {
                if (GetBiome(index).IsFault == false)
                {
                    continue;
                }

                Vector3 pass = GetFaultPass(index);
                if (z + depth < pass.z - Approach || z - depth > pass.z + Exit)
                {
                    continue;
                }

                float clearance = width + Margin;
                if (side > 0)
                {
                    x = Mathf.Max(x, pass.x + clearance);
                }
                else
                {
                    x = Mathf.Min(x, pass.x - clearance);
                }
            }

            return x;
        }

        public Vector3 GetRoute(float z)
        {
            if (z >= FirstAnchor - RouteSpacing && z <= FirstAnchor)
            {
                float height = Mathf.Lerp(LaunchAltitude, 104f, z / FirstAnchor);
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
            return GetHeight(x, z, GetRoute(z).x);
        }

        public float GetHeight(float x, float z, float center)
        {
            int chunk = GetChunk(z);
            float variation = Mathf.PerlinNoise(x * 0.0071f + _noiseOffset, z * 0.0059f + _noiseOffset);
            float detail = Mathf.PerlinNoise(x * 0.016f + _noiseOffset, z * 0.013f + _noiseOffset);
            float clearance = Mathf.Abs(x - center);
            FlightBiome biome = GetBiome(chunk);
            float surface = biome.ReadElevation(clearance, variation, detail);
            if (TryReadTransition(chunk, z, biome, out FlightBiome adjacent, out float weight))
            {
                float other = adjacent.ReadElevation(clearance, variation, detail);
                surface = Mathf.Lerp(surface, other, weight);
            }

            float shore = Mathf.InverseLerp(460f, GroundHalfWidth, Mathf.Abs(x));
            return Mathf.Lerp(surface, -14f, Mathf.SmoothStep(0f, 1f, shore));
        }

        public Color ReadGroundColor(Vector3 point, int chunk, float noise, float patch)
        {
            FlightBiome biome = GetBiome(chunk);
            Color surface = biome.ReadColor(point.y, noise, patch);
            if (TryReadTransition(chunk, point.z, biome, out FlightBiome adjacent, out float weight))
            {
                Color other = adjacent.ReadColor(point.y, noise, patch);
                return Color.Lerp(surface, other, weight);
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

        private float ReadAltitude(int anchor, FlightBiome biome)
        {
            if (anchor == 0)
            {
                return 104f;
            }

            float height = biome.Altitude + Mathf.Sin(anchor * 0.63f + _rise) * biome.Amplitude;
            return height + (Sample(anchor, 422) - 0.5f) * 16f;
        }

        private bool TryReadTransition(int chunk, float z, FlightBiome biome, out FlightBiome adjacent,
            out float weight)
        {
            float distance = z - chunk * ChunkLength;
            int neighbor = chunk - 1;
            if (distance > ChunkLength * 0.5f)
            {
                neighbor = chunk + 1;
                distance = ChunkLength - distance;
            }

            weight = 0f;
            adjacent = biome;
            if (distance >= TransitionLength)
            {
                return false;
            }

            adjacent = GetBiome(neighbor);
            if (adjacent == biome)
            {
                return false;
            }

            weight = Mathf.SmoothStep(0.5f, 0f, distance / TransitionLength);
            return true;
        }
    }
}
