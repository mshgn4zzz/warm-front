using System;
using UnityEngine;
using WarmFront.Application;
using WarmFront.Domain;

namespace WarmFront.Infrastructure
{
    public class CourseDefinition : MonoBehaviour
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private Vector3 _spawn;
        [SerializeField] private GateDefinition[] _gates;
        [SerializeField] private LiftDefinition[] _lifts;
        [SerializeField] private float _halfWidth = 105f;
        [SerializeField] private float _floor = -8f;
        [SerializeField] private float _ceiling = 145f;

        public string Id => _id;
        public string DisplayName => _displayName;
        public Vector3 Spawn => _spawn;
        public int GateCount => _gates.Length;
        public int LiftCount => _lifts.Length;

        public void Configure(string id, string displayName, Vector3 spawn, GateDefinition[] gates,
            LiftDefinition[] lifts, float halfWidth = 105f, float floor = -8f, float ceiling = 145f)
        {
            _id = id;
            _displayName = displayName;
            _spawn = spawn;
            _gates = gates;
            _lifts = lifts;
            _halfWidth = halfWidth;
            _floor = floor;
            _ceiling = ceiling;
        }

        public GateDefinition GetGate(int index)
        {
            return _gates[index];
        }

        public LiftDefinition GetLift(int index)
        {
            return _lifts[index];
        }

        public CourseRoute CreateRoute()
        {
            if (_gates == null || _lifts == null)
            {
                throw new InvalidOperationException($"Course {name} has not been configured.");
            }

            RouteGate[] gates = new RouteGate[_gates.Length];
            for (int index = 0; index < gates.Length; index++)
            {
                gates[index] = _gates[index].CreateGate();
            }

            ThermalVolume[] thermals = new ThermalVolume[_lifts.Length];
            for (int index = 0; index < thermals.Length; index++)
            {
                thermals[index] = _lifts[index].CreateVolume();
            }

            System.Numerics.Vector3 spawn = new(_spawn.x, _spawn.y, _spawn.z);
            return new CourseRoute(_id, _displayName, spawn, gates, thermals, _halfWidth, _floor, _ceiling);
        }
    }
}
