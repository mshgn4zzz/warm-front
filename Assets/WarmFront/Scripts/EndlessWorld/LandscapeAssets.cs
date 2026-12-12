using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WarmFront.EndlessWorld
{
    public class LandscapeAssets : IDisposable
    {
        private readonly Material _fallback;

        public LandscapeAssets(Material terrain, Sprite cloud, Material cloudInk, Material flow)
        {
            Gold = Resources.Load<Material>("WarmFrontFlightGold");
            if (Gold == null)
            {
                throw new InvalidOperationException("The flight token material is missing.");
            }

            Weather = Resources.Load<Material>("WarmFrontFlightWeather");
            if (Weather == null)
            {
                throw new InvalidOperationException("The airborne particle material is missing.");
            }

            if (flow == null)
            {
                flow = Resources.Load<Material>("WarmFrontThermalFlow");
            }

            if (flow == null)
            {
                throw new ArgumentException("The thermal flow material is missing.", nameof(flow));
            }

            if (terrain == null)
            {
                Shader shader = Shader.Find("WarmFront/Endless Landscape");
                if (shader == null)
                {
                    throw new ArgumentException("The landscape shader is missing.", nameof(terrain));
                }

                _fallback = new Material(shader);
                _fallback.name = "Endless Landscape Runtime";
                terrain = _fallback;
            }

            Terrain = terrain;
            Cloud = cloud;
            CloudInk = cloudInk;
            Thermals = new ThermalFlow(flow);
            Token = FlightTokenMesh.Create();
            Glint = FlightTokenMesh.CreateGleam();
            Rotor = LandscapeGeometry.CreateRotor();
            Ocean = LandscapeGeometry.CreateOcean();
        }

        public Material Gold { get; }
        public Material Terrain { get; }
        public Material Weather { get; }
        public Sprite Cloud { get; }
        public Material CloudInk { get; }
        public ThermalFlow Thermals { get; }
        public Mesh Token { get; }
        public Mesh Glint { get; }
        public Mesh Rotor { get; }
        public Mesh Ocean { get; }
        public LandscapeMesh Draft { get; } = new LandscapeMesh();
        public WeatherMesh Particles { get; } = new WeatherMesh();

        public void Dispose()
        {
            Thermals.Dispose();
            Object.Destroy(Token);
            Object.Destroy(Glint);
            Object.Destroy(Rotor);
            Object.Destroy(Ocean);
            if (_fallback != null)
            {
                Object.Destroy(_fallback);
            }
        }
    }
}
