using UnityEngine;
using WarmFront.Domain.Endless;
using WarmFront.EndlessWorld;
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

        public void Apply(FleetAssembly assembly, GlideTuning tuning, HangarProgress progress = null)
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
            Material finish = _body.Paint(Paint);
            _wing.Paint(finish, new FlightInsignia(progress));
        }

        public void Restore(GlideState state)
        {
            gameObject.SetActive(true);
            _wing.EnableFlex();
            PoseWings(state);
            _wing.ClearTraces();
        }

        public void PoseWings(GlideState state)
        {
            Vector2 bend = new Vector2(state.Pressure.TipBend.X, state.Pressure.TipBend.Y);
            _wing.Pose(state.WingFold, bend, state.Speed > 40f && state.WingFold < 0.55f);
        }

        public Vector3 ReadWingContact(GlideState state, Vector3 center, float side)
        {
            const float ContactSpan = 0.8f;
            Vector3 tip = ReadWingTip(state, center, side);
            return Vector3.LerpUnclamped(center, tip, ContactSpan);
        }

        public Vector3 ReadWingTip(GlideState state, Vector3 center, float side)
        {
            float bend = state.Pressure.TipBend.Y;
            if (side < 0f)
            {
                bend = state.Pressure.TipBend.X;
            }

            Vector3 localTip = _wing.ReadTip(transform, side, state.WingFold, bend);
            return center + ReadRotation(state) * localTip;
        }

        public GliderSweep ReadSweep(GlideState previous, GlideState current)
        {
            Vector3 start = ToUnity(previous.Position);
            Vector3 end = ToUnity(current.Position);
            return new GliderSweep(start, end, ToUnity(current.Forward),
                ReadWingTip(previous, start, -1f), ReadWingTip(current, end, -1f),
                ReadWingTip(previous, start, 1f), ReadWingTip(current, end, 1f));
        }

        public void CopyWingTo(int index, MeshRenderer fragment)
        {
            _wing.CopyPanelTo(index, fragment);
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
