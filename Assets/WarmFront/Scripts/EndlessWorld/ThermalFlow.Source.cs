using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class ThermalFlow
    {
        private const int SwirlCount = 3;
        private const int SwirlSegments = 24;
        private const int ColumnCount = 3;
        private const int ColumnSegments = 42;
        private const int SprayCount = 18;
        private const int SpraySegments = 2;
        private const int SourceStrips = SwirlCount + ColumnCount + SprayCount;
        private const int SourceSegments = SwirlCount * SwirlSegments + ColumnCount * ColumnSegments
            + SprayCount * SpraySegments;

        private void AddSource(LandscapeGeometry geometry, ThermalVolume volume, Color32 tint, float phase, float spin)
        {
            Vector3 foot = volume.Center;
            foot.y = geometry.ReadSurface(foot.x, foot.z);
            Color32 pigment = ((Color)tint).linear;
            float height = Mathf.Max(44f, volume.Floor - foot.y + 57f);
            for (int i = 0; i < SwirlCount; i++)
            {
                float heading = phase + i / (float)SwirlCount;
                float reach = ThermalVolume.RadiusX * (0.73f - 0.075f * i);
                AddSwirl(geometry, foot, pigment, heading, reach);
            }

            AddColumn(foot, pigment, phase, height, spin, 3.35f, 0f);
            AddColumn(foot, pigment, phase - 0.078f, height * 0.86f, spin, 1.15f, 1.72f);
            AddColumn(foot, pigment, phase + 0.37f, height * 0.7f, spin * 1.12f, 1.98f, -1.5f);

            for (int i = 0; i < SprayCount; i++)
            {
                float age = i / (float)SprayCount;
                float angle = phase + 0.618034f * i;
                float radius = 4.8f + 12.5f * Mathf.Repeat(i * 0.414214f, 1f);
                Vector4 orbit = new Vector4(age, angle, -radius, spin * 1.6f);
                for (int j = 0; j <= SpraySegments; j++)
                {
                    float t = j / (float)SpraySegments;
                    float width = 0.07f + 0.96f * (1f - Mathf.Abs(t * 2f - 1f));
                    AddPair(foot, orbit, (t - 0.5f) * 2.8f, width, -1f, pigment, j);
                }
            }
        }

        private void AddSwirl(LandscapeGeometry geometry, Vector3 foot, Color32 tint, float heading, float reach)
        {
            for (int i = 0; i <= SwirlSegments; i++)
            {
                float t = i / (float)SwirlSegments;
                float turn = heading + t * (0.32f + 0.34f * t);
                float angle = turn * 2f * Mathf.PI;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float radius = Mathf.Lerp(reach, 3.2f, t);
                float taper = Mathf.Sin(t * Mathf.PI);
                float width = (2.27f + 0.69f * Mathf.Cos(12f * t + heading)) * taper;
                Vector4 orbit = new Vector4(t, heading, 0f, 0f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 point = foot + radial * (radius + width * side);
                    point.y = geometry.ReadSurface(point.x, point.z) + 0.38f + 3.1f * t * t * t;
                    AddVertex(point, orbit, new Vector4(0f, 0f, side, taper), tint);
                }

                JoinPair(i);
            }
        }

        private void AddColumn(Vector3 foot, Color32 tint, float heading, float height, float spin,
            float thickness, float padding)
        {
            for (int i = 0; i <= ColumnSegments; i++)
            {
                float t = i / (float)ColumnSegments;
                float rise = t * height;
                float fade = Mathf.SmoothStep(0f, 1f, t * 9f) * Mathf.SmoothStep(0f, 1f, (1f - t) * 2.3f);
                float skirt = 6.5f * Mathf.SmoothStep(1f, 0f, rise / 13f);
                float radius = 4.5f + 9.5f * t + skirt + padding;
                float turns = Mathf.Sqrt(rise + 2f) * 0.32f - 0.45f;
                float width = fade * thickness;
                Vector4 orbit = new Vector4(t, heading - turns, -radius, spin);
                AddPair(foot, orbit, rise, width, fade, tint, i);
            }
        }
    }
}
