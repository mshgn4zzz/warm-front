using System;
using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class AirframeMounts : MonoBehaviour
    {
        [SerializeField] private Transform _wing;
        [SerializeField] private Transform _canopy;
        [SerializeField] private MeshRenderer[] _paintPanels;
        [SerializeField] private Texture2D _markings;

        private Material _finish;
        private Material _source;

        public Transform Wing => _wing;
        public Transform Canopy => _canopy;
        public Texture2D Markings => _markings;
        public bool IsConfigured => _wing != null && _canopy != null && _paintPanels != null;

        private void OnDestroy()
        {
            if (_finish != null)
            {
                Destroy(_finish);
            }
        }

        public void SetUp(Transform wing, Transform canopy, MeshRenderer[] paintPanels, Texture2D markings)
        {
            if (wing == null || canopy == null || paintPanels == null || paintPanels.Length == 0)
            {
                throw new ArgumentException("Airframes need a wing socket, cockpit socket and paint panels.");
            }

            _wing = wing;
            _canopy = canopy;
            _paintPanels = paintPanels;
            _markings = markings;
        }

        public Material Paint(Material source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (_source == source && _finish != null)
            {
                return _finish;
            }

            if (_finish != null)
            {
                Destroy(_finish);
            }

            _source = source;
            _finish = new Material(source);
            if (_markings != null && _finish.HasProperty("_Markings"))
            {
                _finish.SetTexture("_Markings", _markings);
                _finish.SetFloat("_HasMarkings", 1f);
            }

            foreach (MeshRenderer panel in _paintPanels)
            {
                panel.sharedMaterial = _finish;
            }

            return _finish;
        }
    }
}
