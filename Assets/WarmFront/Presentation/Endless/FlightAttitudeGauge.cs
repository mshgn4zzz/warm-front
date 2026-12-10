using UnityEngine;
using UnityEngine.UI;

namespace WarmFront.Presentation.Endless
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class FlightAttitudeGauge : MaskableGraphic
    {
        private const float PitchMarkInterval = 10f;
        private const float UnitsPerPitchDegree = 2f;
        private const float PitchMarkThickness = 2f;
        private const float OutlineThickness = 4.5f;

        private Color _outline;
        private Color _reference;
        private float _bankDegrees;
        private float _pitchDegrees;

        public void SetUp(Color ladder, Color outline, Color reference)
        {
            color = ladder;
            _outline = outline;
            _reference = reference;
            SetVerticesDirty();
        }

        public void SetAttitude(float bankRadians, float pitchRadians)
        {
            float bank = bankRadians * Mathf.Rad2Deg;
            float pitch = pitchRadians * Mathf.Rad2Deg;
            if (Mathf.Abs(_bankDegrees - bank) < 0.1f && Mathf.Abs(_pitchDegrees - pitch) < 0.1f)
            {
                return;
            }

            _bankDegrees = bank;
            _pitchDegrees = pitch;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float bankRadians = _bankDegrees * Mathf.Deg2Rad;
            Vector2 right = new Vector2(Mathf.Cos(bankRadians), Mathf.Sin(bankRadians));
            Vector2 up = new Vector2(-right.y, right.x);
            AddLadder(mesh, right, up);
            AddReference(mesh);
        }

        private static void AddStroke(VertexHelper mesh, Vector2 start, Vector2 end, float thickness, Color tint)
        {
            Vector2 direction = (end - start).normalized;
            Vector2 edge = new Vector2(-direction.y, direction.x) * (thickness * 0.5f);

            int first = mesh.currentVertCount;
            mesh.AddVert(start - edge, tint, Vector2.zero);
            mesh.AddVert(start + edge, tint, Vector2.zero);
            mesh.AddVert(end + edge, tint, Vector2.zero);
            mesh.AddVert(end - edge, tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private void AddLadder(VertexHelper mesh, Vector2 right, Vector2 up)
        {
            int centerMark = Mathf.RoundToInt(_pitchDegrees / PitchMarkInterval);
            for (int mark = centerMark - 4; mark <= centerMark + 4; mark++)
            {
                Vector2 center = up * ((mark * PitchMarkInterval - _pitchDegrees) * UnitsPerPitchDegree);
                if (mark == 0)
                {
                    AddOutlinedStroke(mesh, center - right * 94f, center - right * 22f, color);
                    AddOutlinedStroke(mesh, center + right * 22f, center + right * 94f, color);
                    continue;
                }

                float span = 20f;
                if (mark % 2 == 0)
                {
                    span = 35f;
                }

                Vector2 start = center - right * span;
                Vector2 end = center + right * span;
                if (mark > 0)
                {
                    AddOutlinedStroke(mesh, start, end, color);
                    continue;
                }

                AddOutlinedStroke(mesh, start, center - right * 5f, color);
                AddOutlinedStroke(mesh, center + right * 5f, end, color);
            }
        }

        private void AddReference(VertexHelper mesh)
        {
            AddOutlinedStroke(mesh, new Vector2(-27f, 0f), new Vector2(-10f, 0f), _reference);
            AddOutlinedStroke(mesh, new Vector2(-10f, 0f), new Vector2(0f, -6f), _reference);
            AddOutlinedStroke(mesh, new Vector2(0f, -6f), new Vector2(10f, 0f), _reference);
            AddOutlinedStroke(mesh, new Vector2(10f, 0f), new Vector2(27f, 0f), _reference);
        }

        private void AddOutlinedStroke(VertexHelper mesh, Vector2 start, Vector2 end, Color tint)
        {
            AddStroke(mesh, start, end, OutlineThickness, _outline);
            AddStroke(mesh, start, end, PitchMarkThickness, tint);
        }
    }
}
