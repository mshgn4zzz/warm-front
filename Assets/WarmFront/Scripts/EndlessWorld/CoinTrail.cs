using System;
using System.Collections.Generic;
using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public readonly struct CoinTrail
    {
        public const int Count = CoinStreak.Target + 1;

        private const float MinAltitude = 55f;
        private const float MaxAltitude = ArcadeFlightDynamics.Ceiling - 10f;
        private const float GroundClearance = 17f;
        private const float MaxBankSlope = 0.35f;
        private const float MaxPitchSlope = 0.25f;

        private readonly LandscapeLayout _layout;
        private readonly Vector3 _center;
        private readonly Vector3 _span;
        private readonly Vector3 _fork;
        private readonly float _lift;
        private readonly bool _isLaunch;

        public CoinTrail(LandscapeLayout layout, int anchor)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            _layout = layout;
            _isLaunch = anchor == 0;
            Vector3 air = layout.GetLiftCenter(anchor);
            Vector3 center = layout.GetRoute(air.z);
            int chunk = LandscapeLayout.GetChunk(air.z);
            FlightBiome biome = layout.GetBiome(chunk);
            bool isMiddle = anchor == chunk * LandscapeLayout.AnchorsPerChunk + 1;
            bool isReserved = isMiddle && (biome.IsFault || biome.Crossing != 0f);
            bool isPostal = chunk >= 0 && (chunk + 1) % LandscapeLayout.ChunksPerRegion == 0 &&
                anchor == chunk * LandscapeLayout.AnchorsPerChunk;
            float length = Mathf.Lerp(66f, 80f, layout.Sample(anchor, 821));
            if (isPostal)
            {
                const float RunIn = 18f;
                length = 72f;
                int leg = chunk / LandscapeLayout.ChunksPerRegion;
                float marker = leg * RouteTicket.RegionLength + RouteTicket.EnvelopeOffset;
                center = layout.GetRoute(marker + RunIn + length * 0.5f);
            }

            Vector3 start = layout.GetRoute(center.z - length * 0.5f);
            Vector3 end = layout.GetRoute(center.z + length * 0.5f);
            Vector3 delta = end - start;
            _lift = new ThermalVolume(air).ReadStrength(center);

            if (_isLaunch)
            {
                center.x = 0f;
                center.y = LandscapeLayout.LaunchAltitude;
                _center = center;
                _span = new Vector3(Mathf.Sign(air.x) * 8.6f, 0f, length);
                _fork = Vector3.zero;
                return;
            }

            float bank = Mathf.Clamp(delta.x, -length * MaxBankSlope, length * MaxBankSlope);
            float climb = ReadClimb(delta.y, length, _lift);
            if (isReserved)
            {
                Vector3 target = layout.GetRouteAnchor(anchor);
                if (biome.Crossing != 0f)
                {
                    target = layout.GetCrossing(chunk);
                    target.y -= biome.Crossing;
                }

                float offset = Mathf.Min(0.5f, (target.z - center.z) / length);
                center.y = target.y - offset * climb;
            }
            else if (isPostal == false)
            {
                center.y += Mathf.Lerp(-9f, 18f, layout.Sample(anchor, 839));
                center.x += (air.x - center.x) * 0.27f;
            }

            center.y = Mathf.Clamp(center.y, MinAltitude + 10f, MaxAltitude - 10f);
            _center = center;
            _span = new Vector3(bank, climb, length);
            _fork = Vector3.zero;
            if (isReserved == false && isPostal == false && layout.Sample(anchor, 827) > 0.56f)
            {
                _fork = ReadFork(layout, anchor, center);
            }
        }

        public void AddTo(List<Vector3> locations)
        {
            if (locations == null)
            {
                throw new ArgumentNullException(nameof(locations));
            }

            int first = locations.Count;
            for (int i = 0; i < Count; i++)
            {
                locations.Add(ReadPoint(i));
            }

            if (_fork == Vector3.zero)
            {
                return;
            }

            for (int i = 0; i < Count; i++)
            {
                float t = i / (float)(Count - 1);
                Vector3 point = locations[first + i] + _fork * (0.82f + 0.18f * Mathf.Sin(Mathf.PI * t));
                locations.Add(Constrain(point));
            }
        }

        public Vector3 ReadPoint(int index)
        {
            if (index < 0 || index >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            float t = index / (float)(Count - 1);
            Vector3 point = _center + _span * (t - 0.5f);
            if (_isLaunch)
            {
                point.x = _span.x * t * t;
                float rise = Mathf.Lerp(2f, 16f, _lift);
                point.y += Mathf.SmoothStep(0f, rise, Mathf.InverseLerp(20f, 108f, point.z));
            }
            else
            {
                point.y += (t - 0.5f) * (1f - t) * t * _lift * 9f;
            }

            return Constrain(point);
        }

        private static float ReadClimb(float slope, float length, float lift)
        {
            float drift = length * Mathf.Lerp(0.06f, 0.21f, lift);
            float climb = slope * 0.64f + drift;
            if (Mathf.Abs(climb) < 6f)
            {
                climb = Mathf.Sign(climb) * 6f;
            }

            return Mathf.Clamp(climb, -MaxPitchSlope * length, MaxPitchSlope * length);
        }

        private static Vector3 ReadFork(LandscapeLayout layout, int anchor, Vector3 center)
        {
            int chunk = LandscapeLayout.GetChunk(center.z);
            float side = Mathf.Sign(layout.Sample(anchor, 823) - 0.5f);
            bool isExit = (anchor + 1) % LandscapeLayout.AnchorsPerChunk == 0;
            if (isExit && layout.GetBiome(chunk).IsFault)
            {
                side = Mathf.Sign(center.x - layout.GetFaultPass(chunk).x);
            }

            float width = Mathf.Lerp(13f, 19f, layout.Sample(anchor, 829)) * side;
            float offset = Mathf.Lerp(23f, 32f, layout.Sample(anchor, 847));
            if (center.y > 130f || (center.y > 96f && layout.Sample(anchor, 853) < 0.36f))
            {
                offset *= -1f;
            }

            return new Vector3(width, offset, 0f);
        }

        private Vector3 Constrain(Vector3 point)
        {
            float floor = Mathf.Max(MinAltitude, _layout.GetHeight(point.x, point.z) + GroundClearance);
            point.y = Mathf.Clamp(point.y, floor, MaxAltitude);
            return point;
        }
    }
}
