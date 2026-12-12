using System;

namespace WarmFront.Domain.Endless
{
    public readonly struct GlideEnergy
    {
        public const float MinimumSpeed = 15f;
        public const float LowSpeed = 23f;
        public const float MaximumSpeed = 76f;
        public const float AmbientLift = 0.13f;

        private const float TrimSpeed = 24f;
        private const float MinimumSink = 0.55f;
        private const float LiftRate = 14f;
        private const float FullAuthority = 33f;
        private const float DiveGain = 35f;
        private const float ThermalGain = 17f;
        private const float BoostGain = 40f;
        private const float BankDrag = 4.5f;
        private const float ParasiticDrag = 0.115f;
        private const float ClimbDrag = 0.185f;
        private const float HighSpeedDrag = 0.85f;

        private readonly GlideTuning _tuning;
        private readonly float _lift;
        private readonly float _drag;

        public GlideEnergy(GlideTuning tuning)
        {
            _tuning = tuning;
            _lift = MathF.Sqrt(tuning.Modifiers.Lift / tuning.Modifiers.Mass);
            _drag = MathF.Sqrt(tuning.Modifiers.Drag);
        }

        public float ReadVertical(float pitch, float speed, float bank, float fold, float air)
        {
            float support = Math.Clamp((speed - LowSpeed) / (FullAuthority - LowSpeed), 0f, 1f);
            float shortage = 1f - support;
            float sink = (2.4f + fold * (6f - _tuning.WingLevel * 0.65f)) / (_lift * _lift);
            float inducedDrag = Math.Clamp((38f - speed) / 10f, 0f, 1f);
            sink += shortage * shortage * 8.5f + 1.65f * bank * bank + 1.65f * inducedDrag / (_lift * _lift);
            sink -= _tuning.GlideLevel * 0.28f;
            float liftRate = LiftRate * _lift * (1f - 0.86f * fold);
            float stillAirLoss = MinimumSink + 1.45f * inducedDrag + 0.5f * bank * bank;
            sink = Math.Max(sink, Math.Min(AmbientLift, air) * liftRate + stillAirLoss);
            float updraft = air * liftRate;
            float vertical = pitch * 27f;
            if (pitch > 0f)
            {
                vertical = pitch * 22f * _lift * support * (1f - 0.36f * fold);
            }

            return vertical + updraft - sink;
        }

        public float ReadForward(float speed, float pitch, float bank, float fold, float wind, float air,
            float boost, float seconds)
        {
            float climb = Math.Max(0f, pitch);
            float dive = Math.Max(0f, -pitch);
            float thermal = Math.Clamp((air - AmbientLift) / (1f - AmbientLift), 0f, 1f) * (1f - fold);
            float drive = Math.Max(dive, fold);
            float target = TrimSpeed + wind + _tuning.GlideLevel * 0.6f - bank * bank * BankDrag;
            target += dive * DiveGain * (1.55f - 0.55f * dive);
            target += fold * 24f / _tuning.Modifiers.FoldedDrag * (1f - 0.48f * dive);
            target += ThermalGain * thermal - 16f * climb + BoostGain * boost;
            target = Math.Clamp(target / _drag, MinimumSpeed, MaximumSpeed);

            float surplus = Math.Clamp((speed - ArcadeFlightDynamics.LaunchSpeed) / 14f, 0f, 1f);
            float rate = ParasiticDrag + ClimbDrag * climb + HighSpeedDrag * surplus;
            rate += bank * bank * 0.11f + drive * 1.45f + boost * 2.45f;
            if (target > speed)
            {
                rate += thermal * 1.35f;
            }

            float response = rate * _drag / _tuning.Modifiers.Mass;
            float next = target + (speed - target) * MathF.Exp(-response * seconds);
            return Math.Clamp(next, MinimumSpeed, MaximumSpeed);
        }
    }
}
