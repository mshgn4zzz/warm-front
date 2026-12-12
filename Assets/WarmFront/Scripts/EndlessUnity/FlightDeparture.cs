using System;
using UnityEngine;
using WarmFront.EndlessWorld;
using Random = UnityEngine.Random;

namespace WarmFront.Endless.Unity
{
    public class FlightDeparture
    {
        public const string PreviousRegionKey = "warm-front.departure.region";

        private readonly FlightAtlas _atlas;

        public FlightDeparture(FlightAtlas atlas)
        {
            if (atlas == null)
            {
                throw new ArgumentNullException(nameof(atlas));
            }

            _atlas = atlas;
        }

        public LandscapeLayout CreateLayout()
        {
            int previous = PlayerPrefs.GetInt(PreviousRegionKey, -1);
            int first = ChooseFirstRegion(previous);
            int seed = Random.Range(0, int.MaxValue / _atlas.Count) * _atlas.Count + first;
            LandscapeLayout layout = new LandscapeLayout(seed, _atlas);
            PlayerPrefs.SetInt(PreviousRegionKey, first);
            return layout;
        }

        private int ChooseFirstRegion(int previous)
        {
            if (previous < 0 || previous >= _atlas.Count)
            {
                return Random.Range(0, _atlas.Count);
            }

            return (previous + Random.Range(1, _atlas.Count)) % _atlas.Count;
        }
    }
}
