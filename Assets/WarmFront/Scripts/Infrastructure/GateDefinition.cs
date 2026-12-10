using System;
using UnityEngine;
using WarmFront.Domain;

namespace WarmFront.Infrastructure
{
    [Serializable]
    public struct GateDefinition
    {
        [SerializeField] private Vector3 _center;
        [SerializeField] private float _halfWidth;
        [SerializeField] private float _halfHeight;

        public GateDefinition(Vector3 center, float halfWidth, float halfHeight)
        {
            _center = center;
            _halfWidth = halfWidth;
            _halfHeight = halfHeight;
        }

        public Vector3 Center => _center;
        public float HalfWidth => _halfWidth;
        public float HalfHeight => _halfHeight;

        public RouteGate CreateGate()
        {
            return new RouteGate(new System.Numerics.Vector3(_center.x, _center.y, _center.z), _halfWidth, _halfHeight);
        }
    }
}
