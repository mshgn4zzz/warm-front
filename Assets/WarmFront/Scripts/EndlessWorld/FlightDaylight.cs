using System;
using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class FlightDaylight : IDisposable
    {
        public const float Period = 96f;

        private readonly int _orbitId = Shader.PropertyToID("_WFOrbit");
        private readonly int _horizonId = Shader.PropertyToID("_WFHorizon");
        private readonly Light _sun;
        private readonly Color _initialFog;
        private readonly Quaternion _initialRotation;
        private readonly Color _initialLight;
        private readonly float _initialIntensity;
        private float _start;

        public FlightDaylight(Light sun)
        {
            if (sun == null || sun.type != LightType.Directional)
            {
                throw new ArgumentException("Flight lighting requires a directional sun.", nameof(sun));
            }

            _sun = sun;
            _initialFog = RenderSettings.fogColor;
            _initialLight = sun.color;
            _initialRotation = sun.transform.rotation;
            _initialIntensity = sun.intensity;
        }

        public static float ReadStartPhase(LandscapeLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            return layout.Sample(0, 1127);
        }

        public void Begin(LandscapeLayout layout)
        {
            _start = ReadStartPhase(layout) * Period;
        }

        public void Advance(float elapsed)
        {
            float angle = (_start + elapsed) * (2f * Mathf.PI / Period);
            float altitude = Mathf.Sin(angle);
            float heading = Mathf.Cos(angle);
            float day = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.41f, 0.35f, altitude));
            float warmth = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.01f, 0.55f, Mathf.Abs(altitude)));
            Color horizon = Color.Lerp(new Color(0.26f, 0.41f, 0.76f), new Color(0.69f, 0.92f, 0.94f), day);
            horizon = Color.Lerp(horizon, new Color(1.34f, 0.53f, 0.22f), warmth);
            Shader.SetGlobalVector(_orbitId, new Vector4(heading, altitude, day, warmth));
            Shader.SetGlobalVector(_horizonId, new Vector4(horizon.r, horizon.g, horizon.b, elapsed));

            RenderSettings.fogColor = horizon.gamma;
            Color key = Color.Lerp(new Color(0.69f, 0.83f, 1f), new Color(1f, 0.97f, 0.86f), day);
            _sun.color = Color.Lerp(key, new Color(1f, 0.76f, 0.48f), warmth);
            _sun.intensity = Mathf.Lerp(0.92f, 1.22f, day);
            _sun.transform.rotation = Quaternion.Euler(32f + 24f * Mathf.Abs(altitude), 37f * heading, 0f);
        }

        public void Dispose()
        {
            Shader.SetGlobalVector(_orbitId, Vector4.zero);
            Shader.SetGlobalVector(_horizonId, Vector4.zero);
            if (_sun != null && _sun == RenderSettings.sun)
            {
                _sun.transform.rotation = _initialRotation;
                _sun.color = _initialLight;
                _sun.intensity = _initialIntensity;
                RenderSettings.fogColor = _initialFog;
            }
        }
    }
}
