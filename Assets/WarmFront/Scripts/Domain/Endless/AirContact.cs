using System;

namespace WarmFront.Domain.Endless
{
    public class AirContact
    {
        private const float Recovery = 1.35f;
        private const float WakeDuration = 1.1f;
        private const float Braking = 0.15f;
        private const float BrakeTime = 0.14f;

        private float _remaining;
        private float _penalty;
        private FlockPass _kind;

        public void Apply(FlockPass kind, float speed)
        {
            switch (kind)
            {
                case FlockPass.Feathers:
                    _kind = kind;
                    _penalty = speed * Braking;
                    _remaining = Recovery;
                    break;

                case FlockPass.Slipstream:
                    _kind = kind;
                    _remaining = WakeDuration;
                    break;
            }
        }

        public float Advance(float boost, float seconds)
        {
            if (_remaining <= 0f)
            {
                return 0f;
            }

            float before = _remaining;
            _remaining = Math.Max(0f, before - seconds);
            if (_kind == FlockPass.Feathers)
            {
                return _penalty * (ReadBrake(before) - ReadBrake(_remaining));
            }

            if (boost > 0f)
            {
                return 0f;
            }

            return 5f * (before * before - _remaining * _remaining) / WakeDuration;
        }

        private static float ReadBrake(float remaining)
        {
            float attack = (Recovery - remaining) / BrakeTime;
            float recovery = remaining / (Recovery - BrakeTime);
            float t = Math.Min(attack, recovery);
            return t * t * (3f - 2f * t);
        }
    }
}
