using System.Collections.Generic;
using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class HangarTurntable : MonoBehaviour
    {
        private const float DragDegrees = 150f;
        private const float PreviewScale = 0.41f;

        private readonly List<Vector3> _bounds = new List<Vector3>();
        private readonly List<MeshFilter> _pieces = new List<MeshFilter>();
        private Camera _camera;
        private RectTransform _viewport;
        private Quaternion _target = Quaternion.Euler(23f, 148f, -12f);

        private void Update()
        {
            float blend = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, _target, blend);
        }

        private void LateUpdate()
        {
            if (_viewport == null || _camera == null || _bounds.Count == 0)
            {
                return;
            }

            Rect area = _viewport.rect;
            float depth = transform.position.z - _camera.transform.position.z;
            Vector3 upper = _viewport.TransformPoint(area.max);
            Vector3 lower = _viewport.TransformPoint(area.min);
            upper.z = depth;
            lower.z = depth;
            Vector3 top = _camera.ScreenToWorldPoint(upper);
            Vector3 bottom = _camera.ScreenToWorldPoint(lower);
            Vector3 center = (top + bottom) * 0.5f;
            Vector3 extent = (top - bottom) * 0.46f;
            Quaternion rotation = transform.rotation;
            float scale = PreviewScale;
            foreach (Vector3 point in _bounds)
            {
                Vector3 offset = rotation * point;
                scale = Mathf.Min(scale, extent.x / Mathf.Max(0.01f, Mathf.Abs(offset.x)));
                scale = Mathf.Min(scale, extent.y / Mathf.Max(0.01f, Mathf.Abs(offset.y)));
            }

            float blend = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f);
            transform.position = Vector3.Lerp(transform.position, center, blend);
            float next = Mathf.Min(scale, Mathf.Lerp(transform.localScale.x, scale, blend));
            transform.localScale = Vector3.one * next;
        }

        public void FrameModel(RectTransform viewport)
        {
            _viewport = viewport;
            _camera = Camera.main;
            _bounds.Clear();
            GetComponentsInChildren(false, _pieces);
            foreach (MeshFilter piece in _pieces)
            {
                Bounds bounds = piece.sharedMesh.bounds;
                Matrix4x4 toLocal = transform.worldToLocalMatrix * piece.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 direction = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner & 4) * 0.5f - 1);
                    Vector3 point = bounds.center + Vector3.Scale(bounds.extents, direction);
                    _bounds.Add(toLocal.MultiplyPoint3x4(point));
                }
            }
        }

        public void Orbit(Vector2 pixels)
        {
            float scale = DragDegrees / Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height));
            Quaternion horizontal = Quaternion.AngleAxis(-pixels.x * scale, Vector3.up);
            Quaternion vertical = Quaternion.AngleAxis(pixels.y * scale, Vector3.right);
            _target = horizontal * vertical * _target;
        }
    }
}
