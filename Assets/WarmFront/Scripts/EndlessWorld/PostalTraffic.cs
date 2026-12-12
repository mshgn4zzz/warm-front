using System;
using UnityEngine;
using WarmFront.Domain.Endless;
using Object = UnityEngine.Object;

namespace WarmFront.EndlessWorld
{
    public class PostalTraffic : IDisposable
    {
        public const float CollectionRadius = 11.5f;
        public const float CruisingClearance = 12.5f;

        private const float ViewDistance = 310f;
        private const float FlybyDuration = 1.18f;
        private const float ArrivalTime = 0.48f;

        private readonly PostalLane _course = new PostalLane();
        private readonly Mesh _pennantMesh = LandscapeGeometry.CreateRecordPennant();
        private readonly Mesh _letterMesh = LandscapeGeometry.CreateLetter();
        private readonly Mesh _courierMesh = LandscapeGeometry.CreateCourier();
        private readonly Mesh _propellerMesh = LandscapeGeometry.CreatePropeller();
        private readonly Transform _pennant;
        private readonly Transform _letter;
        private readonly Transform _courier;
        private readonly Transform _propeller;
        private LandscapeLayout _layout;
        private Vector3 _departure;
        private Quaternion _attitude;
        private float _departureScale;
        private int _record;
        private int _leg;
        private float _launchedAt;
        private float _caughtAt;
        private bool _isCollected;

        public PostalTraffic(Transform parent, Material material)
        {
            _pennant = AirspaceModel.Place(parent, _pennantMesh, material);
            _letter = AirspaceModel.Place(parent, _letterMesh, material);
            _courier = AirspaceModel.Place(parent, _courierMesh, material);
            _propeller = AirspaceModel.Place(_courier, _propellerMesh, material);
            _propeller.localPosition = Vector3.forward * 3.24f;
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

            _letter.gameObject.SetActive(false);
            _courier.gameObject.SetActive(false);
            _caughtAt = -FlybyDuration;
            SetLeg(0);
        }

        public bool TryReadTarget(bool isChasing, out Vector3 position)
        {
            position = default;
            if (isChasing && _courier.gameObject.activeSelf)
            {
                position = _courier.position;
                return true;
            }

            if (_isCollected == false && _letter.gameObject.activeSelf)
            {
                position = _letter.position;
                return true;
            }

            return false;
        }

        public bool TryTouch(Vector3 from, Vector3 to)
        {
            if (_isCollected || _letter.gameObject.activeSelf == false)
            {
                return false;
            }

            Vector3 travel = to - from;
            Vector3 offset = _letter.position - from;
            float closest = Mathf.Clamp01(Vector3.Dot(offset, travel) / Mathf.Max(0.0001f, travel.sqrMagnitude));
            return (offset - travel * closest).sqrMagnitude <= CollectionRadius * CollectionRadius;
        }

        public float Advance(int leg, ExpressChase chase, Vector3 player, float elapsed)
        {
            if (_record > 0)
            {
                float gap = _record - player.z;
                bool isVisible = gap < 560f && gap > -17f;
                if (_pennant.gameObject.activeSelf != isVisible)
                {
                    _pennant.gameObject.SetActive(isVisible);
                }
            }

            if (leg != _leg)
            {
                SetLeg(leg);
            }

            if (chase.IsActive)
            {
                if (_isCollected == false)
                {
                    _isCollected = true;
                    _launchedAt = elapsed;
                    _letter.gameObject.SetActive(false);
                    _courier.gameObject.SetActive(true);
                }

                return Fly(chase.Position, player, elapsed);
            }

            if (_isCollected == false)
            {
                ShowLetter(player.z, elapsed);
            }

            if (_courier.gameObject.activeSelf)
            {
                Leave(elapsed);
            }

            return float.PositiveInfinity;
        }

        public void Dispose()
        {
            Object.Destroy(_pennantMesh);
            Object.Destroy(_letterMesh);
            Object.Destroy(_courierMesh);
            Object.Destroy(_propellerMesh);
        }

        private void SetLeg(int leg)
        {
            _leg = leg;
            _isCollected = false;
            _course.SetCourse(_layout, leg);
        }

        private void ShowLetter(float playerZ, float elapsed)
        {
            float gap = _course.Letter.z - playerZ;
            bool isVisible = gap < ViewDistance && gap > -8f;
            if (_letter.gameObject.activeSelf != isVisible)
            {
                _letter.gameObject.SetActive(isVisible);
            }

            if (isVisible == false)
            {
                return;
            }

            Vector3 point = _course.Letter + Vector3.up * (1.3f * Mathf.Sin(elapsed * 1.9f));
            Quaternion pose = Quaternion.Euler(0f, 12f * Mathf.Sin(elapsed), Mathf.Sin(elapsed * 2.8f) * 5f);
            float near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-8f, 35f, gap));
            float far = Mathf.InverseLerp(ViewDistance, ViewDistance - 40f, gap);
            _letter.SetPositionAndRotation(point, pose);
            _letter.localScale = Vector3.one * (far * near);
        }

        private float Fly(float z, Vector3 player, float elapsed)
        {
            float gap = z - player.z;
            float clearance = Mathf.SmoothStep(0f, CruisingClearance, Mathf.InverseLerp(13f, 45f, gap));
            Vector3 point = _course.Sample(z, clearance);
            Vector3 velocity = _course.Sample(z + 9f, clearance) - _course.Sample(z - 9f, clearance);
            float bank = -Mathf.Clamp(velocity.x * 2.2f, -23f, 23f);
            Quaternion heading = Quaternion.LookRotation(velocity) * Quaternion.Euler(0f, 0f, bank);
            float progress = Mathf.Clamp01((elapsed - _launchedAt) / ArrivalTime);
            float lead = 1f - progress;
            point.y += 5.5f * lead * lead + 1.25f * Mathf.Sin(elapsed * 2f);
            _courier.SetPositionAndRotation(point, heading);
            float scale = Mathf.SmoothStep(0.61f, 1f, Mathf.InverseLerp(6f, 51f, gap));
            _courier.localScale = Vector3.one * (scale * Mathf.SmoothStep(0.05f, 1f, progress));
            _propeller.localRotation = Quaternion.Euler(0f, 0f, elapsed * 1010f);
            _caughtAt = elapsed;
            _departure = point;
            _attitude = heading;
            _departureScale = _courier.localScale.x;
            Vector3 offset = point - player;
            return offset.x * offset.x + offset.y * offset.y;
        }

        private void Leave(float elapsed)
        {
            float progress = Mathf.Clamp01((elapsed - _caughtAt) / FlybyDuration);
            if (progress >= 1f)
            {
                _courier.gameObject.SetActive(false);
                return;
            }

            float arc = progress * progress;
            Vector3 offset = new Vector3(39f * arc, 43f * arc, 96f * progress);
            Quaternion pose = _attitude * Quaternion.Euler(-46f * progress, progress * 45f, -61f * progress);
            _courier.SetPositionAndRotation(_departure + offset, pose);
            _propeller.localRotation = Quaternion.Euler(0f, 0f, elapsed * 1010f);
            _courier.localScale = Vector3.one * (_departureScale * (1f - Mathf.SmoothStep(0f, 1f, arc)));
        }
    }
}
