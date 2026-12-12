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
        public const float Lamp = 4f;
        public const float Lava = 5f;
        public const float Vapor = 6f;
        public const float Focal = 7f;
        public const float Gull = 8f;
        public const float Pennant = 9f;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color32> _colors = new List<Color32>();
        private readonly List<Vector2> _surface = new List<Vector2>();
        private readonly List<int> _indices = new List<int>();
        private readonly List<ObstacleInset> _obstacles = new List<ObstacleInset>();

        public int VertexCount => _vertices.Count;

        public void MarkObstacle(int first, float surface = Stone)
        {
            if (surface == Stone)
            {
                _obstacles.Add(new ObstacleInset(first, _vertices.Count));
            }
        }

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
            Vector3 normal = Vector3.Cross(c - a, d - b).normalized;
            int start = _vertices.Count;
            AddVertex(a, normal, color, surface);
            AddVertex(b, normal, color, surface);
            AddVertex(c, normal, color, surface);
            AddVertex(d, normal, color, surface);
            AddQuadIndices(start);
        }

        public void AddTwoSidedQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float surface)
        {
            AddQuad(a, b, c, d, color, surface);
            AddQuad(d, c, b, a, color, surface);
        }

        public Mesh CreateTerrain(out Mesh collision)
        {
            Mesh visual = UploadMesh("Terrain and obstacles", true);
            visual.UploadMeshData(true);
            foreach (ObstacleInset obstacle in _obstacles)
            {
                obstacle.Apply(_vertices);
            }

            RemoveTrim();
            collision = UploadMesh("Terrain clearance", false);
            Clear();
            return visual;
        }

        public Mesh CreateMesh(string name)
        {
            Mesh visual = UploadMesh(name, true);
            Clear();
            return visual;
        }

        private void RemoveTrim()
        {
            int target = 0;
            for (int source = 0; source < _indices.Count; source += 3)
            {
                float surface = _surface[_indices[source]].x;
                if (surface != Stone && surface != Lava)
                {
                    continue;
                }

                _indices[target++] = _indices[source];
                _indices[target++] = _indices[source + 1];
                _indices[target++] = _indices[source + 2];
            }

            _indices.RemoveRange(target, _indices.Count - target);
        }

        private Mesh UploadMesh(string name, bool isVisible)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            if (_vertices.Count > ushort.MaxValue)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }

            mesh.SetVertices(_vertices);
            if (isVisible)
            {
                mesh.SetNormals(_normals);
                mesh.SetColors(_colors);
                mesh.SetUVs(0, _surface);
            }

            mesh.SetTriangles(_indices, 0);
            return mesh;
        }

        private void Clear()
        {
            _vertices.Clear();
            _normals.Clear();
            _colors.Clear();
            _surface.Clear();
            _indices.Clear();
            _obstacles.Clear();
        }

        private void AddQuadIndices(int start)
        {
            _indices.Add(start);
            _indices.Add(start + 1);
            _indices.Add(start + 2);
            _indices.Add(start);
            _indices.Add(start + 2);
            _indices.Add(start + 3);
        }

        private void AddVertex(Vector3 point, Vector3 normal, Color color, float surface)
        {
            _vertices.Add(point);
            _normals.Add(normal);
            _colors.Add(color);
            _surface.Add(new Vector2(surface, 0f));
        }
    }
}
