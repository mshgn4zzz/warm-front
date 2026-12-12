using System;
using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public readonly struct FlightPressure
    {
        public const float OnsetSpeed = 205f / 3.6f;
        public const float FullSpeed = 265f / 3.6f;

        private const float RiseRate = 11f;
        private const float FallRate = 5f;
        private const float BoostPressure = 0.82f;
        private const float MaximumTipBend = 0.145f;
        private const float Cycle = 2f * MathF.PI;

        private readonly float _phase;

        private FlightPressure(float intensity, float phase, Vector2 tipBend)
        {
            Intensity = intensity;
            _phase = phase;
            TipBend = tipBend;
        }

        public float Intensity { get; }
        public Vector2 TipBend { get; }

        public FlightPressure Advance(float speed, float boost, float fold, float seconds)
        {
            float excess = Math.Clamp((speed - OnsetSpeed) / (FullSpeed - OnsetSpeed), 0f, 1f);
            float natural = MathF.Sqrt(excess);
            float powered = BoostPressure * boost;
            float target = natural + powered * (1f - natural);
            float rate = RiseRate;
            if (target < Intensity)
            {
                rate = FallRate;
            }

            float intensity = target + (Intensity - target) * MathF.Exp(-rate * seconds);
            if (intensity < 0.001f && target == 0f)
            {
                return default;
            }

            float phase = (_phase + seconds * (4.6f + intensity * 1.8f) * Cycle) % (Cycle * 10f);
            float span = 1f - fold;
            float amplitude = MaximumTipBend * span * span * intensity;
            float bending = 0.65f * MathF.Sin(phase) + 0.15f * MathF.Sin(phase * 0.4f);
            float torsion = 0.2f * MathF.Sin(phase * 1.7f);
            Vector2 tips = new Vector2(bending + torsion, bending - torsion) * amplitude;
            return new FlightPressure(intensity, phase, tips);
        }
    }
}
