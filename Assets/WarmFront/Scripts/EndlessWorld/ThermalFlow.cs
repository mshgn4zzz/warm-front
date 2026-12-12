using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class ThermalFlow : IDisposable
    {
        private const float Travel = ThermalVolume.Height * 1.18f;
        private const int CurlCount = 10;
        private const int FleckCount = 38;
        private const int CurlSegments = 36;
        private const int WakeSegments = 22;
        private const int FleckSegments = 3;
        private const int StripCount = CurlCount * 2 + FleckCount + SourceStrips;
        private const int SegmentCount = CurlCount * (CurlSegments + WakeSegments)
            + FleckCount * FleckSegments + SourceSegments;
        private const int VertexCapacity = LandscapeLayout.AnchorsPerChunk * (SegmentCount + StripCount) * 2;
        private const int IndexCapacity = LandscapeLayout.AnchorsPerChunk * SegmentCount * 6;
        private const float Revolutions = 6f;
        private const float Pitch = Travel / Revolutions;

        private readonly int _flowTime = Shader.PropertyToID("_FlowTime");
        private readonly List<Vector3> _centers = new List<Vector3>(VertexCapacity);
        private readonly List<Vector4> _orbits = new List<Vector4>(VertexCapacity);
        private readonly List<Vector4> _strokes = new List<Vector4>(VertexCapacity);
        private readonly List<Color32> _tints = new List<Color32>(VertexCapacity);
        private readonly List<int> _indices = new List<int>(IndexCapacity);

        public ThermalFlow(Material source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            Material = new Material(source);
            Vector4 size = new Vector4(ThermalVolume.RadiusX, ThermalVolume.RadiusZ, ThermalVolume.Height, Travel);
            Material.SetVector("_FlowSize", size);
        }

        public Material Material { get; }

        public void Advance(float elapsed)
        {
            Material.SetFloat(_flowTime, elapsed);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(Material);
        }

        public Mesh CreateMesh(LandscapeLayout layout, int chunk, LandscapeGeometry geometry)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            if (geometry == null)
            {
                throw new ArgumentNullException(nameof(geometry));
            }

            _centers.Clear();
            _tints.Clear();
            _orbits.Clear();
            _strokes.Clear();
            _indices.Clear();

            int first = chunk * LandscapeLayout.AnchorsPerChunk;
            for (int i = 0; i < LandscapeLayout.AnchorsPerChunk; i++)
            {
                AddVortex(layout, geometry, first + i, layout.GetBiome(chunk).ThermalTint);
            }

            return UploadMesh();
        }

        private void AddVortex(LandscapeLayout layout, LandscapeGeometry geometry, int anchor, Color32 tint)
        {
            ThermalVolume volume = new ThermalVolume(layout.GetLiftCenter(anchor));
            Vector3 basePoint = new Vector3(volume.Center.x, volume.Floor, volume.Center.z);
            float start = layout.Sample(anchor, 973);
            float clock = layout.Sample(anchor, 974);
            float spin = Mathf.Lerp(0.17f, 0.23f, layout.Sample(anchor, 975));
            AddSource(geometry, volume, tint, start, spin);
            for (int i = 0; i < CurlCount; i++)
            {
                float age = clock + (float)i / CurlCount;
                float angle = start + i * (Revolutions / CurlCount) + layout.Sample(anchor, 1150 + i) * 0.13f;
                float size = layout.Sample(anchor, 980 + i);
                float radius = Mathf.Lerp(0.91f, 1.06f, size);
                float length = Mathf.Lerp(0.59f, 0.78f, size);
                Vector4 orbit = new Vector4(age, angle, radius, spin);
                AddStroke(basePoint, orbit, CurlSegments, length, length * Pitch * 0.84f, 2.64f);
                orbit.y -= 0.19f;
                orbit.z *= 1.09f;
                AddStroke(basePoint, orbit, WakeSegments, length * 0.58f, 0.34f * Pitch, 0.92f);
            }

            for (int i = 0; i < FleckCount; i++)
            {
                float age = clock + (float)i / FleckCount;
                float angle = start + layout.Sample(anchor, 1000 + i);
                float scatter = layout.Sample(anchor, 1100 + i);
                float radius = Mathf.Lerp(0.49f, 1.18f, scatter);
                float drift = spin * Mathf.Lerp(1.37f, 0.74f, scatter);
                Vector4 orbit = new Vector4(age, angle, radius, drift);
                AddStroke(basePoint, orbit, FleckSegments, 0.023f, 1.95f, 0.64f);
            }
        }

        private void AddStroke(Vector3 origin, Vector4 orbit, int segments, float turns, float rise, float halfWidth)
        {
            for (int i = 0; i <= segments; i++)
            {
                float along = (float)i / segments;
                float offset = along - 0.5f;
                float taper = 4f * along * (1f - along);
                float width = halfWidth * taper * (0.48f + along);
                Vector4 path = orbit;
                path.y += offset * turns;
                AddPair(origin, path, offset * rise, width, taper, default, i);
            }
        }

        private void AddPair(Vector3 position, Vector4 orbit, float height, float width, float opacity,
            Color32 tint, int index)
        {
            AddVertex(position, orbit, new Vector4(height, -width, -1f, opacity), tint);
            AddVertex(position, orbit, new Vector4(height, width, 1f, opacity), tint);
            JoinPair(index);
        }

        private void AddVertex(Vector3 position, Vector4 orbit, Vector4 stroke, Color32 tint)
        {
            _centers.Add(position);
            _orbits.Add(orbit);
            _strokes.Add(stroke);
            _tints.Add(tint);
        }

        private void JoinPair(int index)
        {
            if (index == 0)
            {
                return;
            }

            int first = _centers.Count - 4;
            _indices.Add(first);
            _indices.Add(first + 1);
            _indices.Add(first + 2);
            _indices.Add(first + 2);
            _indices.Add(first + 1);
            _indices.Add(first + 3);
        }

        private Mesh UploadMesh()
        {
            Mesh mesh = new Mesh();
            mesh.name = "Thermal vortices";
            mesh.SetVertices(_centers);
            mesh.SetColors(_tints);
            mesh.SetUVs(0, _orbits);
            mesh.SetUVs(1, _strokes);
            mesh.SetTriangles(_indices, 0);

            Bounds bounds = mesh.bounds;
            Vector3 radius = new Vector3(ThermalVolume.RadiusX, 0f, ThermalVolume.RadiusZ);
            bounds.SetMinMax(bounds.min - radius, bounds.max + radius + Vector3.up * ThermalVolume.Height);
            mesh.bounds = bounds;
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
