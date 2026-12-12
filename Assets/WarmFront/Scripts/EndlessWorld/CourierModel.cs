using System;
using UnityEngine;
using WarmFront.Domain.Endless;
using Object = UnityEngine.Object;

namespace WarmFront.EndlessWorld
{
    public class CourierModel : IDisposable
    {
        private readonly Mesh[] _airframes =
        {
            LandscapeGeometry.CreateCourier(),
            LandscapeGeometry.CreateFloatplane(),
            LandscapeGeometry.CreatePostAirship(),
            LandscapeGeometry.CreatePostHelicopter(),
            LandscapeGeometry.CreateSportCourier(),
            LandscapeGeometry.CreatePostBalloon()
        };

        private readonly Mesh _propellerMesh = LandscapeGeometry.CreatePropeller();
        private readonly Mesh _rotorMesh = LandscapeGeometry.CreatePostRotor();
        private readonly Mesh _bagMesh = LandscapeGeometry.CreateMailbag();
        private readonly Mesh _basketMesh = LandscapeGeometry.CreatePostBasket();
        private readonly Mesh _cordMesh = LandscapeGeometry.CreateTowLine();
        private readonly Mesh _lidMesh = LandscapeGeometry.CreateSatchelLid();
        private readonly Mesh _armMesh = LandscapeGeometry.CreatePilotArm();
        private readonly Transform _airframe;
        private readonly Transform _propeller;
        private readonly Transform _rotor;
        private readonly Transform _bag;
        private readonly Transform _lid;
        private readonly Transform _port;
        private readonly Transform _starboard;
        private readonly Transform _arm;
        private readonly CourierWake _wake;
        private CourierKind _kind;
        private float _transferTime;
        private float _cableMount;
        private bool _isReceiving;

        public CourierModel(Transform parent, Material material)
        {
            _airframe = AirspaceModel.Place(parent, _airframes[0], material);
            _propeller = AirspaceModel.Place(_airframe, _propellerMesh, material);
            _rotor = AirspaceModel.Place(_airframe, _rotorMesh, material);
            _rotor.localPosition = Vector3.up * 3.14f;
            _bag = AirspaceModel.Place(_airframe, _bagMesh, material);
            _lid = AirspaceModel.Place(_bag, _lidMesh, material);
            _lid.localPosition = new Vector3(0f, 1.94f, 1.09f);
            _port = AirspaceModel.Place(_airframe, _cordMesh, material);
            _starboard = AirspaceModel.Place(_airframe, _cordMesh, material);
            _arm = AirspaceModel.Place(_airframe, _armMesh, material);
            _arm.localPosition = new Vector3(0.52f, 1.27f, -1.33f);
            _wake = new CourierWake(_airframe);
            Hide();
        }

        public void Join(MailOrder order)
        {
            _kind = order.Courier;
            _isReceiving = false;
            Mesh hull = _airframes[(int)_kind];
            _airframe.GetComponent<MeshFilter>().sharedMesh = hull;
            _airframe.name = hull.name;
            bool isBasket = order.IsBasketOnly();
            Mesh target = _bagMesh;
            float size = CourierPose.SatchelScale;
            if (isBasket)
            {
                target = _basketMesh;
                size = CourierPose.BasketScale;
            }

            _bag.localScale = Vector3.one * size;

            _bag.GetComponent<MeshFilter>().sharedMesh = target;
            _bag.name = target.name;
            _lid.gameObject.SetActive(isBasket == false);
            _arm.gameObject.SetActive(_kind == CourierKind.Biplane);
            _rotor.gameObject.SetActive(_kind == CourierKind.Helicopter);
            _propeller.gameObject.SetActive(_kind != CourierKind.Balloon);
            _propeller.localScale = Vector3.one;
            _cableMount = -0.62f;
            switch (_kind)
            {
                case CourierKind.Airship:
                    _propeller.localPosition = Vector3.back * 16.97f;
                    _propeller.localScale = Vector3.one * 1.3f;
                    _cableMount = -7.33f;
                    break;

                case CourierKind.Balloon:
                    _cableMount = -10.52f;
                    break;

                case CourierKind.Helicopter:
                    _propeller.localPosition = new Vector3(-0.49f, 1.61f, -8.13f);
                    _propeller.localScale = Vector3.one * 0.62f;
                    break;

                case CourierKind.Racer:
                    _propeller.localPosition = Vector3.forward * 3.42f;
                    break;

                default:
                    _propeller.localPosition = Vector3.forward * 3.57f;
                    break;
            }

            _wake.Begin(_kind);
            _airframe.gameObject.SetActive(true);
        }

        public void Receive(float time)
        {
            _isReceiving = true;
            _transferTime = time;
        }

        public Vector3 ReadTarget(bool isAlongside)
        {
            if (isAlongside)
            {
                return _airframe.TransformPoint(new Vector3(0f, 1f, 0f));
            }

            return _bag.position;
        }

        public Vector3 ReadTransferPoint()
        {
            return _bag.TransformPoint(new Vector3(0f, 1.18f, 0f));
        }

        public void Hide()
        {
            _airframe.gameObject.SetActive(false);
        }

        public void Draw(in CourierPose previous, in CourierPose current, float blend)
        {
            Vector3 position = Vector3.Lerp(previous.Position, current.Position, blend);
            Quaternion rotation = Quaternion.Slerp(previous.Rotation, current.Rotation, blend);
            Vector3 bag = Vector3.Lerp(previous.Bag, current.Bag, blend);
            Quaternion tilt = Quaternion.Slerp(previous.Tilt, current.Tilt, blend);
            _airframe.SetPositionAndRotation(position, rotation);
            _bag.SetPositionAndRotation(bag, tilt);
            float time = Mathf.Lerp(previous.Time, current.Time, blend);
            float spin = time * 1010f;
            if (_kind == CourierKind.Helicopter)
            {
                _rotor.localRotation = Quaternion.Euler(0f, time * 790f, 0f);
                _propeller.localRotation = Quaternion.Euler(0f, 90f, spin);
            }
            else
            {
                _propeller.localRotation = Quaternion.AngleAxis(spin, Vector3.forward);
            }

            float age = 0f;
            if (_isReceiving)
            {
                age = Mathf.Max(0f, time - _transferTime);
            }

            float raise = Mathf.SmoothStep(0f, 1f, age / 0.32f);
            float close = Mathf.SmoothStep(0f, 1f, (age - MailCargo.HandoffDuration) / 0.19f);
            _lid.localRotation = Quaternion.Euler(108f * (raise - close), 0f, 0f);
            float wave = raise * Mathf.SmoothStep(1f, 0f, (age - 1.38f) / 0.49f);
            _arm.localRotation = Quaternion.Euler(0f, 0f, -134f + wave * (91f + 32f * Mathf.Sin(age * 17f)));
            Connect(_port, -1f);
            Connect(_starboard, 1f);
            _wake.Draw(time);
        }

        public void Dispose()
        {
            foreach (Mesh mesh in _airframes)
            {
                Object.Destroy(mesh);
            }

            Object.Destroy(_propellerMesh);
            Object.Destroy(_rotorMesh);
            Object.Destroy(_bagMesh);
            Object.Destroy(_lidMesh);
            Object.Destroy(_armMesh);
            Object.Destroy(_basketMesh);
            Object.Destroy(_cordMesh);
            Object.Destroy(_airframe.gameObject);
        }

        private void Connect(Transform line, float side)
        {
            Vector3 from = _bag.TransformPoint(new Vector3(2.23f * side, 1.9f, 0f));
            Vector3 to = _airframe.TransformPoint(new Vector3(1.6f * side, _cableMount, -0.61f));
            Vector3 cable = to - from;
            line.SetPositionAndRotation(from, Quaternion.FromToRotation(Vector3.up, cable));
            line.localScale = new Vector3(1f, cable.magnitude, 1f);
        }
    }
}
