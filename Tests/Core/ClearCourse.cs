using System.Numerics;
using WarmFront.Application;

namespace WarmFront.CoreChecks
{
    public class ClearCourse : IRaceObstacles
    {
        public bool IsBlocked(Vector3 start, Vector3 end, float wingFold)
        {
            return false;
        }
    }
}
