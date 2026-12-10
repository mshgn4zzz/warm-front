using UnityEngine;
using WarmFront.Application;
using DomainVector3 = System.Numerics.Vector3;

namespace WarmFront.Infrastructure
{
    public class PhysicsRaceObstacles : IRaceObstacles
    {
        private const float OpenHalfSpan = 5.9f;
        private const float FoldedHalfSpan = 2.1f;
        private const float HullHalfHeight = 0.62f;
        private const float HullHalfLength = 1.40f;

        public bool IsBlocked(DomainVector3 start, DomainVector3 end, float wingFold)
        {
            Vector3 from = new(start.X, start.Y, start.Z);
            Vector3 to = new(end.X, end.Y, end.Z);
            float halfSpan = Mathf.Lerp(OpenHalfSpan, FoldedHalfSpan, wingFold);
            Vector3 halfExtents = new(halfSpan, HullHalfHeight, HullHalfLength);
            Vector3 movement = to - from;
            if (movement.sqrMagnitude > 0.000001f && Physics.BoxCast(from, halfExtents, movement.normalized,
                Quaternion.identity, movement.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            return Physics.CheckBox(to, halfExtents, Quaternion.identity, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
        }
    }
}
