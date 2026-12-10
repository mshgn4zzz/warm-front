using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class HangarTurntable : MonoBehaviour
    {
        private const float DragDegrees = 150f;
        private Quaternion _target = Quaternion.Euler(23f, 148f, -12f);

        private void Update()
        {
            float blend = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, _target, blend);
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
