using System.Numerics;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessChecks
{
    public class FlightTrajectory
    {
        private const float Gravity = 9.81f;
        private const float AngularDamping = 0.04f;

        private readonly ArcadeFlightDynamics _dynamics;

        private Vector3 _position;
        private Vector3 _velocity;
        private Vector3 _angularVelocity;
        private Quaternion _rotation;

        public FlightTrajectory(Vector3 spawn, GlideTuning tuning)
        {
            _dynamics = new ArcadeFlightDynamics(tuning);
            _position = spawn;
            _rotation = ArcadeFlightDynamics.ReadLaunchRotation();
            _velocity = ArcadeFlightDynamics.ReadLaunchVelocity();
            CaptureState();
        }

        public GlideState State { get; private set; }

        public bool TryRecover()
        {
            if (_dynamics.TryRecover() == false)
            {
                return false;
            }

            CaptureState();
            return true;
        }

        public GlideState Step(GlideInput input, Vector3 wind, float thermal, float seconds)
        {
            ArcadeFlightForces forces = _dynamics.Evaluate(input, _velocity, _rotation,
                _angularVelocity, wind, thermal, seconds, _position.X);

            _velocity += (forces.LinearAcceleration - Vector3.UnitY * Gravity) * seconds;
            _position += _velocity * seconds;

            _angularVelocity += forces.AngularAcceleration * seconds;
            _angularVelocity *= 1f - AngularDamping * seconds;
            float angularSpeed = _angularVelocity.Length();
            if (angularSpeed > 0.001f)
            {
                Quaternion rotationStep = Quaternion.CreateFromAxisAngle(_angularVelocity / angularSpeed,
                    angularSpeed * seconds);
                _rotation = Quaternion.Normalize(rotationStep * _rotation);
            }

            CaptureState();
            return State;
        }

        private void CaptureState()
        {
            State = _dynamics.ReadState(_position, _velocity, _rotation);
        }
    }
}
