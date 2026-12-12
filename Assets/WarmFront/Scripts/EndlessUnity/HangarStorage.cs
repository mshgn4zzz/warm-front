using System;
using System.Collections.Generic;
using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.Endless.Unity
{
    public class HangarStorage
    {
        private const string ProfileKey = "warm-front.endless.hangar.v1";

        public HangarProgress Load()
        {
            HangarSaveData data = ReadSave();
            return new HangarProgress(data.Coins, data.Distance, data.Glide, data.Control, data.Wing,
                data.Liveries, data.Selected, data.Journal);
        }

        public FleetProgress LoadFleet(FleetCatalog catalog, HangarProgress wallet)
        {
            HangarSaveData data = ReadSave();
            if (data.EquippedParts != null && data.EquippedParts.Length > 0)
            {
                return new FleetProgress(wallet, catalog, data.OwnedParts, data.EquippedParts);
            }

            string[] oldLiveries = { "coat-azure", "coat-coral", "coat-mint", "coat-citrus", "coat-iris" };
            List<string> owned = new();
            for (int index = 0; index < oldLiveries.Length; index++)
            {
                if (wallet.OwnsLivery(index))
                {
                    owned.Add(oldLiveries[index]);
                }
            }

            string[] equipped = new string[4];
            equipped[(int)PartSlot.Coating] = oldLiveries[wallet.SelectedLivery];
            return new FleetProgress(wallet, catalog, owned.ToArray(), equipped);
        }

        public void Save(HangarProgress profile, FleetProgress fleet)
        {
            HangarSaveData data = new()
            {
                Journal = profile.Journal.CopyData(),
                Coins = profile.Coins,
                Distance = profile.BestDistance,
                Glide = profile.Tuning.GlideLevel,
                Control = profile.Tuning.ControlLevel,
                Wing = profile.Tuning.WingLevel,
                Liveries = profile.LiveryMask,
                Selected = profile.SelectedLivery,
                OwnedParts = fleet.CopyOwnedIds(),
                EquippedParts = fleet.CopyEquippedIds()
            };

            PlayerPrefs.SetString(ProfileKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        private static HangarSaveData ReadSave()
        {
            string json = PlayerPrefs.GetString(ProfileKey);
            if (string.IsNullOrEmpty(json) == false)
            {
                try
                {
                    HangarSaveData data = JsonUtility.FromJson<HangarSaveData>(json);
                    if (data != null)
                    {
                        return data;
                    }
                }
                catch (ArgumentException)
                {
                    Debug.LogWarning("The saved hangar data could not be read.");
                }
            }

            return new HangarSaveData();
        }
    }
}
