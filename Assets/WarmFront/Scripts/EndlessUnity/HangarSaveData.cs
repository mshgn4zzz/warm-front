using System;

namespace WarmFront.Endless.Unity
{
    [Serializable]
    public class HangarSaveData
    {
        public int Coins;
        public float Distance;
        public int Glide;
        public int Control;
        public int Wing;
        public int Liveries;
        public int Selected;
        public string[] OwnedParts;
        public string[] EquippedParts;
    }
}
