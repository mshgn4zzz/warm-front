using UnityEngine;
using WarmFront.Domain.Endless;
using NumericsVector = System.Numerics.Vector3;

namespace WarmFront.Endless.Unity
{
    public class GliderDisplay : MonoBehaviour
    {
        private FleetAssembly _assembly;
        private AirframeMounts _body;
        private WingMounts _wing;
        private GameObject _canopy;

        public Material Paint => _assembly.Coating.Paint;
        public float AirframeRadius => _wing.Radius;

        public void Apply(FleetAssembly assembly, GlideTuning tuning)
        {
            if (_body == null || _assembly.Airframe != assembly.Airframe)
            {
                ClearModel(_body);
                _body = Instantiate(assembly.Airframe.Model, transform).GetComponent<AirframeMounts>();
                _wing = null;
                _canopy = null;
            }

            if (_wing == null || _assembly.Wing != assembly.Wing)
            {
                ClearModel(_wing);
                _wing = Instantiate(assembly.Wing.Model, _body.Wing).GetComponent<WingMounts>();
            }

            if (_canopy == null || _assembly.Canopy != assembly.Canopy)
            {
                if (_canopy != null)
                {
                    _canopy.SetActive(false);
                    Destroy(_canopy);
                }

                _canopy = Instantiate(assembly.Canopy.Model, _body.Canopy);
            }

            _assembly = assembly;
            _wing.ApplySpan(1f + tuning.GlideLevel * 0.05f, transform);
            _body.Paint(Paint);
            _wing.Paint(Paint);
        }

        public void Restore(GlideState state)
        {
            gameObject.SetActive(true);
            Pose(state);
            _wing.ClearTraces();
        }

        public void Pose(GlideState state)
        {
            transform.SetPositionAndRotation(ToUnity(state.Position), ReadRotation(state));
            float speedShake = Mathf.InverseLerp(42f, 88f, state.Speed);
            float buffet = Mathf.Sin(Time.time * 35f) * speedShake * 2.2f;
            _wing.Pose(state.WingFold, buffet, state.Speed > 40f && state.WingFold < 0.55f);
        }

        public Vector3 ReadWingTip(GlideState state, Vector3 center, float side)
        {
            Vector3 localTip = _wing.ReadTip(transform, side, state.WingFold);
            return center + ReadRotation(state) * localTip;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private static void ClearModel(Component module)
        {
            if (module != null)
            {
                GameObject model = module.gameObject;
                model.SetActive(false);
                Destroy(model);
            }
        }

        private static Quaternion ReadRotation(GlideState state)
        {
            return Quaternion.LookRotation(ToUnity(state.Forward), ToUnity(state.Up));
        }

        private static Vector3 ToUnity(NumericsVector value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }
    }
}
