using System.Collections.Generic;

namespace WarmFront.Application.Endless
{
    public readonly struct HangarFrame
    {
        public HangarFrame(int group, int coins, IReadOnlyList<HangarEntry> entries, string selectedId,
            string airframeName, bool isDrawerOpen)
        {
            Group = group;
            Coins = coins;
            Entries = entries;
            SelectedId = selectedId;
            AirframeName = airframeName;
            IsDrawerOpen = isDrawerOpen;
        }

        public int Group { get; }
        public int Coins { get; }
        public IReadOnlyList<HangarEntry> Entries { get; }
        public string SelectedId { get; }
        public string AirframeName { get; }
        public bool IsDrawerOpen { get; }
    }
}
