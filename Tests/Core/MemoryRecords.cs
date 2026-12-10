using System.Collections.Generic;
using WarmFront.Application;

namespace WarmFront.CoreChecks
{
    public class MemoryRecords : IRaceRecords
    {
        private readonly Dictionary<string, float> _times = new();

        public float Read(string courseId)
        {
            return _times.GetValueOrDefault(courseId);
        }

        public void Save(string courseId, float seconds)
        {
            _times[courseId] = seconds;
        }
    }
}
