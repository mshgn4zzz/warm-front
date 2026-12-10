using UnityEngine;
using UnityEngine.UI;

namespace WarmFront.Presentation.Endless
{
    public class RunWingsGraphic : MaskableGraphic
    {
        private float _fold;
        private float _targetFold;

        private void Update()
        {
            float next = Mathf.MoveTowards(_fold, _targetFold, Time.unscaledDeltaTime * 5f);
            if (Mathf.Approximately(next, _fold))
            {
                return;
            }

            _fold = next;
            SetVerticesDirty();
        }

        public void ShowFold(bool isFolded)
        {
            _targetFold = 0f;
            if (isFolded)
            {
                _targetFold = 1f;
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = GetPixelAdjustedRect();
            float center = bounds.center.x;
            float reach = bounds.width * Mathf.Lerp(0.49f, 0.22f, _fold);
            float top = bounds.yMax;
            float middle = bounds.center.y;
            float low = bounds.yMin;
            float tail = bounds.width * 0.085f;
            float tipHeight = Mathf.Lerp(middle, low, _fold);
            Vector2 nose = new Vector2(center, top);
            AddTriangle(mesh, nose, new Vector2(center - reach, tipHeight), new Vector2(center - tail, low));
            AddTriangle(mesh, nose, new Vector2(center + tail, low), new Vector2(center + reach, tipHeight));
        }

        private void AddTriangle(VertexHelper mesh, Vector2 top, Vector2 left, Vector2 right)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(top, color, Vector2.zero);
            mesh.AddVert(left, color, Vector2.zero);
            mesh.AddVert(right, color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
        }
    }
}
