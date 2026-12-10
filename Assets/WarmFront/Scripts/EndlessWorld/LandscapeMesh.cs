using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WarmFront.EndlessWorld
{
    public class LandscapeMesh
    {
        public const float Stone = 0f;
        public const float Water = 1f;
        public const float Beacon = 2f;
        public const float Cloud = 3f;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color32> _colors = new List<Color32>();
        private readonly List<Vector2> _surface = new List<Vector2>();
        private readonly List<int> _indices = new List<int>();

        public void AddTriangle(Vector3 first, Vector3 second, Vector3 third, Color color, float surface)
        {
            Vector3 normal = Vector3.Cross(second - first, third - first).normalized;
            int start = _vertices.Count;
            AddVertex(first, normal, color, surface);
            AddVertex(second, normal, color, surface);
            AddVertex(third, normal, color, surface);
            _indices.Add(start);
            _indices.Add(start + 1);
            _indices.Add(start + 2);
        }

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float surface)
        {
            AddTriangle(a, b, c, color, surface);
            AddTriangle(a, c, d, color, surface);
        }

        public void AddTwoSidedQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float surface)
        {
            AddQuad(a, b, c, d, color, surface);
            AddQuad(d, c, b, a, color, surface);
        }

        public void AddThermalRibbon(Vector3 start, Vector3 end, Vector3 width, Color color)
        {
            int first = _vertices.Count;
            Vector3 normal = Vector3.Cross(end - start, width).normalized;
            Color leading = color;
            leading.a *= 0.34f;
            AddVertex(start - width * 0.50f, normal, leading, Cloud, 0f);
            AddVertex(end - width, normal, color, Cloud, 0f);
            AddVertex(end + width, normal, color, Cloud, 1f);
            AddVertex(start + width * 0.50f, normal, leading, Cloud, 1f);
            _indices.Add(first);
            _indices.Add(first + 1);
            _indices.Add(first + 2);
            _indices.Add(first);
            _indices.Add(first + 2);
            _indices.Add(first + 3);
        }

        public Mesh CreateMesh(string name)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            if (_vertices.Count > ushort.MaxValue)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }

            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _surface);
            mesh.SetTriangles(_indices, 0);
            return mesh;
        }

        private void AddVertex(Vector3 point, Vector3 normal, Color color, float surface, float across = 0f)
        {
            _vertices.Add(point);
            _normals.Add(normal);
            _colors.Add(color);
            _surface.Add(new Vector2(surface, across));
        }
    }
}
