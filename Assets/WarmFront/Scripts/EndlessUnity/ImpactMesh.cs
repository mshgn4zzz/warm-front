using System.Collections.Generic;
using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class ImpactMesh
    {
        private const float Smoke = 0f;
        private const float Flare = 1f;
        private const float Wave = 2f;
        private const float Cinder = 3f;
        private const float GoldenAngle = 2.399963f;
        private const int Meridians = 12;
        private const int Parallels = 7;

        private readonly List<Vector3> _points = new List<Vector3>(4400);
        private readonly List<Vector4> _travel = new List<Vector4>(4400);
        private readonly List<Vector4> _life = new List<Vector4>(4400);
        private readonly List<int> _faces = new List<int>(19100);

        public Mesh Create()
        {
            AddClouds();
            AddFlash();
            AddShockwave();
            AddEmbers();
            Mesh shape = new Mesh();
            shape.name = "Cel fireball and pressure wave";
            shape.SetVertices(_points);
            shape.SetUVs(0, _travel);
            shape.SetUVs(1, _life);
            shape.SetTriangles(_faces, 0, false);
            shape.bounds = new Bounds(Vector3.zero, new Vector3(40f, 42f, 28f));
            shape.UploadMeshData(true);
            return shape;
        }

        private static Vector3 Radial(float angle)
        {
            return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
        }

        private static float Sample(int index, int salt)
        {
            return Mathf.Repeat((index * 0.618034f + salt * 0.37f) * (salt * 0.79f + 1f), 1f);
        }

        private void AddClouds()
        {
            AddCloud(new Vector3(-0.2f, 1.5f, -1.23f), 2.29f, 0f, 0.75f, 1.18f);
            AddCloud(new Vector3(1.56f, -0.75f, -1.7f), 1.48f, 0.016f, 0.79f, 1.11f);
            AddCloud(new Vector3(-1.5f, -0.49f, -1.85f), 1.75f, 0.033f, 0.68f, 0.92f);
            for (int index = 0; index < 9; index++)
            {
                float angle = index * Mathf.PI * 2f / 9f;
                Vector3 travel = Radial(angle) * (2.1f + Sample(index, 2) * 1.02f);
                travel.z = (Sample(index, 7) - 0.5f) * 2.8f;
                float size = 1.85f + 0.85f * Sample(index, 3);
                float heat = 0.68f + 0.31f * Sample(index, 1);
                AddCloud(travel, size, index * 0.008f, 0.9f + size * 0.08f, heat);
            }

            for (int index = 0; index < 14; index++)
            {
                Vector3 travel = Radial(index * GoldenAngle) * (3.15f + Sample(index, 4) * 2.38f);
                travel.z = Sample(index, 1) * 3f - 0.8f;
                travel.y += 0.8f;
                float size = 0.74f + 1.07f * Sample(index, 5);
                float delay = 0.064f + Sample(index, 6) * 0.11f;
                AddCloud(travel, size, delay, 0.76f + 0.34f * Sample(index, 2), 0.27f + 0.43f * Sample(index, 3));
            }

            for (int index = 0; index < 8; index++)
            {
                Vector3 travel = Radial(index * GoldenAngle) * 1.97f;
                travel.y += Sample(index, 4) * 4.2f;
                travel.z = 1.35f;
                AddCloud(travel, 1.82f + Sample(index, 1), 0.19f + index * 0.037f, 1.18f, 0.04f);
            }
        }

        private void AddCloud(Vector3 travel, float size, float delay, float duration, float heat)
        {
            int start = _points.Count;
            Vector4 motion = new Vector4(travel.x, travel.y, travel.z, size);
            Vector4 life = new Vector4(delay, duration, Smoke, heat);
            for (int row = 0; row <= Parallels; row++)
            {
                float latitude = Mathf.PI * (row / (float)Parallels - 0.5f);
                float radius = Mathf.Cos(latitude);
                for (int column = 0; column < Meridians; column++)
                {
                    float longitude = 2f * Mathf.PI * column / Meridians;
                    Vector3 direction = new Vector3(radius * Mathf.Cos(longitude), Mathf.Sin(latitude),
                        radius * Mathf.Sin(longitude));
                    AddVertex(direction, motion, life);
                    if (row > 0)
                    {
                        int first = start + (row - 1) * Meridians;
                        int next = (column + 1) % Meridians;
                        AddFace(first + column, first + next, first + Meridians + next, first + Meridians + column);
                    }
                }
            }
        }

        private void AddFlash()
        {
            const int Spokes = 19;
            for (int index = 0; index < Spokes; index++)
            {
                float angle = 2f * Mathf.PI * (index + Sample(index, 4) * 0.51f) / Spokes;
                Vector3 axis = Radial(angle);
                Vector3 normal = new Vector3(-axis.y, axis.x, 0f);
                float length = 4.35f + 4.6f * Sample(index, 3);
                float width = 0.38f + Sample(index, 1) * 0.54f;
                float life = 0.20f + Sample(index, 6) * 0.14f;
                AddSpike(axis, normal, width, length, life, 0f);
                AddSpike(axis, normal, width * 0.61f, length * 0.91f, life, 1f);
            }
        }

        private void AddSpike(Vector3 axis, Vector3 normal, float width, float length, float life, float tint)
        {
            Vector4 timing = new Vector4(0f, life, Flare, tint);
            Vector4 travel = new Vector4(axis.x, axis.y, 0.45f - tint * 0.09f, length);
            int start = _points.Count;
            AddVertex(axis * 0.6f, travel, timing);
            AddVertex(axis * (length * 0.34f) + normal * width, travel, timing);
            AddVertex(axis * length, travel, timing);
            AddVertex(axis * (length * 0.45f) - normal * (width * 0.62f), travel, timing);
            AddFace(start, start + 1, start + 2, start + 3);
        }

        private void AddShockwave()
        {
            const int Segments = 112;
            for (int ring = 0; ring < 2; ring++)
            {
                Vector4 timing = new Vector4(ring * 0.08f, 0.44f + ring * 0.12f, Wave, ring);
                Vector4 motion = new Vector4(10.3f + ring * 1.65f, 9.4f - ring * 4.5f, -1.6f, ring * 0.46f);
                for (int index = 0; index < Segments; index++)
                {
                    float from = 2f * Mathf.PI * index / Segments;
                    float to = 2f * Mathf.PI * (index + 1) / Segments;
                    float brush = 0.56f + Mathf.Cos(from * 5f + ring) * 0.44f;
                    if (brush < ring * 0.25f)
                    {
                        continue;
                    }

                    int start = _points.Count;
                    Vector3 inset = Vector3.forward * (brush * 0.56f + 0.058f);
                    AddVertex(Radial(from), motion, timing);
                    AddVertex(Radial(to), motion, timing);
                    AddVertex(Radial(to) + inset, motion, timing);
                    AddVertex(Radial(from) + inset, motion, timing);
                    AddFace(start, start + 1, start + 2, start + 3);
                }
            }
        }

        private void AddEmbers()
        {
            for (int index = 0; index < 58; index++)
            {
                Vector3 axis = Radial(index * GoldenAngle);
                Vector3 normal = new Vector3(-axis.y, axis.x, 0f);
                float speed = 5.2f + 9.6f * Sample(index, 8);
                float size = 0.084f + 0.14f * Sample(index, 4);
                Vector3 head = axis * (0.42f + Sample(index, 7) * 1.76f);
                Vector4 travel = new Vector4(axis.x * speed, axis.y * speed, -1f - Sample(index, 2) * 6f, size);
                Vector4 life = new Vector4(0.21f * Sample(index, 6), 0.42f + Sample(index, 3) * 0.78f,
                    Cinder, Sample(index, 13));
                int start = _points.Count;
                AddVertex(-head, travel, life);
                AddVertex(normal * size, travel, life);
                AddVertex(head * 0.25f, travel, life);
                AddVertex(-normal * size, travel, life);
                AddFace(start, start + 1, start + 2, start + 3);
            }
        }

        private void AddVertex(Vector3 point, Vector4 travel, Vector4 life)
        {
            _points.Add(point);
            _travel.Add(travel);
            _life.Add(life);
        }

        private void AddFace(int a, int b, int c, int d)
        {
            _faces.Add(a);
            _faces.Add(b);
            _faces.Add(c);
            _faces.Add(a);
            _faces.Add(c);
            _faces.Add(d);
        }
    }
}
