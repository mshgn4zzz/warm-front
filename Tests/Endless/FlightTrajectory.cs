using System.Numerics;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessChecks
{
    public class FlightTrajectory
    {
        private const float Gravity = 9.81f;

        private readonly ArcadeFlightDynamics _dynamics;

        private Vector3 _position;
        private Vector3 _velocity;

        public FlightTrajectory(Vector3 spawn, GlideTuning tuning)
        {
            _dynamics = new ArcadeFlightDynamics(tuning);
            _position = spawn;
            _velocity = ArcadeFlightDynamics.ReadLaunchVelocity();
            CaptureState();
        }

        public GlideState State { get; private set; }

        public GlideState Step(GlideInput input, Vector3 wind, float thermal, float seconds, float boost = 0f)
        {
            ArcadeFlightForces forces = _dynamics.Evaluate(input, _position, _velocity, wind, thermal, boost, seconds);
            _velocity += (forces.LinearAcceleration - Vector3.UnitY * Gravity) * seconds;
            _position += _velocity * seconds;

            CaptureState();
            return State;
        }

        private void CaptureState()
        {
            State = _dynamics.ReadState(_position, _velocity);
        }
    }
}
