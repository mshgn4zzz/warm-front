using System.Numerics;

namespace WarmFront.Domain.Endless
{
    public readonly struct ArcadeFlightForces
    {
        public ArcadeFlightForces(Vector3 linearAcceleration, Quaternion attitude)
        {
            LinearAcceleration = linearAcceleration;
            Attitude = attitude;
        }

        public Vector3 LinearAcceleration { get; }
        public Quaternion Attitude { get; }
    }
}
