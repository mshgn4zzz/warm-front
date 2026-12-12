using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public class PostalLane
    {
        private const int Step = 12;
        private const int CorridorChunks = 3;
        private const int Samples = (RouteTicket.MailInterval - RouteTicket.EnvelopeOffset) / Step + 4;

        private readonly Vector3[] _points = new Vector3[Samples];
        private readonly float[] _coast = new float[Samples];
        private readonly Vector3[] _ceilings = new Vector3[CorridorChunks];
        private int _ceilingCount;

        public Vector3 Letter => _points[0];

        public void SetCourse(LandscapeLayout layout, int leg)
        {
            float start = leg * RouteTicket.MailInterval + RouteTicket.EnvelopeOffset;
            int chunk = LandscapeLayout.GetChunk(start);
            _ceilingCount = 0;
            for (int index = chunk; index < chunk + CorridorChunks; index++)
            {
                FlightBiome biome = layout.GetBiome(index);
                if (biome.IsFault)
                {
                    _ceilings[_ceilingCount++] = layout.GetArchRoof(index, out _);
                }
                else if (biome.Crossing > 0f)
                {
                    _ceilings[_ceilingCount++] = layout.GetCrossing(index) - Vector3.up * 5.5f;
                }
            }

            CoinTrail trail = new CoinTrail(layout, chunk * LandscapeLayout.AnchorsPerChunk);
            Vector3 first = trail.ReadPoint(0);
            Vector3 last = trail.ReadPoint(CoinTrail.Count - 1);
            Vector3 direction = (last - first) / (last.z - first.z);
            for (int index = 0; index < _points.Length; index++)
            {
                float z = start + Step * index;
                Vector3 onTrail = first + direction * (z - first.z);
                Vector3 path = layout.GetRoute(z);
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(last.z - 10f, last.z + 78f, z));
                Vector3 point = Vector3.Lerp(onTrail, path, blend);
                point.y = Mathf.Max(point.y, layout.GetHeight(point.x, z, path.x) + 17f);
                _points[index] = point;
                _coast[index] = ReadCoast(layout, z);
            }
        }

        public float LimitHeight(float z, float altitude, float headroom)
        {
            for (int index = 0; index < _ceilingCount; index++)
            {
                Vector3 deck = _ceilings[index];
                float ramp = Mathf.Max(0f, Mathf.Abs(z - deck.z) - 38f);
                float limit = deck.y - 0.9f - headroom + 0.0048f * ramp * ramp;
                altitude = Mathf.Min(altitude, limit);
            }

            return altitude;
        }

        public Vector3 SampleCourier(float z, CourierKind kind)
        {
            Vector3 point = Sample(z);
            float progress = Mathf.InverseLerp(0f, 750f, z - Letter.z);
            switch (kind)
            {
                case CourierKind.Balloon:
                    point.y += 25f * progress;
                    break;

                case CourierKind.Airship:
                    point.y = LimitHeight(z, point.y, 26f);
                    break;

                case CourierKind.Helicopter:
                    point.y = LimitHeight(z, point.y, 15.4f);
                    break;

                case CourierKind.Floatplane:
                    float index = Mathf.Clamp((z - Letter.z) / Step, 0f, _coast.Length - 1f);
                    int first = Mathf.Min(Mathf.FloorToInt(index), _coast.Length - 2);
                    float sea = Mathf.Lerp(_coast[first], _coast[first + 1], index - first);
                    point.y = Mathf.Lerp(point.y, 20f + 2.33f * Mathf.Cos(z * 0.023f), sea);
                    break;

                case CourierKind.Racer:
                    point.x += 3.29f * Mathf.Sin(z * 0.031f);
                    point.y += 3.17f * Mathf.Cos(z * 0.018f);
                    break;
            }

            return point;
        }

        public Vector3 Sample(float z)
        {
            float index = Mathf.Clamp((z - Letter.z) / Step, 0f, _points.Length - 1);
            int lower = Mathf.Min(Mathf.FloorToInt(index), _points.Length - 2);
            float t = index - lower;
            Vector3 a = _points[lower];
            Vector3 b = _points[lower + 1];
            Vector3 before = 2f * a - b;
            if (lower > 0)
            {
                before = _points[lower - 1];
            }

            Vector3 after = 2f * b - a;
            if (lower + 2 < _points.Length)
            {
                after = _points[lower + 2];
            }

            Vector3 arrival = (b - before) * 0.5f;
            Vector3 departure = (after - a) * 0.5f;
            Vector3 arc = (b - a) * (3f - 2f * t);
            Vector3 point = a + t * (arrival * (1f - t) * (1f - t) + t * (arc - departure * (1f - t)));
            point.z = z;
            return point;
        }

        private static float ReadCoast(LandscapeLayout layout, float z)
        {
            if (layout.GetBiome(LandscapeLayout.GetChunk(z)).Name != "Ocean")
            {
                return 0f;
            }

            float progress = Mathf.Repeat(z, RouteTicket.RegionLength);
            float edge = Mathf.Min(progress, RouteTicket.RegionLength - progress);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(55f, 347f, edge));
        }
    }
}
