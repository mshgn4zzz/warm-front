using System;
using System.Collections;
using UnityEngine;
using WarmFront.Domain.Endless;
using WarmFront.EndlessWorld;
using Random = System.Random;

namespace WarmFront.Editor.QA
{
    public static class LandscapeSurvey
    {
        private const int SamplingSeed = 53846;
        private const int CameraRegressionSeed = 1451149547;
        private const int ForkRegressionSeed = 2044973374;
        private const float MainClearance = 9f;
        private const float TokenClearance = LandscapePickups.PickupRadius;
        private const float PassClearance = 8.5f;
        private const float SampleStep = 3f;

        public static IEnumerator Validate(EndlessLandscape landscape, FlightAtlas atlas, bool isExtended)
        {
            if (landscape == null || atlas == null)
            {
                throw new ArgumentException("The survey needs a live landscape and its flight atlas.");
            }

            int runs = atlas.Count;
            if (isExtended)
            {
                runs = 256;
            }

            int chunks = 0;
            int tokens = 0;
            int samples = 0;
            Random random = new Random(SamplingSeed);
            PostalLane lane = new PostalLane();
            for (int run = 0; run < runs; run++)
            {
                int seed = random.Next();
                if (isExtended == false)
                {
                    seed = run;
                    if (run == CameraRegressionSeed % atlas.Count)
                    {
                        seed = CameraRegressionSeed;
                    }
                    else if (run == ForkRegressionSeed % atlas.Count)
                    {
                        seed = ForkRegressionSeed;
                    }
                }

                LandscapeLayout layout = new LandscapeLayout(seed, atlas);
                landscape.Begin(layout);
                CheckTakeoff(landscape, seed);
                FlightPathProbe.CheckLaunch(landscape, layout, seed);

                for (int chunk = 0; chunk < atlas.Count * LandscapeLayout.ChunksPerRegion; chunk++)
                {
                    float start = chunk * LandscapeLayout.ChunkLength;
                    landscape.Advance(layout.GetRoute(start), 0f);
                    FlightBiome biome = layout.GetBiome(chunk);
                    for (float z = 0f; z < LandscapeLayout.ChunkLength; z += SampleStep)
                    {
                        CheckClearance(layout.GetRoute(start + z), MainClearance, seed, "main path");
                        samples++;
                    }

                    CheckPostalLane(layout, lane, chunk, seed);
                    CheckUpdrafts(landscape, layout, chunk, seed);
                    CheckDiversions(layout, biome, chunk, seed);
                    if (biome.IsFault)
                    {
                        FlightPathProbe.CheckPass(landscape, layout, chunk, seed, 0f);
                        FlightPathProbe.CheckPass(landscape, layout, chunk, seed, 1f);
                    }

                    tokens += CheckTokens(landscape, biome, chunk, seed);
                    chunks++;
                }

                yield return null;
            }

            Debug.Log($"WARM_FRONT_SURVEY_PASS {runs} runs, {chunks} chunks, {samples} samples, {tokens} tokens.");
        }

        private static void CheckPostalLane(LandscapeLayout layout, PostalLane lane, int chunk, int seed)
        {
            float start = chunk * LandscapeLayout.ChunkLength;
            int leg = Mathf.FloorToInt(start / RouteTicket.MailInterval);
            float end = start + LandscapeLayout.ChunkLength;
            if (start == leg * RouteTicket.MailInterval)
            {
                lane.SetCourse(layout, leg);
            }

            if (lane.Letter.z >= start && lane.Letter.z < end)
            {
                CheckClearance(lane.Letter, TokenClearance, seed, "envelope");
            }

            for (float z = Mathf.Max(start, lane.Letter.z); z < end; z += SampleStep)
            {
                CheckClearance(lane.Sample(z), TokenClearance, seed, "mail route");
                Vector3 raised = lane.Sample(z) + new Vector3(0f, CourierFlight.SuspensionHeight,
                    CourierFlight.TowDistance);
                CheckClearance(raised, 3.25f, seed, "biplane");
                CheckClearance(raised - Vector3.right * 6f, 3.25f, seed, "courier port wing");
                CheckClearance(raised + Vector3.right * 6f, 3.25f, seed, "courier starboard wing");
            }
        }

        private static void CheckTakeoff(EndlessLandscape landscape, int seed)
        {
            const float Radius = 9.3f;
            for (int z = -26; z <= 145; z += 4)
            {
                Vector3 point = new Vector3(0f, LandscapeLayout.LaunchAltitude, z);
                if (landscape.TryHit(point, point + Vector3.forward * 4f, Radius, out Vector3 impact))
                {
                    throw new InvalidOperationException($"Obstructed takeoff at {impact} for seed {seed}.");
                }
            }
        }

        private static void CheckUpdrafts(EndlessLandscape landscape, LandscapeLayout layout, int chunk, int seed)
        {
            int first = chunk * LandscapeLayout.AnchorsPerChunk;
            for (int i = first; i < first + LandscapeLayout.AnchorsPerChunk; i++)
            {
                Vector3 center = layout.GetLiftCenter(i);
                Vector3 foot = center;
                foot.y = Mathf.Max(0f, layout.GetHeight(foot.x, foot.z)) + 12f;
                Vector3 outside = center + Vector3.right * (ThermalVolume.RadiusX + 1f);
                if (landscape.ReadThermalStrength(foot) < 0.6f || landscape.ReadThermalStrength(center) < 0.99f ||
                    landscape.ReadThermalStrength(outside) > 0.001f)
                {
                    throw new InvalidOperationException($"Lift no longer matches the vortex at {center}, seed {seed}.");
                }

                CoinTrail trail = new CoinTrail(layout, i);
                Vector3 entry = trail.ReadPoint(0);
                Vector3 exit = trail.ReadPoint(CoinTrail.Count - 1);
                if (Mathf.Abs(exit.y - entry.y) < 5f || Mathf.Abs(exit.y - entry.y) > 0.27f * (exit.z - entry.z))
                {
                    throw new InvalidOperationException($"Unflyable pickup gradient at {entry}, seed {seed}.");
                }
            }
        }

        private static void CheckDiversions(LandscapeLayout layout, FlightBiome biome, int chunk, int seed)
        {
            if (biome.IsFault)
            {
                Vector3 pass = layout.GetFaultPass(chunk);
                float start = pass.z - LandscapeLayout.FaultLead;
                float end = pass.z + LandscapeLayout.FaultExit + 12f;
                for (float z = start; z <= end; z += 2f)
                {
                    CheckClearance(layout.GetFaultApproach(chunk, z), PassClearance, seed, "fault approach");
                }
            }

            if (biome.Crossing != 0f)
            {
                for (int z = -56; z <= 56; z += 2)
                {
                    CheckClearance(layout.GetBonusPoint(chunk, z), 2f, seed, "crossing");
                }
            }
        }

        private static int CheckTokens(EndlessLandscape landscape, FlightBiome biome, int chunk, int seed)
        {
            string name = "Airspace " + chunk + " " + biome.Name;
            Transform airspace = null;
            foreach (Transform child in landscape.transform)
            {
                if (child.gameObject.activeSelf && child.name == name)
                {
                    airspace = child;
                    break;
                }
            }

            if (airspace == null)
            {
                throw new InvalidOperationException("Missing streamed chunk " + name);
            }

            int tokens = 0;
            foreach (Transform child in airspace)
            {
                if (child.name == "Flight token")
                {
                    CheckClearance(child.position, TokenClearance, seed, "token");
                    tokens++;
                }
            }

            if (tokens == 0)
            {
                throw new InvalidOperationException("No pickups in " + name);
            }

            return tokens;
        }

        private static void CheckClearance(Vector3 point, float radius, int seed, string feature)
        {
            if (Physics.CheckSphere(point, radius, EndlessLandscape.TerrainMask, QueryTriggerInteraction.Ignore))
            {
                throw new InvalidOperationException($"Obstructed {feature} at {point} for seed {seed}.");
            }
        }
    }
}
