using System;
using System.Numerics;

namespace WarmFront.Domain
{
    public class FlightDynamics
    {
        public const float CruiseSpeed = 30f;

        private const float FoldSpeed = 3.8f;
        private const float FoldBoost = 10.5f;
        private const float DiveBoost = 15f;
        private const float ClimbDrag = 10f;
        private const float MinimumSpeed = 19f;
        private const float MaximumSpeed = 52f;
        private const float GlideSink = 0.45f;
        private const float FoldSink = 3.1f;
        private const float PitchAuthority = 9.2f;
        private const float LiftAuthority = 12.4f;
        private const float SteeringAuthority = 21f;

        public FlightState Launch(Vector3 spawn)
        {
            return new FlightState(spawn, new Vector3(0f, -GlideSink, CruiseSpeed), 0f, 0f, 0f);
        }

        public FlightState Step(FlightState state, FlightControl control, float lift, float seconds)
        {
            if (float.IsFinite(seconds) == false || seconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            float foldDirection = -1f;
            if (control.IsFoldHeld)
            {
                foldDirection = 1f;
            }

            float wingFold = Math.Clamp(state.WingFold + foldDirection * FoldSpeed * seconds, 0f, 1f);
            float pitchBoost = Math.Max(0f, control.Pitch) * DiveBoost + Math.Min(0f, control.Pitch) * ClimbDrag;
            float targetSpeed = Math.Clamp(CruiseSpeed + wingFold * FoldBoost + pitchBoost, MinimumSpeed, MaximumSpeed);
            float forward = Approach(state.Velocity.Z, targetSpeed, 1.8f, seconds);
            float side = control.Steering * SteeringAuthority * (1f - 0.37f * wingFold);
            float updraft = Math.Clamp(lift, 0f, 1f) * LiftAuthority * (1f - wingFold);
            float vertical = updraft - GlideSink - FoldSink * wingFold - control.Pitch * PitchAuthority;
            Vector3 velocity = new(
                Approach(state.Velocity.X, side, 5f, seconds),
                Approach(state.Velocity.Y, vertical, 4.7f, seconds),
                forward);
            Vector3 position = state.Position + (state.Velocity + velocity) * 0.5f * seconds;
            float bank = Approach(state.Bank, control.Steering, 6f, seconds);
            float pitch = Approach(state.Pitch, control.Pitch, 5.4f, seconds);
            return new FlightState(position, velocity, wingFold, bank, pitch);
        }

        private static float Approach(float start, float target, float response, float seconds)
        {
            return target + (start - target) * MathF.Exp(-response * seconds);
        }
    }
}
