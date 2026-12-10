using UnityEngine;
using WarmFront.Application;

namespace WarmFront.Infrastructure
{
    public class PlayerPrefsRaceRecords : IRaceRecords
    {
        private const string Prefix = "WarmFront.RaceBest.";

        public float Read(string courseId)
        {
            float seconds = PlayerPrefs.GetFloat(Prefix + courseId);
            if (float.IsFinite(seconds) == false || seconds <= 0f)
            {
                return 0f;
            }

            return seconds;
        }

        public void Save(string courseId, float seconds)
        {
            PlayerPrefs.SetFloat(Prefix + courseId, seconds);
            PlayerPrefs.Save();
        }
    }
}
