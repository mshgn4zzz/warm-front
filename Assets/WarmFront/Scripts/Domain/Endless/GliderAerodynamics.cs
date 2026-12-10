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
            Vector3 localUp = Vector3.Cross(forward, right);
            Vector3 wingSpan = right * MathF.Cos(bank) - localUp * MathF.Sin(bank);
            Vector3 wingNormal = Vector3.Cross(travel, wingSpan);
            float exposedSpan = wingNormal.Length();
            Vector3 liftDirection = localUp;
            if (exposedSpan > 0.001f)
            {
                liftDirection = wingNormal / exposedSpan;
            }

            float attack = pitch - MathF.Asin(Math.Clamp(travel.Y, -1f, 1f));
            float wingArea = 1f - 0.68f * wingFold;
            float spanLift = 1f + 0.055f * tuning.WingLevel;
            float coefficient = Math.Clamp(0.0086f + 0.044f * attack, -0.003f, 0.026f);
            float lift = coefficient * speed * speed * wingArea * spanLift * (1f - stall * 0.79f);
            lift *= modifiers.Lift * exposedSpan;

            float sideSlip = Vector3.Dot(travel, right);
            float inducedDrag = coefficient * coefficient * 1.84f * wingArea;
            float profile = 0.00049f * (1f - wingFold) + 0.00022f * wingFold * modifiers.FoldedDrag;
            profile *= 1f - 0.11f * tuning.GlideLevel;
            float drag = (profile + inducedDrag + 0.00155f * sideSlip * sideSlip + 0.0011f * stall)
                * speed * speed;
            float excessiveSpeed = Math.Max(0f, speed - (60f + tuning.WingLevel));
            drag += 0.053f * excessiveSpeed * excessiveSpeed;

            float airAuthority = Math.Clamp(speed / 29f, 0f, 1.45f);
            float slipRecovery = (1.33f + 0.10f * tuning.ControlLevel) * airAuthority * (1f - 0.66f * stall);
            Vector3 airForce = liftDirection * lift - travel * (drag * modifiers.Drag);
            airForce -= right * (sideSlip * speed * slipRecovery);
            return acceleration + airForce / modifiers.Mass;
        }
    }
}
