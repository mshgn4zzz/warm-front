using System;
using UnityEngine;
using WarmFront.Domain.Endless;
using Object = UnityEngine.Object;
using Numerics = System.Numerics;

namespace WarmFront.EndlessWorld
{
    public class PostalStation : IDisposable
    {
        private const float TowerLead = 83f;
        private const int DoveCount = 6;

        private readonly Mesh _officeMesh = LandscapeGeometry.CreatePostOffice();
        private readonly Mesh _ringMesh = LandscapeGeometry.CreatePostalRing();
        private readonly Mesh _flagMesh = LandscapeGeometry.CreatePostalFlag();
        private readonly Mesh _beaconMesh = LandscapeGeometry.CreateRingBeacon();
        private readonly Mesh _doveMesh = LandscapeGeometry.CreateGull();
        private readonly Transform[] _doves = new Transform[DoveCount];
        private readonly Transform _tower;
        private readonly Transform _ring;
        private readonly Transform _flag;
        private readonly Transform _beacon;

        private DeliveryRing _zone;
        private float _openedAt;
        private float _arrival;
        private float _side;
        private bool _isOpen;
        private bool _isDelivered;

        public PostalStation(Transform parent, Material material)
        {
            _tower = AirspaceModel.Place(parent, _officeMesh, material);
            _ring = AirspaceModel.Place(parent, _ringMesh, material);
            _flag = AirspaceModel.Place(_tower, _flagMesh, material);
            _beacon = AirspaceModel.Place(_ring, _beaconMesh, material);
            for (int index = 0; index < _doves.Length; index++)
            {
                _doves[index] = AirspaceModel.Place(_tower, _doveMesh, material);
                _doves[index].name = "Post office dove";
            }

            Hide();
        }

        public Vector3 Target => _ring.position;
        public Vector3 Roof => _tower.position;

        public bool TryReadTarget(out Vector3 target)
        {
            target = _ring.position;
            return _isOpen;
        }

        public void Hide()
        {
            _isDelivered = false;
            _isOpen = false;
            _tower.gameObject.SetActive(false);
            _ring.gameObject.SetActive(false);
        }

        public bool TryDeliver(LandscapeLayout layout, ExpressChase chase, in GliderSweep pilot, float time)
        {
            if (chase.IsDiverted && _tower.gameObject.activeSelf == false &&
                chase.RingDistance - pilot.Position.z <= DeliveryRing.RevealDistance)
            {
                Open(layout, chase.RingDistance, time);
            }

            if (_tower.gameObject.activeSelf == false)
            {
                return false;
            }

            float gap = Target.z - pilot.Position.z;
            if (gap < -160f)
            {
                Hide();
                return false;
            }

            bool isContact = false;
            if (_isOpen)
            {
                if (chase.IsDiverted == false)
                {
                    _isOpen = false;
                }
                else if (_zone.IsCrossed(ToPoint(pilot.Start), ToPoint(pilot.Position)))
                {
                    _isOpen = false;
                    _isDelivered = true;
                    _arrival = time;
                    _flag.gameObject.SetActive(true);
                    foreach (Transform dove in _doves)
                    {
                        dove.gameObject.SetActive(true);
                    }

                    isContact = true;
                }
            }

            Draw(time, gap);
            return isContact;
        }

        public void Dispose()
        {
            Object.Destroy(_tower.gameObject);
            Object.Destroy(_ring.gameObject);
            Object.Destroy(_officeMesh);
            Object.Destroy(_ringMesh);
            Object.Destroy(_flagMesh);
            Object.Destroy(_beaconMesh);
            Object.Destroy(_doveMesh);
        }

        private static Numerics.Vector3 ToPoint(Vector3 point)
        {
            return new Numerics.Vector3(point.x, point.y, point.z);
        }

        private static Vector3 FindOffice(LandscapeLayout layout, Vector3 ring, float side)
        {
            float z = ring.z + TowerLead;
            Vector3 lane = layout.GetRoute(z);
            Vector3 point = lane + new Vector3(side * 39f, -21f, 0f);
            point.y = Mathf.Max(point.y, layout.GetHeight(point.x, z) + 32f);
            return point;
        }

        private void Open(LandscapeLayout layout, float distance, float time)
        {
            _isOpen = true;
            _isDelivered = false;
            _openedAt = time;
            Vector3 lane = layout.GetRoute(distance);
            float offset = layout.Sample(LandscapeLayout.GetChunk(distance), 3182) - 0.5f;
            Vector3 aim = lane + new Vector3(offset * 13f, -offset * 9f, 0f);
            if (Physics.CheckSphere(aim, 9.5f, EndlessLandscape.TerrainMask, QueryTriggerInteraction.Ignore))
            {
                aim = lane;
            }

            int chunk = LandscapeLayout.GetChunk(distance);
            float crossing = layout.GetBiome(chunk).Crossing;
            if (crossing != 0f)
            {
                Vector3 deck = layout.GetCrossing(chunk);
                if (Mathf.Abs(deck.z - distance) < 38f)
                {
                    aim.y = deck.y - Mathf.Sign(crossing) * (DeliveryRing.Radius + 11f);
                }
            }

            _ring.position = aim;
            _zone = new DeliveryRing(ToPoint(aim));
            Vector3 left = FindOffice(layout, _ring.position, -1f);
            Vector3 right = FindOffice(layout, _ring.position, 1f);
            Vector3 roof = left;
            if (ReadOcclusion(right, aim) < ReadOcclusion(left, aim))
            {
                roof = right;
            }

            _side = Mathf.Sign(roof.x - aim.x);
            _tower.position = roof;
            _tower.gameObject.SetActive(true);
            _ring.gameObject.SetActive(true);
            _beacon.gameObject.SetActive(true);
            _flag.gameObject.SetActive(false);
            foreach (Transform dove in _doves)
            {
                dove.gameObject.SetActive(false);
            }
        }

        private float ReadOcclusion(Vector3 roof, Vector3 aim)
        {
            float penalty = Mathf.Abs(roof.x - aim.x);
            if (Physics.CheckSphere(roof + Vector3.up * 4f, 14f, EndlessLandscape.TerrainMask,
                QueryTriggerInteraction.Ignore))
            {
                penalty += 120f;
            }

            return penalty + Mathf.Abs(roof.y - aim.y + 21f);
        }

        private void Draw(float time, float gap)
        {
            float age = time - _openedAt;
            float appear = Mathf.SmoothStep(0f, 1f, age / 0.48f);
            _ring.localScale = Vector3.one * appear;
            _tower.localScale = new Vector3(appear, 0.25f + 0.75f * appear, appear);
            float reveal = Mathf.InverseLerp(0f, 105f, gap);
            _beacon.localPosition = Vector3.up * (DeliveryRing.Radius + 1.24f) + Vector3.back * 1.7f;
            _beacon.localRotation = Quaternion.Euler(0f, 9f * Mathf.Sin(age * 2.45f), 0f);
            _beacon.localScale = Vector3.one * (0.66f + 0.36f * reveal);

            if (_isDelivered)
            {
                DrawCelebration(time - _arrival);
            }
        }

        private void DrawCelebration(float age)
        {
            float lift = Mathf.SmoothStep(0f, 1f, age / 0.59f);
            _flag.localPosition = new Vector3(8.7f, 18f + 23.2f * lift, -4f);
            _flag.localScale = new Vector3(lift * 1.18f, 1.18f, 1f);
            for (int index = 0; index < _doves.Length; index++)
            {
                float t = Mathf.Max(0f, age - index * 0.053f);
                float bearing = index * 2.41f;
                float flap = Mathf.Sin(15f * t + index);
                float outward = 6f + t * (13f + index);
                Vector3 p = new Vector3(Mathf.Cos(bearing) * outward - _side * t * 9f,
                    11.5f + t * (14f + index * 2.4f) + flap * 0.72f, -9f + Mathf.Sin(bearing) * outward);
                Transform dove = _doves[index];
                dove.localPosition = p;
                dove.localRotation = Quaternion.Euler(-22f, 90f - bearing * Mathf.Rad2Deg, flap * 24f);
                dove.localScale = Vector3.one * Mathf.Min(1.05f, t * 5.4f);
            }
        }
    }
}
