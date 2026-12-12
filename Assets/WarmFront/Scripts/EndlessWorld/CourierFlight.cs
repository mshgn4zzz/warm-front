using System;
using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public partial class CourierFlight : IDisposable
    {
        public const float SuspensionHeight = 7.65f;
        public const float TowDistance = 7.6f;

        private const float BankResponse = 4.7f;
        private const float CruiseHeadroom = 5.2f;
        private const float EntrySide = 28f;
        private const float EntryBehind = 21f;

        private readonly CourierModel _model;
        private readonly PostalLane _course;
        private CourierPose _previous;
        private CourierPose _current;
        private MailOrder _order;
        private Vector3 _entry;
        private Vector3 _tow;
        private Vector3 _velocity;
        private float _lateralTrim;
        private float _startDepth;
        private float _entryTime;
        private float _bank;
        private bool _isFlying;
        private bool _isLeaving;
        private bool _isAlongside;
        private bool _isReceiving;

        public CourierFlight(Transform parent, Material material, PostalLane course)
        {
            _model = new CourierModel(parent, material);
            _course = course;
        }

        public Vector3 ReadTarget()
        {
            return _model.ReadTarget(_isAlongside);
        }

        public Vector3 ReadTransferPoint()
        {
            return _model.ReadTransferPoint();
        }

        public float ReadDownwash(Vector3 position)
        {
            if (_isFlying == false || _isLeaving || _order.Courier != CourierKind.Helicopter)
            {
                return 0f;
            }

            Vector3 offset = _current.Position - position;
            float radial = offset.x * offset.x + offset.z * offset.z;
            float strength = Mathf.SmoothStep(1f, 0f, radial / (16f * 16f));
            float height = Mathf.InverseLerp(-1f, 5f, offset.y) * Mathf.InverseLerp(30f, 13f, offset.y);
            return -6.6f * strength * height;
        }

        public void Clear()
        {
            _isFlying = false;
            _isLeaving = false;
            _isReceiving = false;
            _model.Hide();
        }

        public CourierContact Step(ExpressChase chase, in GliderSweep pilot, float clock)
        {
            if (chase.IsActive)
            {
                _isAlongside = chase.IsAlongside;
                if (_isFlying == false || _isLeaving)
                {
                    Join(chase, pilot.Position, clock);
                    return CourierContact.None;
                }

                _previous = _current;
                Fly(chase, pilot.Position, clock);
                CourierContact contact = _current.CheckContact(pilot, _previous, _order.Courier);
                if (contact != CourierContact.None)
                {
                    _isAlongside = contact == CourierContact.Airframe;
                    _isReceiving = true;
                    _model.Receive(clock);
                }

                return contact;
            }

            if (_isFlying)
            {
                _previous = _current;
                Depart(pilot, clock);
            }

            return CourierContact.None;
        }

        public void Draw(float blend)
        {
            if (_isFlying)
            {
                _model.Draw(_previous, _current, blend);
            }
        }

        public void Dispose()
        {
            _model.Dispose();
        }

        private static Vector3 ReadSuspension(CourierKind kind)
        {
            switch (kind)
            {
                case CourierKind.Balloon:
                    return Vector3.up * 18.4f;

                case CourierKind.Airship:
                    return new Vector3(0f, 15.7f, 1.41f);

                case CourierKind.Helicopter:
                    return new Vector3(0f, 10.1f, 2.67f);

                case CourierKind.Floatplane:
                    return new Vector3(0f, 6.72f, 7.1f);

                default:
                    return new Vector3(0f, SuspensionHeight, TowDistance);
            }
        }

        private void Join(ExpressChase chase, Vector3 pilot, float clock)
        {
            _order = chase.Order;
            _tow = ReadSuspension(_order.Courier);
            _entryTime = ExpressChase.JoinDuration;
            if (_order.Courier == CourierKind.Helicopter)
            {
                _entryTime = 4.65f;
            }

            _entry = ReadEntry(chase, pilot);
            _velocity = Vector3.forward * chase.Speed;
            _bank = 0f;
            _lateralTrim = 0f;
            _departureAge = 0f;
            _isFlying = true;
            _isLeaving = false;
            _isReceiving = false;
            _current = new CourierPose(_entry + _tow, Quaternion.identity, _entry, Quaternion.identity, clock);
            _previous = _current;
            _model.Join(_order);
        }

        private Vector3 ReadEntry(ExpressChase chase, Vector3 pilot)
        {
            Vector3 destination = _course.SampleCourier(chase.Position, _order.Courier);
            if (_order.IsBasketOnly())
            {
                if (_order.Courier == CourierKind.Balloon)
                {
                    destination.y = _course.LimitHeight(destination.z, destination.y, 30f);
                    destination.y = Mathf.Min(destination.y, ArcadeFlightDynamics.Ceiling - 14f);
                }

                _startDepth = 0f;
                return destination;
            }

            float side = Mathf.Sign(pilot.x - destination.x);
            _startDepth = chase.Position - pilot.z + EntryBehind;
            float height = pilot.y + 13.7f;
            Vector3 entry = new Vector3(pilot.x + side * EntrySide, height, pilot.z - EntryBehind);
            if (IsEntryClear(entry, chase))
            {
                return entry;
            }

            entry.x = pilot.x - side * EntrySide;
            if (IsEntryClear(entry, chase))
            {
                return entry;
            }

            return new Vector3(pilot.x, height + 42f, pilot.z - EntryBehind);
        }

        private bool IsEntryClear(Vector3 entry, ExpressChase chase)
        {
            const int Intervals = 9;
            const float Radius = 10.3f;
            Vector3 center = _tow * 0.75f;
            Vector3 previous = entry + center;
            for (int step = 1; step <= Intervals; step++)
            {
                float time = _entryTime * step / Intervals;
                Vector3 lane = _course.SampleCourier(chase.Position + chase.Speed * time, _order.Courier);
                Vector3 next = BlendApproach(entry, lane, time) + center;
                if (Physics.CheckCapsule(previous, next, Radius, EndlessLandscape.TerrainMask,
                    QueryTriggerInteraction.Ignore))
                {
                    return false;
                }

                previous = next;
            }

            return true;
        }

        private Vector3 BlendApproach(Vector3 entry, Vector3 lane, float seconds)
        {
            if (_order.IsBasketOnly())
            {
                return lane;
            }

            float blend = Mathf.SmoothStep(0f, 1f, seconds / _entryTime);
            float z = lane.z - (1f - blend) * _startDepth;
            Vector3 approach = _course.Sample(z);
            Vector3 point = Vector3.Lerp(entry, approach, Mathf.Min(1f, blend * 1.67f));
            point = Vector3.Lerp(point, lane, blend * blend);
            point.z = z;
            return point;
        }

        private void Fly(ExpressChase chase, Vector3 pilot, float clock)
        {
            float seconds = Mathf.Max(0.0001f, clock - _previous.Time);
            Vector3 lane = _course.SampleCourier(chase.Position, _order.Courier);
            float gap = chase.Position - pilot.z;
            float drift = pilot.x - lane.x;
            float freePlay = 3.5f + 0.16f * Mathf.Max(0f, gap);
            float desired = Mathf.Sign(drift) * Mathf.Clamp(Mathf.Abs(drift) - freePlay, 0f, 4.7f);
            float trim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 20f, gap));
            _lateralTrim = Mathf.Lerp(_lateralTrim, desired, 1f - Mathf.Exp(-seconds * trim * 3.4f));
            lane.x += _lateralTrim;
            Vector3 point = BlendApproach(_entry, lane, chase.Age);
            float sway = Mathf.Sin(2.51f * chase.Age);
            float lift = Mathf.Sin(1.84f * chase.Age);
            if (_order.Courier == CourierKind.Balloon)
            {
                float rise = Mathf.Min(16f, chase.Age * 0.93f);
                float altitude = Mathf.Min(point.y + rise, ArcadeFlightDynamics.Ceiling - 14f);
                point.y = _course.LimitHeight(point.z, altitude, 30f);
            }

            Vector3 bag = point + new Vector3(0.55f * sway, 0.53f * lift, 0f);
            Vector3 position = point + _tow + Vector3.up * (0.42f * lift);
            float height = _course.LimitHeight(position.z, position.y, CruiseHeadroom);
            bag.y += height - position.y;
            position.y = height;
            if (_order.IsBasketOnly() == false && gap < -3.5f)
            {
                float reel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-3.5f, -10.5f, gap));
                bag = Vector3.Lerp(bag, position + new Vector3(0f, -3.2f, -1.9f), reel);
            }

            Vector3 speed = (position - _previous.Position) / seconds;
            float follow = 1f - Mathf.Exp(-seconds * 7.5f);
            _velocity = Vector3.Lerp(_velocity, speed, follow);
            Quaternion attitude = ReadAttitude(_velocity, seconds, 0f);
            Quaternion tilt = Quaternion.Euler(8f + sway * 5f, lift * 13f, _bank * 0.3f + sway * 7f);
            _current = new CourierPose(position, attitude, bag, tilt, clock);
        }

        private Quaternion ReadAttitude(Vector3 velocity, float seconds, float banking)
        {
            Vector3 direction = velocity.normalized;
            Vector3 previous = _previous.Rotation * Vector3.forward;
            if (_order.IsBasketOnly() || _order.Courier == CourierKind.Helicopter)
            {
                direction = new Vector3(velocity.x * 0.54f, 0f, Mathf.Max(velocity.z, 7f)).normalized;
            }

            float steer = Vector3.Cross(previous, direction).y;
            float roll = Mathf.Clamp(banking - steer * 94f, -48f, 48f);
            float blend = 1f - Mathf.Exp(-BankResponse * seconds);
            _bank = Mathf.Lerp(_bank, roll, blend);
            Vector3 forward = Vector3.Slerp(previous, direction, blend);
            return Quaternion.LookRotation(forward) * Quaternion.AngleAxis(_bank, Vector3.forward);
        }
    }
}
