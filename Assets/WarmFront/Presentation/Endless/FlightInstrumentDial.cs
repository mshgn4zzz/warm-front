using System;
using UnityEngine;

namespace WarmFront.Presentation.Endless
{
    public class FlightInstrumentDial
    {
        private const float Sweep = 240f;
        private const float NeedleTolerance = 0.1f;

        private readonly RectTransform _needle;
        private readonly float _maximum;
        private float _angle = float.NaN;

        public FlightInstrumentDial(RectTransform needle, float maximum)
        {
            if (needle == null)
            {
                throw new ArgumentNullException(nameof(needle));
            }

            if (maximum <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum));
            }

            _needle = needle;
            _maximum = maximum;
        }

        public void Render(float value)
        {
            float angle = Sweep * (0.5f - Mathf.InverseLerp(0f, _maximum, value));
            if (Mathf.Abs(_angle - angle) < NeedleTolerance)
            {
                return;
            }

            _angle = angle;
            _needle.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
