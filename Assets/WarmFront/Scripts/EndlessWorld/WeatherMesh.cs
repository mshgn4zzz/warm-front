using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WarmFront.EndlessWorld
{
    public class WeatherMesh
    {
        private const float Fleck = 0f;
        private const float Spark = 1f;
        private const float Halo = 2f;
        private const float Beam = 3f;
        private const float DriftingMargin = 14f;

        private readonly List<Vector3> _centers = new List<Vector3>();
        private readonly List<Color32> _tints = new List<Color32>();
        private readonly List<Vector4> _corners = new List<Vector4>();
        private readonly List<int> _indices = new List<int>();
        private float _extent = DriftingMargin;

        public int VertexCount => _centers.Count;

        public void AddBeacon(Vector3 center, float range, Color color)
        {
            if (range <= 0f)
            {
                throw new System.ArgumentOutOfRangeException(nameof(range));
            }

            _extent = Mathf.Max(_extent, range);
            AddQuad(center, color, Beam, new Vector3(0f, -1f, range), new Vector3(0f, 1f, range),
                new Vector3(1f, 1f, range), new Vector3(1f, -1f, range));
            AddQuad(center, color, Halo, Vector3.left, Vector3.up, Vector3.right, Vector3.down);
        }

        public void AddSpark(Vector3 center, float width, Color color)
        {
            Vector3 across = Vector3.right * width;
            Vector3 upright = Vector3.up * (width * 1.8f);
            AddQuad(center, color, Spark, -across, upright, across, -upright);
        }

        public void AddFleck(Vector3 center, Vector3 width, Vector3 height, Color color)
        {
            AddQuad(center, color, Fleck, -width, height, width, -height);
        }

        public Mesh CreateMesh()
        {
            Mesh mesh = new Mesh { name = "Airborne flecks" };
            if (_centers.Count > ushort.MaxValue)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }

            mesh.SetVertices(_centers);
            mesh.SetColors(_tints);
            mesh.SetUVs(0, _corners);
            mesh.SetTriangles(_indices, 0);
            Bounds bounds = mesh.bounds;
            bounds.Expand(_extent * 2f);
            mesh.bounds = bounds;

            _centers.Clear();
            _tints.Clear();
            _corners.Clear();
            _indices.Clear();
            _extent = DriftingMargin;
            return mesh;
        }

        private void AddQuad(Vector3 center, Color32 color, float style, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int start = _centers.Count;
            for (int i = 0; i < 4; i++)
            {
                _centers.Add(center);
                _tints.Add(color);
            }

            _corners.Add(new Vector4(a.x, a.y, a.z, style));
            _corners.Add(new Vector4(b.x, b.y, b.z, style));
            _corners.Add(new Vector4(c.x, c.y, c.z, style));
            _corners.Add(new Vector4(d.x, d.y, d.z, style));
            _indices.Add(start);
            _indices.Add(start + 1);
            _indices.Add(start + 2);
            _indices.Add(start);
            _indices.Add(start + 2);
            _indices.Add(start + 3);
        }
    }
}
