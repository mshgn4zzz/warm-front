using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarmFront.Editor
{
    public static class FlightSurfaces
    {
        private const int AirfoilPoints = 20;
        private const int BodyPoints = 24;
        private const int Steps = 3;

        public static Mesh CreateWing(string name, Vector4[] stations, float side)
        {
            ValidateProfile(stations);
            Vector4[] sections = Interpolate(stations);
            float span = sections[sections.Length - 1].x;
            if (span <= 0f || Mathf.Abs(side) != 1f)
            {
                throw new ArgumentException("Wing stations need a positive span and a port or starboard side.");
            }

            Vector3[] points = new Vector3[sections.Length * AirfoilPoints];
            List<Vector3> paint = new List<Vector3>(points.Length);
            for (int i = 0; i < sections.Length; i++)
            {
                Vector4 section = sections[i];
                float chord = section.z - section.w;
                float arch = Mathf.Min(0.165f, chord * 0.095f);
                for (int j = 0; j < AirfoilPoints; j++)
                {
                    Vector2 foil = ReadAirfoil(j);
                    float height = section.y + foil.y * arch;
                    Vector3 point = new Vector3(section.x * side, height, section.z - foil.x * chord);
                    points[i * AirfoilPoints + j] = point;
                    paint.Add(ReadWingPrint(section.x / span, foil.x, side));
                }
            }

            return BuildShell(name, points, paint, AirfoilPoints, side > 0f);
        }

        public static Mesh CreateHull(string name, Vector4[] stations, int sides = BodyPoints)
        {
            ValidateProfile(stations);
            if (sides < 6)
            {
                throw new ArgumentOutOfRangeException(nameof(sides));
            }

            Vector4[] rings = Interpolate(stations);
            float start = rings[0].w;
            float end = rings[rings.Length - 1].w;
            Vector3[] points = new Vector3[rings.Length * sides];
            List<Vector3> paint = new List<Vector3>(points.Length);
            for (int i = 0; i < rings.Length; i++)
            {
                Vector4 profile = rings[i];
                float u = Mathf.InverseLerp(start, end, profile.w);
                for (int j = 0; j < sides; j++)
                {
                    float angle = Mathf.PI * 2f * j / sides;
                    float up = Mathf.Sin(angle);
                    points[i * sides + j] = new Vector3(Mathf.Cos(angle) * profile.x,
                        profile.z + up * profile.y, profile.w);
                    paint.Add(new Vector3(u, (48f + up * 43f) / 256f, 0f));
                }
            }

            return BuildShell(name, points, paint, sides, false);
        }

        public static Mesh CreateFin(string name, Vector3[] perimeter, Vector3 facing)
        {
            if (perimeter == null || perimeter.Length != 4 || facing == Vector3.zero)
            {
                throw new ArgumentException("Tail planes need a four-point outline and normal.");
            }

            Vector3 along = perimeter[1] - perimeter[0];
            Vector3 across = perimeter[3] - perimeter[0];
            Vector3 normal = Vector3.Cross(along, across).normalized;
            if (normal == Vector3.zero)
            {
                throw new ArgumentException("The tail perimeter has no area.", nameof(perimeter));
            }

            bool isReversed = Vector3.Dot(normal, facing) >= 0f;
            if (isReversed == false)
            {
                normal = -normal;
            }

            const int Rings = 2;
            Vector3[] points = new Vector3[Rings * AirfoilPoints];
            List<Vector3> paint = new List<Vector3>(points.Length);
            for (int i = 0; i < Rings; i++)
            {
                float thickness = Mathf.Lerp(0.058f, 0.044f, i);
                for (int j = 0; j < AirfoilPoints; j++)
                {
                    Vector2 foil = ReadAirfoil(j);
                    Vector3 chord = Vector3.Lerp(perimeter[i], perimeter[3 - i], foil.x);
                    points[i * AirfoilPoints + j] = chord + normal * (foil.y * thickness);
                    paint.Add(ReadWingPrint(Mathf.Lerp(0.32f, 0.99f, i), foil.x, 0f));
                }
            }

            return BuildShell(name, points, paint, AirfoilPoints, isReversed);
        }

        private static Vector2 ReadAirfoil(int index)
        {
            float angle = 2f * Mathf.PI * index / AirfoilPoints;
            float fraction = (1f - Mathf.Cos(angle)) * 0.5f;
            float camber = 0.56f * fraction * (1f - fraction);
            float thickness = Mathf.Sin(angle) * (1.39f - fraction);
            return new Vector2(fraction, camber + thickness);
        }

        private static Vector3 ReadWingPrint(float span, float chord, float side)
        {
            const float Start = 252f / 256f;
            const float End = 100f / 256f;
            return new Vector3(span, Mathf.Lerp(Start, End, chord), side);
        }

        private static void ValidateProfile(Vector4[] stations)
        {
            if (stations == null || stations.Length < 2)
            {
                throw new ArgumentException("A loft needs at least two sections.", nameof(stations));
            }
        }

        private static Vector4[] Interpolate(Vector4[] stations)
        {
            if (stations.Length == 2)
            {
                return stations;
            }

            int last = stations.Length - 1;
            Vector4[] sections = new Vector4[last * Steps + 1];
            for (int i = 0; i < last; i++)
            {
                Vector4 a = stations[Mathf.Max(i - 1, 0)];
                Vector4 b = stations[i];
                Vector4 c = stations[i + 1];
                Vector4 d = stations[Mathf.Min(i + 2, last)];
                float length = Vector4.Distance(b, c);
                for (int j = 0; j < Steps; j++)
                {
                    float t = j / (float)Steps;
                    Vector4 tangent = (c - a).normalized * (1f - t) - (d - b).normalized * t;
                    sections[i * Steps + j] = Vector4.Lerp(b, c, t * t * (3f - 2f * t))
                        + tangent * (t * (1f - t) * length);
                }
            }

            sections[sections.Length - 1] = stations[last];
            return sections;
        }

        private static Mesh BuildShell(string name, Vector3[] points, List<Vector3> paint, int sides, bool isReversed)
        {
            int end = points.Length - sides;
            int[] indices = new int[(end + sides - 2) * 6];
            int cursor = 0;
            for (int i = 0; i < end; i++)
            {
                int next = i + 1;
                if (next % sides == 0)
                {
                    next -= sides;
                }

                indices[cursor++] = i;
                indices[cursor++] = next;
                indices[cursor++] = next + sides;
                indices[cursor++] = i;
                indices[cursor++] = next + sides;
                indices[cursor++] = i + sides;
            }

            for (int i = 1; i < sides - 1; i++)
            {
                indices[cursor++] = 0;
                indices[cursor++] = i + 1;
                indices[cursor++] = i;
                indices[cursor++] = end;
                indices[cursor++] = end + i;
                indices[cursor++] = end + i + 1;
            }

            if (isReversed)
            {
                Array.Reverse(indices);
            }

            Mesh mesh = new Mesh { name = name, vertices = points, triangles = indices };
            mesh.SetUVs(0, paint);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
