using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class WingMounts : MonoBehaviour
    {
        private const float FoldDegrees = 72f;

        [SerializeField] private Transform _port;
        [SerializeField] private Transform _starboard;
        [SerializeField] private Transform _portTip;
        [SerializeField] private Transform _starboardTip;
        [SerializeField] private MeshRenderer[] _paintPanels;
        [SerializeField] private TrailRenderer[] _trails;
        [SerializeField] private float _sweep;

        public float Radius { get; private set; }
        public bool IsConfigured => _port != null && _starboard != null && _portTip != null &&
            _starboardTip != null && _paintPanels != null && _trails != null;

        public void SetUp(Transform port, Transform starboard, Transform portTip, Transform starboardTip,
            MeshRenderer[] paintPanels, TrailRenderer[] trails, float sweep)
        {
            _port = port;
            _starboard = starboard;
            _portTip = portTip;
            _starboardTip = starboardTip;
            _paintPanels = paintPanels;
            _trails = trails;
            _sweep = sweep;
        }

        public void ApplySpan(float span, Transform glider)
        {
            _port.localScale = new Vector3(span, 1f, 1f);
            _starboard.localScale = new Vector3(span, 1f, 1f);
            Vector3 tip = ReadTip(glider, 1f, 0f);
            Radius = tip.magnitude + 0.9f;
        }

        public void Paint(Material finish)
        {
            foreach (MeshRenderer panel in _paintPanels)
            {
                panel.sharedMaterial = finish;
            }
        }

        public void Pose(float fold, float buffet, bool isTrailing)
        {
            float angle = fold * FoldDegrees + _sweep;
            _port.localRotation = Quaternion.Euler(0f, -angle, -buffet);
            _starboard.localRotation = Quaternion.Euler(0f, angle, buffet);

            foreach (TrailRenderer trail in _trails)
            {
                trail.emitting = isTrailing;
            }
        }

        public void ClearTraces()
        {
            foreach (TrailRenderer trail in _trails)
            {
                trail.Clear();
            }
        }

        public Vector3 ReadTip(Transform glider, float side, float fold)
        {
            Transform hinge = _starboard;
            Transform tip = _starboardTip;
            if (side < 0f)
            {
                hinge = _port;
                tip = _portTip;
            }

            Vector3 arm = Vector3.Scale(tip.localPosition, hinge.localScale);
            Quaternion swept = Quaternion.Euler(0f, side * (fold * FoldDegrees + _sweep), 0f);
            Vector3 local = hinge.localPosition + swept * arm;
            return glider.InverseTransformPoint(hinge.parent.TransformPoint(local));
        }
    }
}
