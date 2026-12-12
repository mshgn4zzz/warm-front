using System;
using UnityEngine;
using WarmFront.Domain.Endless;
using WarmFront.EndlessWorld;
using NumericsVector = System.Numerics.Vector3;

namespace WarmFront.Editor.QA
{
    public class FlightPathProbe
    {
        private const float Step = 0.02f;

        private readonly ArcadeFlightDynamics _aircraft = new ArcadeFlightDynamics(default);
        private readonly LandscapeLayout _layout;
        private NumericsVector _velocity = ArcadeFlightDynamics.ReadLaunchVelocity();
        private Vector3 _position;

        private FlightPathProbe(LandscapeLayout layout, Vector3 start)
        {
            _layout = layout;
            _position = start;
        }

        public static void CheckLaunch(EndlessLandscape landscape, LandscapeLayout layout, int seed)
        {
            Vector3 start = Vector3.up * LandscapeLayout.LaunchAltitude;
            FlightPathProbe pilot = new FlightPathProbe(layout, start);
            int coins = 0;
            while (pilot._position.z < LandscapeLayout.FirstAnchor)
            {
                Vector3 previous = pilot._position;
                pilot.Advance(default, 0f);
                coins += landscape.Collect(previous, pilot._position);
            }

            if (coins < 4 || coins >= CoinStreak.Target)
            {
                throw new InvalidOperationException($"Neutral lift captured {coins} launch tokens for seed {seed}.");
            }

            CoinTrail trail = new CoinTrail(layout, 0);
            Vector3 last = trail.ReadPoint(CoinTrail.Count - 1);
            if (last.y - trail.ReadPoint(0).y < 6f || Mathf.Abs(last.y - pilot._position.y) > 5f)
            {
                throw new InvalidOperationException($"The launch trail missed the thermal for seed {seed}.");
            }
        }

        public static void CheckPass(EndlessLandscape landscape, LandscapeLayout layout, int chunk, int seed,
            float boost)
        {
            const float Radius = 6.7f;
            Vector3 pass = layout.GetFaultPass(chunk);
            Vector3 arch = layout.GetRouteAnchor(chunk * LandscapeLayout.AnchorsPerChunk + 1);
            FlightPathProbe pilot = new FlightPathProbe(layout, arch);
            while (pilot._position.z < pass.z + LandscapeLayout.FaultExit)
            {
                Vector3 from = pilot._position;
                Vector3 guide = layout.GetFaultApproach(chunk, from.z + 15f);
                Vector3 error = guide - from;
                GlideInput input = new GlideInput(error.x / 10f, error.y / 9f, false);
                pilot.Advance(input, boost);
                if (landscape.TryHit(from, pilot._position, Radius, out Vector3 impact))
                {
                    throw new InvalidOperationException($"Flight to the mountain gap hit {impact} for seed {seed}.");
                }
            }

            if (Mathf.Abs(pilot._position.x - pass.x) > 3f || Mathf.Abs(pilot._position.y - pass.y) > 4f)
            {
                throw new InvalidOperationException($"Missed the mountain bonus for seed {seed}.");
            }
        }

        private void Advance(GlideInput input, float boost)
        {
            float strength = LandscapeAir.ReadThermalStrength(_layout, _position);
            Vector3 wind = LandscapeAir.ReadWind(_position);
            NumericsVector position = new NumericsVector(_position.x, _position.y, _position.z);
            NumericsVector flow = new NumericsVector(wind.x, wind.y, wind.z);
            ArcadeFlightForces forces = _aircraft.Evaluate(input, position, _velocity, flow,
                LandscapeAir.ReadLift(strength), boost, Step);
            _velocity += (forces.LinearAcceleration + Physics.gravity.y * NumericsVector.UnitY) * Step;
            if (float.IsFinite(_velocity.Z) == false || _velocity.Z < ArcadeFlightDynamics.MinimumSpeed - 0.01f)
            {
                throw new InvalidOperationException("The simulated approach lost forward motion.");
            }

            _position += new Vector3(_velocity.X, _velocity.Y, _velocity.Z) * Step;
        }
    }
}
