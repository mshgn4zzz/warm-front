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

        public void SetCourse(LandscapeLayout layout, int leg)
        {
            int chunk = leg * LandscapeLayout.ChunksPerRegion + 1;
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

        public Vector3 Sample(float z, float clearance = 0f)
        {
            float index = Mathf.Clamp((z - Letter.z) / Step, 0f, _points.Length - 1);
            int lower = Mathf.Min(Mathf.FloorToInt(index), _points.Length - 2);
            Vector3 point = Vector3.LerpUnclamped(_points[lower], _points[lower + 1], index - lower);
            float progress = Mathf.InverseLerp(110f, 185f, z - Letter.z);
            point.y += Mathf.SmoothStep(clearance, 0f, progress);
            return point;
        }
    }
}
