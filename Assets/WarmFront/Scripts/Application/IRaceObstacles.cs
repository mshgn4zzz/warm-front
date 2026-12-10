using System.Numerics;

namespace WarmFront.Application
{
    public interface IRaceObstacles
    {
        public bool IsBlocked(Vector3 start, Vector3 end, float wingFold);
    }
}
