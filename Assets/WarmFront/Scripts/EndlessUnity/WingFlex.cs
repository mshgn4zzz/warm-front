using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WarmFront.Endless.Unity
{
    public class WingFlex : IDisposable
    {
        private readonly Dictionary<Material, Material> _finishes = new Dictionary<Material, Material>();
        private readonly int _bendId = Shader.PropertyToID("_WingBend");
        private readonly Vector2 _curvature;
        private Vector2 _previous;

        public WingFlex(WingMounts wing, float portLength, float starboardLength)
        {
            if (wing == null || portLength <= 0f || starboardLength <= 0f)
            {
                throw new ArgumentException("Wing flex needs two nonzero half spans.");
            }

            _curvature = new Vector2(1f / (portLength * portLength), 1f / (starboardLength * starboardLength));
            foreach (MeshRenderer panel in wing.GetComponentsInChildren<MeshRenderer>())
            {
                panel.sharedMaterial = GetFinish(panel.sharedMaterial);
                Bounds bounds = panel.localBounds;
                bounds.Expand(new Vector3(0f, 0.4f, 0f));
                panel.localBounds = bounds;
            }
        }

        public Material GetFinish(Material source)
        {
            if (_finishes.TryGetValue(source, out Material finish) == false)
            {
                finish = new Material(source);
                _finishes.Add(source, finish);
            }

            return finish;
        }

        public void SetBend(Vector2 bend)
        {
            if (bend == _previous)
            {
                return;
            }

            _previous = bend;
            Vector4 curve = new Vector4(bend.x * _curvature.x, bend.y * _curvature.y, 0f, 0f);
            foreach (Material finish in _finishes.Values)
            {
                finish.SetVector(_bendId, curve);
            }
        }

        public void Dispose()
        {
            foreach (Material finish in _finishes.Values)
            {
                Object.Destroy(finish);
            }

            _finishes.Clear();
        }
    }
}
