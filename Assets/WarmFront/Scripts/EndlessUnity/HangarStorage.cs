using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.Endless.Unity
{
    public class HangarStorage
    {
        private const string ProfileKey = "warm-front.endless.hangar.v1";

        public HangarProgress Load()
        {
            string json = PlayerPrefs.GetString(ProfileKey);
            if (string.IsNullOrEmpty(json))
            {
                return new HangarProgress();
            }

            try
            {
                HangarSaveData data = JsonUtility.FromJson<HangarSaveData>(json);
                if (data != null)
                {
                    return new HangarProgress(data.Coins, data.Distance, data.Glide, data.Control, data.Wing,
                        data.Liveries, data.Selected);
                }
            }
            catch (System.ArgumentException)
            {
                Debug.LogWarning("The saved hangar data could not be read.");
            }

            return new HangarProgress();
        }

        public void Save(HangarProgress profile)
        {
            HangarSaveData data = new()
            {
                Coins = profile.Coins,
                Distance = profile.BestDistance,
                Glide = profile.Tuning.GlideLevel,
                Control = profile.Tuning.ControlLevel,
                Wing = profile.Tuning.WingLevel,
                Liveries = profile.LiveryMask,
                Selected = profile.SelectedLivery
            };

            PlayerPrefs.SetString(ProfileKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }
    }
}
