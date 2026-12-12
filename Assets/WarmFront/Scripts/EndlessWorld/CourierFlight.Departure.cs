using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public partial class CourierFlight
    {
        private const float TurnTime = 1.48f;
        private const float BankHeadroom = 9.4f;
        private const float FlyPastTime = 0.83f;
        private const float WindupTime = 1.12f;
        private const float SaluteTime = 1.09f;

        private Vector3 _lineAtExit;
        private Vector3 _escapeSpeed;
        private Vector3 _escapeStart;
        private Vector3 _pilotAtExit;
        private Vector3 _escortOffset;
        private float _departureAge;
        private float _turnDuration;
        private float _side;
        private bool _isTurnPlanned;

        private static float ReadIntegral(float time, float duration)
        {
            if (time >= duration)
            {
                return time - duration * 0.5f;
            }

            float t = time / duration;
            return time * t * t * (1f - 0.5f * t);
        }

        private void BeginDeparture(in GliderSweep pilot)
        {
            _isLeaving = true;
            _isTurnPlanned = false;
            _escapeStart = _previous.Position;
            _lineAtExit = _previous.Bag - _previous.Position;
            _escapeSpeed = _velocity;
            _pilotAtExit = pilot.Start;
            _escortOffset = Vector3.zero;
            _side = Mathf.Sign(_previous.Position.x - pilot.Start.x);
            _turnDuration = TurnTime;
            if (_escapeStart.z < pilot.Position.z - 3f && _isReceiving == false)
            {
                _turnDuration = FlyPastTime;
            }
        }

        private Vector3 ComputeTurn(float age, Vector3 velocity)
        {
            Vector3 position = _escapeStart + _escortOffset + _escapeSpeed * age;
            position += (velocity - _escapeSpeed) * ReadIntegral(age, _turnDuration);
            float headroom = Mathf.SmoothStep(CruiseHeadroom, BankHeadroom, 2f * age / _turnDuration);
            position.y = _course.LimitHeight(position.z, position.y, headroom);
            return position;
        }

        private float ReadClearance(Vector3 velocity)
        {
            const int Intervals = 8;
            const float Radius = 8.6f;
            Vector3 start = _escapeStart + _escortOffset;
            for (int step = 1; step <= Intervals; step++)
            {
                float age = step * 0.25f;
                Vector3 point = ComputeTurn(age, velocity);
                if (Physics.CheckCapsule(start, point, Radius, EndlessLandscape.TerrainMask,
                    QueryTriggerInteraction.Ignore))
                {
                    return age;
                }

                start = point;
            }

            return float.PositiveInfinity;
        }

        private void PlanTurn(Vector3 velocity)
        {
            _isTurnPlanned = true;
            float clear = ReadClearance(velocity);
            if (float.IsPositiveInfinity(clear))
            {
                return;
            }

            velocity.x = -velocity.x;
            if (ReadClearance(velocity) > clear)
            {
                _side = -_side;
            }
        }

        private void Depart(in GliderSweep pilot, float clock)
        {
            if (_isLeaving == false)
            {
                BeginDeparture(pilot);
            }

            float seconds = Mathf.Max(0f, clock - _previous.Time);
            _departureAge += seconds;
            float age = _departureAge;
            bool isAerostat = _order.IsBasketOnly();
            if (_isReceiving && isAerostat == false)
            {
                if (age <= SaluteTime)
                {
                    Salute(pilot, seconds, clock);
                    return;
                }

                age -= SaluteTime;
            }

            float turn = Mathf.SmoothStep(0f, 1f, age / _turnDuration);
            Vector3 exit = new Vector3(_side * 54f, 50f, 46f);
            if (isAerostat)
            {
                exit = new Vector3(_side * 8f, 10f, 5f);
            }

            if (_isTurnPlanned == false)
            {
                PlanTurn(exit);
                exit.x = _side * Mathf.Abs(exit.x);
            }

            Vector3 position = ComputeTurn(age, exit);
            Vector3 speed = Vector3.Lerp(_escapeSpeed, exit, turn);
            float banking = -_side * 36f * Mathf.Sin(Mathf.PI * turn);
            Quaternion attitude = ReadAttitude(speed, seconds, banking);
            Vector3 bag = position + _lineAtExit;
            if (isAerostat)
            {
                if (_isReceiving)
                {
                    float rise = Mathf.SmoothStep(0f, 1f, age / 0.73f);
                    float slack = Mathf.SmoothStep(1f, 0f, (age - 0.88f) / 0.83f);
                    Vector3 drift = pilot.Position - _pilotAtExit - _escapeSpeed * age;
                    Vector3 lift = Vector3.up * (5.4f * rise);
                    bag += (drift * 0.83f + lift) * slack;
                }
            }
            else
            {
                float reel = Mathf.SmoothStep(0f, 1f, (age - 0.16f) / WindupTime);
                Vector3 line = Vector3.Lerp(_lineAtExit,
                    new Vector3(0f, -3.2f, -1.9f), reel);
                bag = position + Quaternion.Slerp(Quaternion.identity, attitude, reel) * line;
            }

            Quaternion tilt = Quaternion.Slerp(_previous.Tilt, attitude, 1f - Mathf.Exp(-seconds * 4f));
            _current = new CourierPose(position, attitude, bag, tilt, clock);
            Vector3 delta = position - pilot.Position;
            float margin = Mathf.Max(0f, delta.z) + 115f;
            if (Mathf.Abs(delta.x) > margin || delta.y > margin || delta.z < -83f || age >= 12f)
            {
                Clear();
            }
        }

        private void Salute(in GliderSweep pilot, float seconds, float clock)
        {
            float t = _departureAge / SaluteTime;
            float ease = Mathf.SmoothStep(0f, 1f, t);
            Vector3 gap = _escapeStart + _lineAtExit - _pilotAtExit;
            Vector3 offer = new Vector3(2.85f * _side, 4.12f, 10.1f);
            Vector3 drift = pilot.Position - _pilotAtExit + ease * (offer - gap);
            Vector3 next = _escapeStart + drift;
            next.y = _course.LimitHeight(next.z, next.y, CruiseHeadroom);
            Vector3 target = (next - _previous.Position) / Mathf.Max(0.001f, seconds);
            _escapeSpeed = Vector3.Lerp(_escapeSpeed, target, 1f - Mathf.Exp(-seconds * 7.5f));
            _escortOffset = next - _escapeStart;
            float rock = Mathf.Sin(2f * Mathf.PI * t) * 28f;
            Quaternion attitude = ReadAttitude(_escapeSpeed, seconds, rock);
            Quaternion tilt = Quaternion.Slerp(_previous.Tilt, Quaternion.identity, 1f - Mathf.Exp(-seconds * 6f));
            _current = new CourierPose(next, attitude, next + _lineAtExit, tilt, clock);
        }
    }
}
