using UnityEngine;
using WarmFront.Domain.Endless;
using NumericsVector = System.Numerics.Vector3;

namespace WarmFront.Endless.Unity
{
    public class GliderDisplay : MonoBehaviour
    {
        public const float HingeFoldDegrees = 72f;

        [SerializeField] private Transform _leftWing;
        [SerializeField] private Transform _rightWing;
        [SerializeField] private MeshRenderer[] _paint;
        [SerializeField] private Material[] _liveries;
        [SerializeField] private GameObject[] _glideParts;
        [SerializeField] private GameObject[] _controlParts;
        [SerializeField] private GameObject[] _wingParts;
        [SerializeField] private TrailRenderer[] _trails;

        public Material Paint => _paint[0].sharedMaterial;

        public void SetUp(Transform leftWing, Transform rightWing, MeshRenderer[] paint, Material[] liveries,
            GameObject[] glideParts, GameObject[] controlParts, GameObject[] wingParts, TrailRenderer[] trails)
        {
            _leftWing = leftWing;
            _rightWing = rightWing;
            _paint = paint;
            _liveries = liveries;
            _glideParts = glideParts;
            _controlParts = controlParts;
            _wingParts = wingParts;
            _trails = trails;
        }

        public void Apply(HangarProgress progress)
        {
            Material paint = _liveries[progress.SelectedLivery];
            foreach (MeshRenderer panel in _paint)
            {
                panel.sharedMaterial = paint;
            }

            GlideTuning tuning = progress.Tuning;
            SetInstalledParts(_glideParts, tuning.GlideLevel);
            SetInstalledParts(_controlParts, tuning.ControlLevel);
            SetInstalledParts(_wingParts, tuning.WingLevel);
            Vector3 span = new(1f + tuning.GlideLevel * 0.05f, 1f, 1f);
            _leftWing.localScale = span;
            _rightWing.localScale = span;
        }

        public void Restore(GlideState state)
        {
            gameObject.SetActive(true);
            Pose(state);
            foreach (TrailRenderer trail in _trails)
            {
                trail.Clear();
            }
        }

        public void Pose(GlideState state)
        {
            Vector3 forward = ToUnity(state.Forward);
            Vector3 up = ToUnity(state.Up);
            transform.SetPositionAndRotation(ToUnity(state.Position), Quaternion.LookRotation(forward, up));

            float buffet = Mathf.Sin(Time.time * 35f) * Mathf.InverseLerp(42f, 88f, state.Speed) * 2.2f;
            float angle = state.WingFold * HingeFoldDegrees;
            _leftWing.localRotation = Quaternion.Euler(0f, -angle, -buffet);
            _rightWing.localRotation = Quaternion.Euler(0f, angle, buffet);

            foreach (TrailRenderer trail in _trails)
            {
                trail.emitting = state.Speed > 40f && state.WingFold < 0.55f;
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private static void SetInstalledParts(GameObject[] parts, int level)
        {
            for (int index = 0; index < parts.Length; index++)
            {
                parts[index].SetActive(index < level * 2);
            }
        }

        private static Vector3 ToUnity(NumericsVector value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }
    }
}
