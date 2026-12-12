using System;
using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public class CourierFlight : IDisposable
    {
        public const float SuspensionHeight = 7.65f;
        public const float TowDistance = 7.6f;

        private const float BankResponse = 4.7f;
        private const float TurnTime = 1.43f;
        private const float FlyPastTime = 0.61f;
        private const float WindupTime = 1.15f;
        private const float EntrySide = 70f;
        private const float JoinDistance = 110f;

        private readonly CourierModel _model;
        private readonly PostalLane _course;
        private CourierPose _previous;
        private CourierPose _current;
        private Vector3 _entry;
        private Vector3 _velocity;
        private Vector3 _lineAtExit;
        private Vector3 _escapeSpeed;
        private Vector3 _escapeStart;
        private float _lateralTrim;
        private float _departureAge;
        private float _turnDuration;
        private float _side;
        private float _bank;
        private bool _isFlying;
        private bool _isLeaving;
        private bool _isAlongside;

        public CourierFlight(Transform parent, Material material, PostalLane course)
        {
            _model = new CourierModel(parent, material);
            _course = course;
        }

        public Vector3 ReadTarget()
        {
            return _model.ReadTarget(_isAlongside);
        }

        public void Clear()
        {
            _isFlying = false;
            _isLeaving = false;
            _model.Show(false);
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
                CourierContact contact = _current.CheckContact(pilot, _previous);
                if (contact != CourierContact.None)
                {
                    _isAlongside = contact == CourierContact.Airframe;
                }

                return contact;
            }

            if (_isFlying)
            {
                _previous = _current;
                Depart(pilot.Position, clock);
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

        private static float ReadIntegral(float time, float duration)
        {
            if (time >= duration)
            {
                return time - duration * 0.5f;
            }

            float t = time / duration;
            return time * t * t * (1f - 0.5f * t);
        }

        private static Vector3 BlendApproach(Vector3 entry, Vector3 lane, float seconds)
        {
            float age = seconds / ExpressChase.JoinDuration;
            float approach = (lane.z - entry.z) / JoinDistance;
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.Max(age, approach));
            Vector3 point = Vector3.Lerp(entry, lane, blend);
            point.z = lane.z;
            return point;
        }

        private Vector3 ReadEntry(ExpressChase chase, Vector3 pilot)
        {
            Vector3 destination = _course.Sample(chase.Position);
            float side = Mathf.Sign(pilot.x - destination.x);
            float height = Mathf.Max(pilot.y, destination.y) + 32f;
            Vector3 entry = new Vector3(pilot.x + side * EntrySide, height, chase.Position);
            if (IsEntryClear(entry, chase.Speed))
            {
                return entry;
            }

            entry.x = pilot.x - side * EntrySide;
            if (IsEntryClear(entry, chase.Speed))
            {
                return entry;
            }

            return new Vector3(pilot.x, height + 54f, chase.Position);
        }

        private bool IsEntryClear(Vector3 entry, float speed)
        {
            const float Radius = 10f;
            const int Intervals = 5;
            float duration = Mathf.Min(ExpressChase.JoinDuration, JoinDistance / speed);
            Vector3 center = new Vector3(0f, SuspensionHeight * 0.75f, TowDistance * 0.75f);
            Vector3 previous = entry + center;
            for (int step = 1; step < Intervals; step++)
            {
                float time = duration * step / Intervals;
                Vector3 lane = _course.Sample(entry.z + speed * time);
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

        private void Join(ExpressChase chase, Vector3 pilot, float clock)
        {
            _entry = ReadEntry(chase, pilot);
            _velocity = Vector3.forward * chase.Speed;
            _bank = 0f;
            _lateralTrim = 0f;
            _departureAge = 0f;
            _isFlying = true;
            _isLeaving = false;
            Vector3 plane = _entry + new Vector3(0f, SuspensionHeight, TowDistance);
            _current = new CourierPose(plane, Quaternion.identity, _entry, Quaternion.identity, clock);
            _previous = _current;
            _model.Show(true);
        }

        private void Fly(ExpressChase chase, Vector3 pilot, float clock)
        {
            float seconds = Mathf.Max(0.0001f, clock - _previous.Time);
            Vector3 lane = _course.Sample(chase.Position);
            float gap = chase.Position - pilot.z;
            float drift = pilot.x - lane.x;
            float freePlay = 3.5f + 0.16f * Mathf.Max(0f, gap);
            float desired = Mathf.Sign(drift) * Mathf.Clamp(Mathf.Abs(drift) - freePlay, 0f, 5.2f);
            float trim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 20f, gap));
            _lateralTrim = Mathf.Lerp(_lateralTrim, desired, 1f - Mathf.Exp(-seconds * trim * 3.4f));
            lane.x += _lateralTrim;
            Vector3 point = BlendApproach(_entry, lane, chase.Age);
            float sway = Mathf.Sin(2.51f * chase.Age);
            float lift = Mathf.Sin(1.84f * chase.Age);
            Vector3 bag = point + new Vector3(0.55f * sway, 0.53f * lift, 0f);
            Vector3 position = point + new Vector3(0f, SuspensionHeight + 0.42f * lift, TowDistance);
            Vector3 speed = (position - _previous.Position) / seconds;
            float follow = 1f - Mathf.Exp(-seconds * 7.5f);
            _velocity = Vector3.Lerp(_velocity, speed, follow);
            Quaternion attitude = ReadAttitude(_velocity, seconds, 0f);
            Quaternion tilt = Quaternion.Euler(8f + sway * 5f, lift * 13f, _bank * 0.3f + sway * 7f);
            _current = new CourierPose(position, attitude, bag, tilt, clock);
        }

        private void Depart(Vector3 pilot, float clock)
        {
            float seconds = Mathf.Max(0f, clock - _previous.Time);
            if (_isLeaving == false)
            {
                _isLeaving = true;
                _escapeStart = _previous.Position;
                _lineAtExit = _previous.Bag - _previous.Position;
                _escapeSpeed = _velocity;
                _side = Mathf.Sign(_previous.Position.x - pilot.x);
                _turnDuration = TurnTime;
                if (_escapeStart.z < pilot.z - 3f)
                {
                    _turnDuration = FlyPastTime;
                }
            }

            _departureAge += seconds;
            float turn = Mathf.SmoothStep(0f, 1f, _departureAge / _turnDuration);
            Vector3 exit = new Vector3(_side * 54f, 50f, 46f);
            Vector3 position = _escapeStart + _escapeSpeed * _departureAge;
            position += (exit - _escapeSpeed) * ReadIntegral(_departureAge, _turnDuration);
            Vector3 speed = Vector3.Lerp(_escapeSpeed, exit, turn);
            float banking = -_side * 36f * Mathf.Sin(Mathf.PI * turn);
            Quaternion attitude = ReadAttitude(speed, seconds, banking);
            float reel = Mathf.SmoothStep(0f, 1f, (_departureAge - 0.16f) / WindupTime);
            Vector3 line = Vector3.Lerp(_lineAtExit,
                new Vector3(0f, -3.2f, -1.9f), reel);
            Vector3 bag = position + Quaternion.Slerp(Quaternion.identity, attitude, reel) * line;
            Quaternion tilt = Quaternion.Slerp(_previous.Tilt, attitude, 1f - Mathf.Exp(-seconds * 4f));
            _current = new CourierPose(position, attitude, bag, tilt, clock);

            Vector3 delta = position - pilot;
            float margin = Mathf.Max(0f, delta.z) + 100f;
            if (Mathf.Abs(delta.x) > margin || delta.y > margin || delta.z < -72f || _departureAge >= 9f)
            {
                Clear();
            }
        }

        private Quaternion ReadAttitude(Vector3 velocity, float seconds, float banking)
        {
            Vector3 direction = velocity.normalized;
            Vector3 previous = _previous.Rotation * Vector3.forward;
            float steer = Vector3.Cross(previous, direction).y;
            float roll = Mathf.Clamp(banking - steer * 94f, -48f, 48f);
            float blend = 1f - Mathf.Exp(-BankResponse * seconds);
            _bank = Mathf.Lerp(_bank, roll, blend);
            Vector3 forward = Vector3.Slerp(previous, direction, blend);
            return Quaternion.LookRotation(forward) * Quaternion.AngleAxis(_bank, Vector3.forward);
        }
    }
}
