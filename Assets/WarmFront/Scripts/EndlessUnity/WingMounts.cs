using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class WingMounts : MonoBehaviour
    {
        private const float FoldedHalfSpan = 1.56f;

        [SerializeField] private Transform _port;
        [SerializeField] private Transform _starboard;
        [SerializeField] private Transform _portTip;
        [SerializeField] private Transform _starboardTip;
        [SerializeField] private MeshRenderer[] _paintPanels;
        [SerializeField] private TrailRenderer[] _trails;
        [SerializeField] private float _sweep;

        private readonly int _printId = Shader.PropertyToID("_PostalPrint");
        private WingFlex _flex;
        private Vector3 _portRest;
        private Vector3 _starboardRest;
        private float _foldDegrees;

        public float Radius { get; private set; }
        public bool IsConfigured => _port != null && _starboard != null && _portTip != null &&
            _starboardTip != null && _paintPanels != null && _trails != null;

        private void OnDestroy()
        {
            _flex?.Dispose();
        }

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
            if (_flex == null)
            {
                _portRest = _portTip.localPosition;
                _starboardRest = _starboardTip.localPosition;
            }

            _port.localScale = new Vector3(span, 1f, 1f);
            _starboard.localScale = new Vector3(span, 1f, 1f);
            Vector3 arm = Vector3.Scale(_starboardRest, _starboard.localScale);
            float reach = Mathf.Max(0.1f, new Vector2(arm.x, arm.z).magnitude);
            float inward = Mathf.Acos(Mathf.Clamp01(FoldedHalfSpan / reach));
            _foldDegrees = (inward + Mathf.Atan2(arm.z, arm.x)) * Mathf.Rad2Deg;
            Vector3 tip = ReadTip(glider, 1f, 0f, 0f);
            Radius = tip.magnitude + 0.9f;
        }

        public void Paint(Material finish, FlightInsignia insignia)
        {
            if (_flex != null)
            {
                finish = _flex.GetFinish(finish);
            }

            finish.SetVector(_printId, insignia.Print);
            Color tint = insignia.Trace;
            foreach (TrailRenderer trail in _trails)
            {
                Color start = tint;
                start.a = 0.51f;
                Color end = tint;
                end.a = 0f;
                trail.startColor = start;
                trail.endColor = end;
            }

            foreach (MeshRenderer panel in _paintPanels)
            {
                panel.sharedMaterial = finish;
            }
        }

        public void CopyPanelTo(int index, MeshRenderer fragment)
        {
            MeshRenderer panel = _paintPanels[index];
            fragment.GetComponent<MeshFilter>().sharedMesh = panel.GetComponent<MeshFilter>().sharedMesh;
            fragment.sharedMaterial = panel.sharedMaterial;
            fragment.transform.SetPositionAndRotation(panel.transform.position, panel.transform.rotation);
            fragment.transform.localScale = panel.transform.lossyScale;
        }

        public void EnableFlex()
        {
            if (_flex == null)
            {
                _flex = new WingFlex(this, Mathf.Abs(_portRest.x), Mathf.Abs(_starboardRest.x));
            }
        }

        public void Pose(float fold, Vector2 bend, bool isTrailing)
        {
            float angle = Mathf.Lerp(_sweep, _foldDegrees, fold);
            _port.localRotation = Quaternion.Euler(0f, -angle, 0f);
            _starboard.localRotation = Quaternion.Euler(0f, angle, 0f);
            if (_flex != null)
            {
                _flex.SetBend(bend);
                _portTip.localPosition = _portRest + Vector3.up * bend.x;
                _starboardTip.localPosition = _starboardRest + Vector3.up * bend.y;
            }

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

        public Vector3 ReadTip(Transform glider, float side, float fold, float bend)
        {
            Transform hinge = _starboard;
            Vector3 tip = _starboardRest;
            if (side < 0f)
            {
                hinge = _port;
                tip = _portRest;
            }

            Vector3 arm = Vector3.Scale(tip + Vector3.up * bend, hinge.localScale);
            Quaternion swept = Quaternion.Euler(0f, side * Mathf.Lerp(_sweep, _foldDegrees, fold), 0f);
            Vector3 local = hinge.localPosition + swept * arm;
            return glider.InverseTransformPoint(hinge.parent.TransformPoint(local));
        }
    }
}
