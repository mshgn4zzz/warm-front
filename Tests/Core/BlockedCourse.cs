using System.Numerics;
using WarmFront.Application;

namespace WarmFront.CoreChecks
{
    public class BlockedCourse : IRaceObstacles
    {
        public bool IsBlocked(Vector3 start, Vector3 end, float wingFold)
        {
            return end.Z >= 4f;
        }
    }
}
