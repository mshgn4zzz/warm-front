using System;
using System.Collections;
using UnityEngine;
using WarmFront.EndlessWorld;
using Random = System.Random;

namespace WarmFront.Editor.QA
{
    public static class LandscapeSurvey
    {
        private const int SamplingSeed = 53846;
        private const int CameraRegressionSeed = 1451149547;
        private const float MainClearance = 9f;
        private const float TokenClearance = 2.4f;
        private const float FoldedClearance = 3.65f;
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
                }

                LandscapeLayout layout = new LandscapeLayout(seed, atlas);
                landscape.Begin(layout);
                CheckTakeoff(landscape, seed);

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

                    CheckDiversions(layout, biome, chunk, seed);
                    tokens += CheckTokens(landscape, biome, chunk, seed);
                    chunks++;
                }

                yield return null;
            }

            Debug.Log($"WARM_FRONT_SURVEY_PASS {runs} runs, {chunks} chunks, {samples} samples, {tokens} tokens.");
        }

        private static void CheckTakeoff(EndlessLandscape landscape, int seed)
        {
            const float Radius = 9.3f;
            for (int z = -26; z <= 145; z += 4)
            {
                Vector3 point = new Vector3(0f, 108f, z);
                if (landscape.TryHit(point, point + Vector3.forward * 4f, Radius, out Vector3 impact))
                {
                    throw new InvalidOperationException($"Obstructed takeoff at {impact} for seed {seed}.");
                }
            }
        }

        private static void CheckDiversions(LandscapeLayout layout, FlightBiome biome, int chunk, int seed)
        {
            if (biome.IsFault)
            {
                Vector3 pass = layout.GetFaultPass(chunk);
                for (int z = -20; z <= 20; z += 2)
                {
                    CheckClearance(pass + Vector3.forward * z, FoldedClearance, seed, "fault");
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
