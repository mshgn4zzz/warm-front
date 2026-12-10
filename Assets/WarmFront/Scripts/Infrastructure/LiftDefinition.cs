using System;
using UnityEngine;
using WarmFront.Domain;

namespace WarmFront.Infrastructure
{
    [Serializable]
    public struct LiftDefinition
    {
        [SerializeField] private Vector3 _center;
        [SerializeField] private Vector3 _halfExtents;
        [SerializeField] private float _liftStrength;

        public LiftDefinition(Vector3 center, Vector3 halfExtents, float strength = 1f)
        {
            _center = center;
            _halfExtents = halfExtents;
            _liftStrength = strength;
        }

        public Vector3 Center => _center;
        public Vector3 HalfExtents => _halfExtents;
        public float Strength => _liftStrength;

        public ThermalVolume CreateVolume()
        {
            System.Numerics.Vector3 position = new(_center.x, _center.y, _center.z);
            System.Numerics.Vector3 extents = new(_halfExtents.x, _halfExtents.y, _halfExtents.z);
            return new ThermalVolume(position, extents, _liftStrength);
        }
    }
}
