using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public readonly struct ArcadeFlightForces
    {
        public ArcadeFlightForces(Vector3 linearAcceleration, Vector3 angularAcceleration)
        {
            LinearAcceleration = linearAcceleration;
            AngularAcceleration = angularAcceleration;
        }

        public Vector3 LinearAcceleration { get; }
        public Vector3 AngularAcceleration { get; }
    }
}
