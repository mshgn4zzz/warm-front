using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WarmFront.EndlessWorld
{
    public class CourierModel : IDisposable
    {
        private readonly Mesh _airframeMesh = LandscapeGeometry.CreateCourier();
        private readonly Mesh _propellerMesh = LandscapeGeometry.CreatePropeller();
        private readonly Mesh _bagMesh = LandscapeGeometry.CreateMailbag();
        private readonly Mesh _cordMesh = LandscapeGeometry.CreateTowLine();
        private readonly Transform _airframe;
        private readonly Transform _propeller;
        private readonly Transform _bag;
        private readonly Transform _port;
        private readonly Transform _starboard;

        public CourierModel(Transform parent, Material material)
        {
            _airframe = AirspaceModel.Place(parent, _airframeMesh, material);
            _propeller = AirspaceModel.Place(_airframe, _propellerMesh, material);
            _propeller.localPosition = Vector3.forward * 3.24f;
            _bag = AirspaceModel.Place(_airframe, _bagMesh, material);
            _port = AirspaceModel.Place(_airframe, _cordMesh, material);
            _starboard = AirspaceModel.Place(_airframe, _cordMesh, material);
            Show(false);
        }

        public Vector3 ReadTarget(bool isAlongside)
        {
            if (isAlongside)
            {
                return _airframe.TransformPoint(new Vector3(0f, 1f, 0f));
            }

            return _bag.position;
        }

        public void Show(bool isVisible)
        {
            _airframe.gameObject.SetActive(isVisible);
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
            _propeller.localRotation = Quaternion.AngleAxis(time * 1010f, Vector3.forward);
            Connect(_port, -1f);
            Connect(_starboard, 1f);
        }

        public void Dispose()
        {
            Object.Destroy(_airframeMesh);
            Object.Destroy(_propellerMesh);
            Object.Destroy(_bagMesh);
            Object.Destroy(_cordMesh);
            Object.Destroy(_airframe.gameObject);
        }

        private void Connect(Transform line, float side)
        {
            Vector3 from = _bag.TransformPoint(new Vector3(2.23f * side, 1.9f, 0f));
            Vector3 to = _airframe.TransformPoint(new Vector3(1.9f * side, -0.62f, -0.61f));
            Vector3 cable = to - from;
            line.SetPositionAndRotation(from, Quaternion.FromToRotation(Vector3.up, cable));
            line.localScale = new Vector3(1f, cable.magnitude, 1f);
        }
    }
}
