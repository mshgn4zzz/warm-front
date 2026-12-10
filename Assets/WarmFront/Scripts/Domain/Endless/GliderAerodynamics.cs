using System;
using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public static class GliderAerodynamics
    {
        public const float Gravity = 9.81f;

        public static Vector3 CalculateAcceleration(Vector3 airVelocity, Vector3 forward, Vector3 right,
            float bank, float pitch, float wingFold, float stall, GlideTuning tuning)
        {
            FlightModifiers modifiers = tuning.Modifiers;
            float speed = airVelocity.Length();
            Vector3 acceleration = -Vector3.UnitY * Gravity;
            if (speed < 0.05f)
            {
                return acceleration;
            }

            Vector3 travel = airVelocity / speed;
            Vector3 airRight = GetAirRight(travel, right);
            Vector3 liftUp = Vector3.Cross(travel, airRight);
            Vector3 liftDirection = liftUp * MathF.Cos(bank) + airRight * MathF.Sin(bank);
            float attack = pitch - MathF.Asin(Math.Clamp(travel.Y, -1f, 1f));
            float wingArea = 1f - 0.68f * wingFold;
            float spanLift = 1f + 0.055f * tuning.WingLevel;
            float coefficient = Math.Clamp(0.0086f + 0.044f * attack, -0.003f, 0.026f);
            float lift = coefficient * speed * speed * wingArea * spanLift * (1f - stall * 0.79f);
            lift *= modifiers.Lift;

            float liftDrag = coefficient * coefficient * 1.65f * wingArea;
            float yawDrag = 1f - Math.Clamp(Vector3.Dot(travel, forward), 0f, 1f);
            float profile = (0.00052f - 0.00022f * wingFold) * (1f - 0.11f * tuning.GlideLevel);
            float drag = (profile + liftDrag + 0.0014f * yawDrag + 0.0012f * stall) * speed * speed;
            drag += Math.Max(0f, speed - (51f + tuning.WingLevel)) * 0.46f;

            float slipRecovery = (1.45f + 0.11f * tuning.ControlLevel) * (1f - 0.62f * stall);
            float sideSlip = Vector3.Dot(airVelocity, right);
            Vector3 airForce = liftDirection * lift - travel * (drag * modifiers.Drag);
            airForce -= right * (sideSlip * slipRecovery);
            return acceleration + airForce / modifiers.Mass;
        }

        private static Vector3 GetAirRight(Vector3 travel, Vector3 fallbackRight)
        {
            Vector3 side = Vector3.Cross(Vector3.UnitY, travel);
            if (side.LengthSquared() < 0.001f)
            {
                return fallbackRight;
            }

            return Vector3.Normalize(side);
        }
    }
}
