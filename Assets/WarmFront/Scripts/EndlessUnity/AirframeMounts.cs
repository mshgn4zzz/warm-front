using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class AirframeMounts : MonoBehaviour
    {
        [SerializeField] private Transform _wing;
        [SerializeField] private Transform _canopy;
        [SerializeField] private MeshRenderer[] _paintPanels;

        public Transform Wing => _wing;
        public Transform Canopy => _canopy;
        public bool IsConfigured => _wing != null && _canopy != null && _paintPanels != null;

        public void SetUp(Transform wing, Transform canopy, MeshRenderer[] paintPanels)
        {
            _wing = wing;
            _canopy = canopy;
            _paintPanels = paintPanels;
        }

        public void Paint(Material finish)
        {
            foreach (MeshRenderer panel in _paintPanels)
            {
                panel.sharedMaterial = finish;
            }
        }
    }
}
