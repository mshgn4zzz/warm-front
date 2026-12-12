using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public readonly struct ObstacleInset
    {
        private const float MinimumScale = 0.82f;
        private const float HorizontalMargin = 1.35f;
        private const float VerticalMargin = 1.05f;

        private readonly int _first;
        private readonly int _end;

        public ObstacleInset(int first, int end)
        {
            if (first < 0 || first >= end)
            {
                throw new ArgumentOutOfRangeException(nameof(first));
            }

            _first = first;
            _end = end;
        }

        public void Apply(List<Vector3> vertices)
        {
            if (vertices == null)
            {
                throw new ArgumentNullException(nameof(vertices));
            }

            if (_end <= _first || _end > vertices.Count)
            {
                throw new ArgumentException("Obstacle bounds exceed the terrain buffer.", nameof(vertices));
            }

            Bounds bounds = new Bounds(vertices[_first], Vector3.zero);
            for (int i = _first + 1; i < _end; i++)
            {
                bounds.Encapsulate(vertices[i]);
            }

            Vector3 size = bounds.size;
            Vector3 scale = new Vector3(GetScale(size.x, HorizontalMargin), GetScale(size.y, VerticalMargin),
                GetScale(size.z, HorizontalMargin));
            Vector3 center = bounds.center;
            for (int i = _first; i < _end; i++)
            {
                vertices[i] = center + Vector3.Scale(vertices[i] - center, scale);
            }
        }

        private static float GetScale(float size, float margin)
        {
            if (size <= 0f)
            {
                return 1f;
            }

            return Mathf.Max(MinimumScale, 1f - 2f * margin / size);
        }
    }
}
