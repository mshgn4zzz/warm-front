using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WarmFront.EndlessWorld
{
    public class MailCargo : IDisposable
    {
        public const float HandoffDuration = 0.87f;

        private const float PickupDuration = 0.89f;
        private const float DeliveryDuration = 1.86f;
        private const float RackScale = 0.202f;
        private const float DropScale = 0.33f;
        private const float LossDuration = 1.97f;

        private readonly int _focus = Shader.PropertyToID("_WFMailFocus");
        private readonly Transform _parcel;
        private readonly Transform _silk;
        private readonly MeshFilter _letters;
        private readonly MeshFilter _canopy;
        private readonly MailBurst _burst;
        private Pose _start;
        private Vector3 _destination;
        private Vector3 _pickup;
        private CargoState _state;
        private float _startTime;
        private float _startScale;
        private float _releaseSpeed;
        private Vector3 _dropVelocity;
        private float _side;
        private bool _isStamped;
        private bool _isFocusing;

        public MailCargo(Transform parent, Material material, Mesh parcel, Mesh silk)
        {
            _parcel = AirspaceModel.Place(parent, parcel, material);
            _parcel.name = "Mail in transit";
            _silk = AirspaceModel.Place(parent, silk, material);
            _silk.name = "Delivery chute";
            _letters = _parcel.GetComponent<MeshFilter>();
            _canopy = _silk.GetComponent<MeshFilter>();
            _burst = new MailBurst(parent, material);
            Clear();
        }

        public void Clear()
        {
            Close();
            EndFocus();
            _burst.Clear();
        }

        public void Load(Transform parcel, Vector3 pilot, float speed, float time, Mesh letter, Mesh chute)
        {
            _start = new Pose(parcel.position, parcel.rotation);
            _startScale = parcel.localScale.x;
            _pickup = _start.position - pilot;
            _side = Mathf.Sign(_pickup.x);
            _startTime = time;
            _state = CargoState.Aboard;
            _letters.sharedMesh = letter;
            _canopy.sharedMesh = chute;
            _parcel.gameObject.SetActive(true);
            _parcel.SetPositionAndRotation(_start.position, _start.rotation);
            _parcel.localScale = parcel.localScale;
            _burst.Release(_start.position, speed, time, 1f);
        }

        public void HandOff(float speed, float time)
        {
            if (_state == CargoState.Aboard)
            {
                _startTime = time;
                _releaseSpeed = speed;
                _state = CargoState.Handoff;
                _isStamped = false;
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
                _burst.Release(_start.position, speed, time, 1.24f);
            }
        }

        public void Drop(Vector3 velocity, float time)
        {
            if (_state == CargoState.Aboard)
            {
                _start = new Pose(_parcel.position, _parcel.rotation);
                _dropVelocity = velocity;
                float bank = (_start.rotation * Vector3.right).y;
                if (Mathf.Abs(bank) > 0.06f)
                {
                    _side = -Mathf.Sign(bank);
                }

                _startTime = time;
                _state = CargoState.Lost;
                _silk.gameObject.SetActive(false);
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

                case CargoState.Lost:
                    Fall(age);
                    break;
            }

            if (_state == CargoState.Handoff || _state == CargoState.Parachute)
            {
                Focus(_parcel.position, age);
            }
            else if (_isFocusing)
            {
                Focus(destination, age);
            }

            _burst.Draw(time);
        }

        public void Dispose()
        {
            EndFocus();
            _burst.Dispose();
            Object.Destroy(_parcel.gameObject);
            Object.Destroy(_silk.gameObject);
        }

        private static Pose ReadRack(Pose aircraft)
        {
            Vector3 point = aircraft.position + aircraft.rotation * new Vector3(0f, 0.69f, -1.32f);
            Quaternion angle = aircraft.rotation * Quaternion.Euler(54f, 0f, 0f);
            return new Pose(point, angle);
        }

        private void Focus(Vector3 point, float age)
        {
            const float Duration = 1.48f;
            if (age >= Duration)
            {
                EndFocus();
                return;
            }

            float appear = Mathf.SmoothStep(0f, 1f, age / 0.13f);
            float fade = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.96f, Duration, age));
            Shader.SetGlobalVector(_focus, new Vector4(point.x, point.y, point.z, appear * fade));
            _isFocusing = true;
        }

        private void EndFocus()
        {
            if (_isFocusing)
            {
                Shader.SetGlobalVector(_focus, Vector4.zero);
                _isFocusing = false;
            }
        }

        private void Close()
        {
            _state = CargoState.Empty;
            _parcel.gameObject.SetActive(false);
            _silk.gameObject.SetActive(false);
        }

        private void Stow(Pose aircraft, float t)
        {
            Pose rack = ReadRack(aircraft);
            float travel = Mathf.SmoothStep(0f, 1f, t / 0.81f);
            float bounce = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.81f, 1f, t));
            float arc = Mathf.Sin(Mathf.PI * travel);
            Vector3 point = Vector3.Lerp(aircraft.position + _pickup, rack.position, travel);
            point += new Vector3(3.21f * _side * arc, 3.47f * arc + 0.21f * bounce, -1.24f * arc);
            Quaternion tilt = Quaternion.Slerp(_start.rotation, rack.rotation, travel);
            tilt *= Quaternion.Euler(-22f * arc, _side * 27f * arc, _side * (arc * 39f - 6f * bounce));
            float scale = Mathf.Lerp(_startScale, 0.37f, Mathf.SmoothStep(0f, 1f, t * 3.7f));
            scale = Mathf.Lerp(scale, RackScale, Mathf.SmoothStep(0f, 1f, (t - 0.32f) / 0.5f));
            _parcel.SetPositionAndRotation(point, tilt);
            _parcel.localScale = Vector3.one * scale;
        }

        private void Transfer(Pose aircraft, Vector3 destination, float t)
        {
            Pose rack = ReadRack(aircraft);
            float arc = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            float travel = Mathf.SmoothStep(0f, 1f, t);
            Vector3 point = Vector3.Lerp(rack.position, destination, travel);
            point += new Vector3(_side * 2.4f, 5.85f, -1.52f) * arc;
            Quaternion angle = Quaternion.Slerp(rack.rotation, Quaternion.Euler(60f, 0f, 0f), travel);
            angle *= Quaternion.Euler(-46f * arc, 18f * arc, _side * arc * 34f);
            _parcel.SetPositionAndRotation(point, angle);
            _parcel.localScale = Vector3.one * (RackScale + 0.115f * arc);
            if (_isStamped == false && t >= 0.85f)
            {
                _isStamped = true;
                _burst.Release(point, _releaseSpeed, _startTime + HandoffDuration * 0.85f, 1.24f);
            }

            if (t >= 1f)
            {
                Close();
            }
        }

        private void Deliver(float t)
        {
            if (t >= 1f)
            {
                Close();
                return;
            }

            float arc = Mathf.Sin(Mathf.PI * t);
            float open = Mathf.SmoothStep(0f, 1f, t * 3.4f);
            float side = Mathf.Sign(_destination.x - _start.position.x);
            float glide = t * t * (2f - t);
            Vector3 point = Vector3.Lerp(_start.position, _destination, glide);
            float drift = t * (1f - t) * (1f - t) * DeliveryDuration * _releaseSpeed;
            point += new Vector3(4.2f * side * arc, 10.8f * arc, drift);
            Quaternion tilt = Quaternion.Euler(8f, 21f * side, -18f * side * arc);
            _parcel.SetPositionAndRotation(point, Quaternion.Slerp(_start.rotation, tilt, open));
            _parcel.localScale = Vector3.one * Mathf.Lerp(RackScale, DropScale, open);
            _silk.localScale = Vector3.one * (DropScale * open);
            Vector3 line = tilt * Vector3.up * (MailDrop.HarnessLength * DropScale * open);
            _silk.SetPositionAndRotation(point + line, tilt);
        }

        private void Fall(float age)
        {
            if (age >= LossDuration)
            {
                Close();
                return;
            }

            float slip = Mathf.SmoothStep(0f, 1f, age / 0.34f);
            float fall = Mathf.Max(0f, age - 0.14f);
            Vector3 coast = _dropVelocity * (age - 0.21f * age * age);
            Vector3 point = _start.position + coast + new Vector3(_side * (2.38f * slip + fall * 1.74f),
                -1.24f * slip - 7.3f * fall * fall, -0.86f * slip);
            Quaternion roll = Quaternion.Euler(177f * fall, 42f * age, _side * (54f * slip + 212f * fall));
            _parcel.SetPositionAndRotation(point, _start.rotation * roll);
            _parcel.localScale = Vector3.one * RackScale;
        }
    }
}
