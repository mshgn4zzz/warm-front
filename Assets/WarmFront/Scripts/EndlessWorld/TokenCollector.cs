using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class TokenCollector
    {
        private const int Capacity = 5;

        private readonly TokenCatch[] _catches = new TokenCatch[Capacity];
        private float _elapsed;
        private int _next;

        public TokenCollector(Transform parent, LandscapeAssets assets)
        {
            for (int index = 0; index < _catches.Length; index++)
            {
                _catches[index] = new TokenCatch(parent, assets.Glint, assets.Gold);
            }
        }

        public void Clear()
        {
            foreach (TokenCatch flash in _catches)
            {
                flash.Clear();
            }

            _next = 0;
        }

        public void Take(Transform token, Vector3 pilot)
        {
            _catches[_next].Play(token, pilot, _elapsed);
            _next = (_next + 1) % _catches.Length;
        }

        public void Advance(Vector3 position, float elapsed)
        {
            _elapsed = elapsed;
            foreach (TokenCatch flash in _catches)
            {
                flash.Advance(position, elapsed);
            }
        }
    }
}
