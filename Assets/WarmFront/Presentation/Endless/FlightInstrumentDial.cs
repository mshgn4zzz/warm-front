using System;
using UnityEngine;
using UnityEngine.UI;

namespace WarmFront.Presentation.Endless
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class FlightInstrumentDial : MaskableGraphic
    {
        private const float Sweep = 252f;
        private const int RimSegments = 64;
        private const int TickIntervals = 24;
        private const int MajorTickInterval = 6;
        private const float NeedleTolerance = 0.1f;

        private RectTransform _needle;
        private Color _bezel;
        private Color _face;
        private Color _accent;
        private float _maximum;
        private float _needleAngle = float.NaN;

        public void SetUp(RectTransform needle, float maximum, Color bezel, Color face, Color accent)
        {
            if (needle == null)
            {
                throw new ArgumentNullException(nameof(needle));
            }

            if (maximum <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum));
            }

            _needle = needle;
            _maximum = maximum;
            _bezel = bezel;
            _face = face;
            _accent = accent;
            SetVerticesDirty();
            Render(0f);
        }

        public void Render(float value)
        {
            float angle = ReadAngle(Mathf.InverseLerp(0f, _maximum, value));
            if (Mathf.Abs(_needleAngle - angle) < NeedleTolerance)
            {
                return;
            }

            _needleAngle = angle;
            _needle.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.5f;
            AddDisc(mesh, radius, _face);
            AddDisc(mesh, radius - 2f, _bezel);
            AddDisc(mesh, radius - 6f, _face);
            AddScaleArc(mesh, radius - 8f, radius - 9f);
            AddTicks(mesh, radius - 11f);
        }

        private static float ReadAngle(float fraction)
        {
            return Sweep * (0.5f - fraction);
        }

        private static Vector2 ReadDirection(float angle)
        {
            float radians = angle * Mathf.Deg2Rad;
            return new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians));
        }

        private static void AddDisc(VertexHelper mesh, float radius, Color tint)
        {
            int center = mesh.currentVertCount;
            mesh.AddVert(Vector3.zero, tint, Vector2.zero);
            for (int segment = 0; segment < RimSegments; segment++)
            {
                Vector2 direction = ReadDirection(-360f * segment / RimSegments);
                mesh.AddVert(direction * radius, tint, Vector2.zero);
                int start = center + 1 + segment;
                int end = center + 1 + (segment + 1) % RimSegments;
                mesh.AddTriangle(center, start, end);
            }
        }

        private static void AddQuad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddVert(d, tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private void AddScaleArc(VertexHelper mesh, float outerRadius, float innerRadius)
        {
            Color dimAccent = Color.Lerp(_face, _accent, 0.48f);
            Vector2 previous = ReadDirection(ReadAngle(0f));
            for (int segment = 1; segment <= RimSegments; segment++)
            {
                Vector2 next = ReadDirection(ReadAngle((float)segment / RimSegments));
                AddQuad(mesh, previous * innerRadius, previous * outerRadius,
                    next * outerRadius, next * innerRadius, dimAccent);
                previous = next;
            }
        }

        private void AddTicks(VertexHelper mesh, float outerRadius)
        {
            Color minor = Color.Lerp(_face, color, 0.64f);
            for (int tick = 0; tick <= TickIntervals; tick++)
            {
                float fraction = (float)tick / TickIntervals;
                Vector2 direction = ReadDirection(ReadAngle(fraction));
                bool isMajor = tick % MajorTickInterval == 0;
                float length = 4f;
                float halfThickness = 0.65f;
                Color tint = minor;
                if (isMajor)
                {
                    length = 8f;
                    halfThickness = 0.95f;
                    tint = color;
                }

                Vector2 edge = new Vector2(direction.y, -direction.x) * halfThickness;
                Vector2 start = direction * (outerRadius - length);
                Vector2 end = direction * outerRadius;
                AddQuad(mesh, start - edge, end - edge, end + edge, start + edge, tint);
            }
        }
    }
}
