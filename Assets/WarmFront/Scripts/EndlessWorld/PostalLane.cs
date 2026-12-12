using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public class PostalLane
    {
        private const float Step = 12f;
        private const int Samples = 39;

        private readonly Vector3[] _points = new Vector3[Samples];

        public Vector3 Letter => _points[0];
        public Vector3 PostOffice { get; private set; }

        public void SetCourse(LandscapeLayout layout, int leg)
        {
            int chunk = leg * LandscapeLayout.ChunksPerRegion + 1;
            PostOffice = layout.GetPostOffice(chunk);
            CoinTrail trail = new CoinTrail(layout, chunk * LandscapeLayout.AnchorsPerChunk);
            Vector3 first = trail.ReadPoint(0);
            Vector3 last = trail.ReadPoint(CoinTrail.Count - 1);
            Vector3 direction = (last - first) / (last.z - first.z);
            float start = leg * RouteTicket.RegionLength + RouteTicket.EnvelopeOffset;
            for (int index = 0; index < _points.Length; index++)
            {
                float z = start + Step * index;
                Vector3 onTrail = first + direction * (z - first.z);
                Vector3 path = layout.GetRoute(z);
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(last.z - 10f, last.z + 78f, z));
                Vector3 point = Vector3.Lerp(onTrail, path, blend);
                point.y = Mathf.Max(point.y, layout.GetHeight(point.x, z, path.x) + 17f);
                _points[index] = point;
            }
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
    }
}
