using UnityEngine;
using UnityEngine.UI;

namespace WarmFront.Presentation.Hud
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class FlightInstrumentTape : MaskableGraphic
    {
        private const float SpeedWidth = 160f;
        private const float AltitudeWidth = 155f;
        private const float GateWidth = 128f;
        private const float LiftWidth = 121f;

        private readonly Color32 _ink = new Color32(27, 62, 59, 136);
        private readonly Color32 _coral = new Color32(169, 60, 42, 255);
        private int _speed;
        private int _altitude;
        private int _gates;
        private int _lift;

        public void SetReadings(float speed, float altitude, float gates, float lift)
        {
            int speedTick = Mathf.RoundToInt(speed * SpeedWidth);
            int altitudeTick = Mathf.RoundToInt(altitude * AltitudeWidth);
            int gateTick = Mathf.RoundToInt(gates * GateWidth);
            int liftTick = Mathf.RoundToInt(lift * LiftWidth);
            if (_speed == speedTick && _altitude == altitudeTick && _gates == gateTick && _lift == liftTick)
            {
                return;
            }

            _speed = speedTick;
            _altitude = altitudeTick;
            _gates = gateTick;
            _lift = liftTick;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            Vector2 origin = new Vector2(rect.xMin, rect.yMax);
            DrawPlate(mesh, origin, rect.width, rect.height, color);
            DrawLine(mesh, origin, 29f, 2f, rect.width - 59f, 1f, _ink);
            DrawLine(mesh, origin, 220f, 20f, 1f, 60f, _ink);
            DrawLine(mesh, origin, 425f, 20f, 1f, 60f, _ink);
            DrawLine(mesh, origin, 664f, 20f, 1f, 60f, _ink);
            DrawLine(mesh, origin, 842f, 20f, 1f, 60f, _ink);

            DrawScale(mesh, origin, 40f, SpeedWidth, _speed);
            DrawScale(mesh, origin, 256f, AltitudeWidth, _altitude);
            DrawLine(mesh, origin, 697f, 85f, GateWidth, 2f, _ink);
            DrawLine(mesh, origin, 697f, 84f, _gates, 4f, _coral);
            DrawLine(mesh, origin, 930f, 85f, LiftWidth, 2f, _ink);
            DrawLine(mesh, origin, 930f, 84f, _lift, 4f, _coral);
        }

        private static void DrawPlate(VertexHelper mesh, Vector2 origin, float width, float height, Color32 paper)
        {
            AddQuad(mesh, origin, new Vector2(29f, 0f), new Vector2(0f, height),
                new Vector2(width, height), new Vector2(width - 29f, 0f), paper);
        }

        private void DrawScale(VertexHelper mesh, Vector2 origin, float left, float width, int position)
        {
            const float Baseline = 88f;
            const int Intervals = 12;
            DrawLine(mesh, origin, left, Baseline, width, 1f, _ink);
            for (int tick = 0; tick <= Intervals; tick++)
            {
                float extent = 4f;
                if (tick % 4 == 0)
                {
                    extent = 8f;
                }

                float x = left + width * tick / Intervals;
                DrawLine(mesh, origin, x, Baseline - extent, 1f, extent, _ink);
            }

            DrawLine(mesh, origin, left + position - 1f, 76f, 3f, 14f, _coral);
        }

        private static void DrawLine(
            VertexHelper mesh, Vector2 origin, float x, float y, float width, float height, Color32 tint)
        {
            if (width <= 0f)
            {
                return;
            }

            AddQuad(mesh, origin, new Vector2(x, y), new Vector2(x, y + height),
                new Vector2(x + width, y + height), new Vector2(x + width, y), tint);
        }

        private static void AddQuad(
            VertexHelper mesh, Vector2 origin, Vector2 topLeft, Vector2 lowerLeft, Vector2 lowerRight,
            Vector2 topRight, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(ResolvePoint(origin, topLeft), tint, Vector2.zero);
            mesh.AddVert(ResolvePoint(origin, lowerLeft), tint, Vector2.zero);
            mesh.AddVert(ResolvePoint(origin, lowerRight), tint, Vector2.zero);
            mesh.AddVert(ResolvePoint(origin, topRight), tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }

        private static Vector2 ResolvePoint(Vector2 origin, Vector2 position)
        {
            return new Vector2(origin.x + position.x, origin.y - position.y);
        }
    }
}
