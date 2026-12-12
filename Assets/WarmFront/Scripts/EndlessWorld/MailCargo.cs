using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WarmFront.EndlessWorld
{
    public class MailCargo : IDisposable
    {
        private const float PickupDuration = 0.32f;
        private const float HandoffDuration = 0.45f;
        private const float DeliveryDuration = 1.3f;
        private const float ChuteDrag = 1.85f;
        private const float RackScale = 0.172f;
        private const float DropScale = 0.31f;

        private readonly Transform _parcel;
        private readonly Transform _silk;
        private Pose _start;
        private Vector3 _destination;
        private CargoState _state;
        private float _startTime;
        private float _startScale;
        private float _releaseSpeed;

        public MailCargo(Transform parent, Material material, Mesh parcel, Mesh silk)
        {
            _parcel = AirspaceModel.Place(parent, parcel, material);
            _parcel.name = "Mail in transit";
            _silk = AirspaceModel.Place(parent, silk, material);
            _silk.name = "Delivery chute";
            Clear();
        }

        public void Clear()
        {
            _state = CargoState.Empty;
            _parcel.gameObject.SetActive(false);
            _silk.gameObject.SetActive(false);
        }

        public void Load(Transform parcel, float time)
        {
            _start = new Pose(parcel.position, parcel.rotation);
            _startScale = parcel.localScale.x;
            _startTime = time;
            _state = CargoState.Aboard;
            _parcel.gameObject.SetActive(true);
            _parcel.SetPositionAndRotation(_start.position, _start.rotation);
            _parcel.localScale = parcel.localScale;
        }

        public void HandOff(float time)
        {
            if (_state == CargoState.Aboard)
            {
                _startTime = time;
                _state = CargoState.Handoff;
            }
        }

        public void Post(Vector3 office, float speed, float time)
        {
            if (_state == CargoState.Aboard)
            {
                _start = new Pose(_parcel.position, _parcel.rotation);
                _destination = office;
                _releaseSpeed = speed;
                _startTime = time;
                _state = CargoState.Parachute;
                _silk.gameObject.SetActive(true);
            }
        }

        public void Draw(Pose aircraft, Vector3 destination, float time)
        {
            float age = Mathf.Max(0f, time - _startTime);
            switch (_state)
            {
                case CargoState.Aboard:
                    Stow(aircraft, Mathf.Clamp01(age / PickupDuration));
                    break;
                case CargoState.Handoff:
                    Transfer(aircraft, destination, age / HandoffDuration);
                    break;
                case CargoState.Parachute:
                    Deliver(age / DeliveryDuration);
                    break;
            }
        }

        public void Dispose()
        {
            Object.Destroy(_parcel.gameObject);
            Object.Destroy(_silk.gameObject);
        }

        private static Pose ReadRack(Pose aircraft)
        {
            Vector3 point = aircraft.position + aircraft.rotation * new Vector3(0f, 0.66f, -1.32f);
            Quaternion angle = aircraft.rotation * Quaternion.Euler(54f, 0f, 0f);
            return new Pose(point, angle);
        }

        private void Stow(Pose aircraft, float t)
        {
            Pose rack = ReadRack(aircraft);
            float blend = Mathf.SmoothStep(0f, 1f, t);
            Vector3 start = _start.position;
            start.z = Mathf.Max(start.z, rack.position.z - 1f);
            Vector3 point = Vector3.Lerp(start, rack.position, blend);
            point.y += 1.15f * Mathf.Sin(Mathf.PI * t);
            Quaternion tilt = Quaternion.Slerp(_start.rotation, rack.rotation, blend);
            _parcel.SetPositionAndRotation(point, tilt);
            _parcel.localScale = Vector3.one * Mathf.Lerp(_startScale, RackScale, blend);
        }

        private void Transfer(Pose aircraft, Vector3 destination, float t)
        {
            if (t >= 1f)
            {
                Clear();
                return;
            }

            Pose rack = ReadRack(aircraft);
            float arc = Mathf.Sin(t * Mathf.PI);
            Vector3 point = Vector3.Lerp(rack.position, destination, t);
            point.y += 3.62f * arc;
            Quaternion angle = Quaternion.Slerp(rack.rotation, Quaternion.Euler(16f, 25f, -32f), t);
            _parcel.SetPositionAndRotation(point, angle);
            _parcel.localScale = Vector3.one * ((RackScale + 0.14f * arc) * (1f - t * t * t));
        }

        private void Deliver(float t)
        {
            if (t >= 1f)
            {
                Clear();
                return;
            }

            float arc = Mathf.Sin(Mathf.PI * t);
            float open = Mathf.SmoothStep(0f, 1f, t * 5f);
            float side = Mathf.Sign(_destination.x - _start.position.x);
            Vector3 point = Vector3.Lerp(_start.position, _destination, t * t * t);
            float drift = (1f - Mathf.Exp(-ChuteDrag * t * DeliveryDuration)) / ChuteDrag;
            point += new Vector3(1.25f * side * arc, 6.5f * arc, drift * _releaseSpeed);
            Quaternion tilt = Quaternion.Euler(8f, 21f * side, -18f * side * arc);
            _parcel.SetPositionAndRotation(point, Quaternion.Slerp(_start.rotation, tilt, open));
            _parcel.localScale = Vector3.one * Mathf.Lerp(RackScale, DropScale, open);
            _silk.localScale = Vector3.one * (DropScale * open);
            Vector3 line = tilt * Vector3.up * (MailDrop.HarnessLength * DropScale * open);
            _silk.SetPositionAndRotation(point + line, tilt);
        }
    }
}
