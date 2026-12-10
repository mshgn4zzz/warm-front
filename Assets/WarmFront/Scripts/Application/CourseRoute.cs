using System;
using System.Numerics;
using WarmFront.Domain;

namespace WarmFront.Application
{
    public class CourseRoute
    {
        private readonly RouteGate[] _gates;
        private readonly ThermalVolume[] _thermals;

        public CourseRoute(string id, string displayName, Vector3 spawn, RouteGate[] gates, ThermalVolume[] thermals,
            float halfWidth, float floor, float ceiling)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("A course must have an identifier and display name.");
            }

            if (gates == null || gates.Length == 0)
            {
                throw new ArgumentException("A course must have at least one gate.", nameof(gates));
            }

            if (thermals == null)
            {
                throw new ArgumentNullException(nameof(thermals));
            }

            if (float.IsFinite(halfWidth) == false || float.IsFinite(floor) == false || float.IsFinite(ceiling) == false
                || halfWidth <= 0f || floor >= ceiling || MathF.Abs(spawn.X) >= halfWidth
                || spawn.Y <= floor || spawn.Y >= ceiling)
            {
                throw new ArgumentOutOfRangeException(nameof(halfWidth), "Invalid flight bounds or launch position.");
            }

            float previousZ = spawn.Z;
            foreach (RouteGate gate in gates)
            {
                if (gate.Center.Z <= previousZ)
                {
                    throw new ArgumentException("Gates must be strictly ordered along the +Z course axis.",
                        nameof(gates));
                }

                previousZ = gate.Center.Z;
            }

            Id = id;
            DisplayName = displayName;
            Spawn = spawn;
            HalfWidth = halfWidth;
            Floor = floor;
            Ceiling = ceiling;
            _gates = (RouteGate[])gates.Clone();
            _thermals = (ThermalVolume[])thermals.Clone();
        }

        public string Id { get; }
        public string DisplayName { get; }
        public Vector3 Spawn { get; }
        public float HalfWidth { get; }
        public float Floor { get; }
        public float Ceiling { get; }
        public int GateCount => _gates.Length;

        public RouteGate GetGate(int index)
        {
            return _gates[index];
        }

        public float SampleLift(Vector3 position)
        {
            float lift = 0f;
            foreach (ThermalVolume thermal in _thermals)
            {
                lift = MathF.Max(lift, thermal.Sample(position));
            }

            return lift;
        }

        public bool Contains(Vector3 position)
        {
            return MathF.Abs(position.X) <= HalfWidth && position.Y >= Floor && position.Y <= Ceiling;
        }
    }
}
