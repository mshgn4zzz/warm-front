using System;
using UnityEngine;
using WarmFront.Domain.Endless;
using Object = UnityEngine.Object;

namespace WarmFront.EndlessWorld
{
    public class PostalTraffic : IDisposable
    {
        private readonly PostalLane _course = new PostalLane();
        private readonly Mesh _pennantMesh = LandscapeGeometry.CreateRecordPennant();
        private readonly Transform _pennant;
        private readonly MailDrop _mail;
        private readonly CourierFlight _courier;
        private readonly PostalStation _station;
        private LandscapeLayout _layout;
        private int _record;
        private int _leg;
        private float _previousTime;
        private float _time;

        public PostalTraffic(Transform parent, Material material)
        {
            _pennant = AirspaceModel.Place(parent, _pennantMesh, material);
            _mail = new MailDrop(parent, material);
            _courier = new CourierFlight(parent, material, _course);
            _station = new PostalStation(parent, material);
        }

        public void Begin(LandscapeLayout layout, int record)
        {
            _layout = layout;
            _record = record;
            _pennant.gameObject.SetActive(false);
            if (record > 0)
            {
                Vector3 point = layout.GetRoute(record);
                float approach = layout.GetRoute(Mathf.Max(0f, record - 115f)).x;
                float side = Mathf.Sign(point.x - approach);
                point.x += side * 25f;
                point.y = Mathf.Max(point.y + 13f, layout.GetHeight(point.x, record) + 21f);
                _pennant.position = point;
                _pennant.localScale = new Vector3(side, 1f, 1f);
            }

            _courier.Clear();
            _station.Hide();
            _mail.Cargo.Clear();
            _time = 0f;
            _previousTime = 0f;
            SetLeg(0);
        }

        public bool TryReadTarget(bool isChasing, out Vector3 position)
        {
            if (isChasing)
            {
                position = _courier.ReadTarget();
                return true;
            }

            return _station.TryReadTarget(out position) || _mail.TryReadTarget(out position);
        }

        public float ReadDownwash(Vector3 position)
        {
            return _courier.ReadDownwash(position);
        }

        public bool TryTouch(in GliderSweep pilot)
        {
            return _mail.TryTouch(pilot);
        }

        public CourierContact Advance(int leg, ExpressChase chase, in GliderSweep pilot, float elapsed)
        {
            if (_record > 0)
            {
                float gap = _record - pilot.Position.z;
                bool isVisible = gap < 560f && gap > -17f;
                if (_pennant.gameObject.activeSelf != isVisible)
                {
                    _pennant.gameObject.SetActive(isVisible);
                }
            }

            _previousTime = _time;
            _time = elapsed;
            if (leg != _leg)
            {
                SetLeg(leg);
            }

            Vector3 velocity = (pilot.Position - pilot.Start) / Mathf.Max(_time - _previousTime, 0.001f);
            float speed = Mathf.Clamp(velocity.z, 0f, GlideEnergy.MaximumSpeed);
            CourierContact contact = _courier.Step(chase, pilot, elapsed);
            _mail.Step(_course.Letter, pilot.Position, elapsed, speed, chase);
            if (_station.TryDeliver(_layout, chase, pilot, elapsed))
            {
                _mail.Cargo.Post(_station.Roof + Vector3.up * 12f, speed, elapsed);
                return CourierContact.Ring;
            }

            if (chase.IsLost)
            {
                _mail.Cargo.Drop(Vector3.ClampMagnitude(velocity, GlideEnergy.MaximumSpeed), elapsed);
            }
            else if (contact != CourierContact.None)
            {
                _mail.Cargo.HandOff(speed, elapsed);
            }

            return contact;
        }

        public void Draw(float blend, Pose pilot)
        {
            _courier.Draw(blend);
            _mail.Cargo.Draw(pilot, _courier.ReadTransferPoint(), Mathf.Lerp(_previousTime, _time, blend));
        }

        public void ClearCargo()
        {
            _mail.Cargo.Clear();
        }

        public void Dispose()
        {
            _mail.Dispose();
            _courier.Dispose();
            _station.Dispose();
            Object.Destroy(_pennantMesh);
            Object.Destroy(_pennant.gameObject);
        }

        private void SetLeg(int leg)
        {
            _leg = leg;
            _mail.Clear();
            _course.SetCourse(_layout, leg);
        }
    }
}
