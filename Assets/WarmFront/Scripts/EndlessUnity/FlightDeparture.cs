using System;
using UnityEngine;
using WarmFront.EndlessWorld;
using WarmFront.Domain.Endless;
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

        public RouteTicket Route { get; private set; }

        public LandscapeLayout CreateLayout(RouteTicket ticket = default)
        {
            if (ticket.IsAssigned == false)
            {
                int previous = PlayerPrefs.GetInt(PreviousRegionKey, -1);
                int first = ChooseFirstRegion(previous);
                int seed = Random.Range(0, int.MaxValue / _atlas.Count) * _atlas.Count + first;
                ticket = new RouteTicket(seed);
            }

            Route = ticket;
            PlayerPrefs.SetInt(PreviousRegionKey, ticket.Seed % _atlas.Count);
            return new LandscapeLayout(ticket.Seed, _atlas);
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
