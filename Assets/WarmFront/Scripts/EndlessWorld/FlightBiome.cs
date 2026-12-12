using System;
using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class FlightBiome
    {
        private readonly Func<float, float, float, float> _elevation;
        private readonly Func<float, float, float, Color> _color;
        private readonly Action<LandscapeGeometry, LandscapeMesh> _landmarks;
        private readonly Action<LandscapeGeometry, LandscapeMesh, WeatherMesh> _atmosphere;
        private readonly int _windInterval;

        public FlightBiome(string name, float altitude, float amplitude,
            Func<float, float, float, float> elevation, Func<float, float, float, Color> color,
            Action<LandscapeGeometry, LandscapeMesh> landmarks, int windInterval = 0, bool isFault = false,
            float crossing = 0f, float bypass = 0f,
            Action<LandscapeGeometry, LandscapeMesh, WeatherMesh> atmosphere = null, Color32 thermalTint = default)
        {
            if (string.IsNullOrWhiteSpace(name) || elevation == null || color == null || landmarks == null)
            {
                throw new ArgumentException("Biomes require a name, terrain, palette and landmarks.");
            }

            if (altitude <= amplitude || amplitude < 0f || windInterval < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(altitude), "Invalid route or turbine spacing.");
            }

            if (crossing * bypass < 0f || (crossing == 0f) != (bypass == 0f))
            {
                throw new ArgumentException("The secondary trail must run on the far side of the crossing.");
            }

            Name = name;
            Altitude = altitude;
            Amplitude = amplitude;
            IsFault = isFault;
            Crossing = crossing;
            Bypass = bypass;
            _elevation = elevation;
            _color = color;
            _landmarks = landmarks;
            _atmosphere = atmosphere;
            ThermalTint = thermalTint;
            if (thermalTint.a == 0)
            {
                ThermalTint = new Color32(45, 237, 232, 255);
            }

            _windInterval = windInterval;
        }

        public string Name { get; }
        public float Altitude { get; }
        public float Amplitude { get; }
        public bool IsFault { get; }
        public float Crossing { get; }
        public float Bypass { get; }
        public Color32 ThermalTint { get; }

        public bool HasWindFarm(int chunk)
        {
            return _windInterval > 0 && (chunk + 1) % _windInterval == 0;
        }

        public float ReadElevation(float clearance, float broad, float detail)
        {
            return _elevation(clearance, broad, detail);
        }

        public Color ReadColor(float height, float sample, float patch)
        {
            return _color(height, sample, patch);
        }

        public void Populate(LandscapeGeometry geometry, LandscapeMesh terrain)
        {
            _landmarks(geometry, terrain);
        }

        public void PopulateSky(LandscapeGeometry geometry, LandscapeMesh sky, WeatherMesh particles)
        {
            _atmosphere?.Invoke(geometry, sky, particles);
        }
    }
}
