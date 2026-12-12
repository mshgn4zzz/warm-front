using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class FlightAtlas
    {
        private readonly FlightBiome[] _regions;

        public FlightAtlas(params FlightBiome[] regions)
        {
            if (regions == null || regions.Length < 3)
            {
                throw new ArgumentException("The route needs at least three biomes.", nameof(regions));
            }

            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            foreach (FlightBiome region in regions)
            {
                if (region == null || names.Add(region.Name) == false)
                {
                    throw new ArgumentException("Every biome needs a distinct name.", nameof(regions));
                }
            }

            _regions = (FlightBiome[])regions.Clone();
        }

        public int Count => _regions.Length;

        public static FlightAtlas CreateDefault()
        {
            return new FlightAtlas(
                new FlightBiome("Mountains", 109f, 32f, GroundProfiles.ReadCanyon, GroundProfiles.ShadeCanyon,
                    LandscapeGeometry.AddCanyonScenery, isFault: true,
                    thermalTint: new Color32(255, 164, 67, 255)),
                new FlightBiome("Fields", 87f, 39f, GroundProfiles.ReadFields, GroundProfiles.ShadeFields,
                    LandscapeGeometry.AddFieldScenery, windInterval: 1,
                    thermalTint: new Color32(255, 222, 91, 255)),
                new FlightBiome("Ocean", 100f, 43f, GroundProfiles.ReadSea, GroundProfiles.ShadeSeabed,
                    LandscapeGeometry.AddOceanScenery, windInterval: 2, atmosphere: LandscapeGeometry.AddCoastalLight),
                new FlightBiome("Glacier", 122f, 27f, GroundProfiles.ReadGlacier, GroundProfiles.ShadeIce,
                    LandscapeGeometry.AddGlacierScenery, atmosphere: LandscapeGeometry.AddSnowFlurries,
                    thermalTint: new Color32(159, 232, 255, 255)),
                new FlightBiome("Mesa", 104f, 32f, GroundProfiles.ReadMesa, GroundProfiles.ShadeSand,
                    LandscapeGeometry.AddMesaScenery, crossing: 21f, bypass: 16f,
                    thermalTint: new Color32(255, 149, 83, 255)),
                new FlightBiome("Harbor", 89f, 26f, GroundProfiles.ReadSea, GroundProfiles.ShadeSeabed,
                    LandscapeGeometry.AddHarborScenery, crossing: -24f, bypass: -20f),
                new FlightBiome("Blossom", 94f, 26f, GroundProfiles.ReadRiver, GroundProfiles.ShadeRiver,
                    LandscapeGeometry.AddRiverScenery, atmosphere: LandscapeGeometry.AddPetals,
                    thermalTint: new Color32(255, 146, 185, 255)),
                new FlightBiome("Caldera", 111f, 34f, GroundProfiles.ReadSea, GroundProfiles.ShadeSeabed,
                    LandscapeGeometry.AddCalderaScenery, atmosphere: LandscapeGeometry.AddVolcanicPlume,
                    thermalTint: new Color32(255, 115, 59, 255)));
        }

        public FlightBiome Read(int index)
        {
            return _regions[index];
        }
    }
}
