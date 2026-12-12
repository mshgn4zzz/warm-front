using System;
using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class RouteSamples
    {
        private const int Capacity = 32;

        private readonly int[] _keys = new int[Capacity];
        private readonly Vector3[] _points = new Vector3[Capacity];

        public RouteSamples()
        {
            Array.Fill(_keys, int.MinValue);
        }

        public bool TryRead(int anchor, out Vector3 sample)
        {
            int index = anchor & (Capacity - 1);
            sample = _points[index];
            return _keys[index] == anchor;
        }

        public void Store(int anchor, Vector3 sample)
        {
            int index = anchor & (Capacity - 1);
            _keys[index] = anchor;
            _points[index] = sample;
        }
    }
}
