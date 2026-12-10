using System.Collections.Generic;
using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public static class ThermalFlowMesh
    {
        private const int StrandCount = 4;
        private const int SegmentCount = 12;
        private const float StrandRadius = 0.63f;
        private const float StrandHalfWidth = 3.5f;
        private const float Turn = 2f * Mathf.PI;

        public static Mesh Create(LandscapeLayout layout, int chunk)
        {
            float start = chunk * LandscapeLayout.ChunkLength;
            int first = LandscapeLayout.GetLiftIndex(start);
            int last = LandscapeLayout.GetLiftIndex(start + LandscapeLayout.ChunkLength);
            int strandCapacity = LandscapeLayout.AnchorsPerChunk * StrandCount;
            List<Vector3> vertices = new List<Vector3>(strandCapacity * 2 * (SegmentCount + 1));
            List<Vector3> normals = new List<Vector3>(vertices.Capacity);
            List<Vector4> coordinates = new List<Vector4>(vertices.Capacity);
            List<int> indices = new List<int>(strandCapacity * 6 * SegmentCount);

            for (int anchor = first; anchor <= last; anchor++)
            {
                Vector3 center = layout.GetLiftCenter(anchor);
                if (LandscapeLayout.GetChunk(center.z) != chunk)
                {
                    continue;
                }

                ThermalVolume volume = new ThermalVolume(center);
                float turnOffset = layout.Sample(anchor, 973);
                for (int strand = 0; strand < StrandCount; strand++)
                {
                    float phase = (float)strand / StrandCount;
                    AddStrand(volume, phase, turnOffset, vertices, normals, coordinates, indices);
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = "Thermal columns";
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, coordinates);
            mesh.SetTriangles(indices, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static void AddStrand(ThermalVolume volume, float phase, float turnOffset, List<Vector3> vertices,
            List<Vector3> normals, List<Vector4> coordinates, List<int> indices)
        {
            int first = vertices.Count;
            for (int segment = 0; segment <= SegmentCount; segment++)
            {
                float height = (float)segment / SegmentCount;
                float angle = (phase + turnOffset + 0.42f * height) * Turn;
                float sine = Mathf.Sin(angle);
                float cosine = Mathf.Cos(angle);
                float y = Mathf.Lerp(volume.Floor, volume.Ceiling, height);
                Vector3 point = new Vector3(
                    volume.Center.x + cosine * ThermalVolume.RadiusX * StrandRadius,
                    y,
                    volume.Center.z + sine * ThermalVolume.RadiusZ * StrandRadius);
                Vector3 tangent = new Vector3(-sine * ThermalVolume.RadiusX, 0f, cosine * ThermalVolume.RadiusZ);
                Vector3 direction = tangent.normalized;
                Vector3 width = direction * StrandHalfWidth;
                Vector3 normal = Vector3.Cross(direction, Vector3.up);
                float strength = volume.ReadVerticalStrength(y);
                vertices.Add(point - width);
                vertices.Add(point + width);
                normals.Add(normal);
                normals.Add(normal);
                coordinates.Add(new Vector4(0f, height, phase, strength));
                coordinates.Add(new Vector4(1f, height, phase, strength));
            }

            for (int segment = 0; segment < SegmentCount; segment++)
            {
                int bottom = first + segment * 2;
                indices.Add(bottom);
                indices.Add(bottom + 2);
                indices.Add(bottom + 1);
                indices.Add(bottom + 1);
                indices.Add(bottom + 2);
                indices.Add(bottom + 3);
            }
        }
    }
}
