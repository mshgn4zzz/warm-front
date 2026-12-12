namespace WarmFront.Application.Endless
{
    public readonly struct HangarEntry
    {
        public HangarEntry(string id, string name, string detail, string advantage, string tradeoff,
            int price, bool isOwned, bool isEquipped, bool isCompatible, uint swatch, int group,
            string requirement = "")
        {
            Id = id;
            Name = name;
            Detail = detail;
            Advantage = advantage;
            Tradeoff = tradeoff;
            Price = price;
            IsOwned = isOwned;
            IsEquipped = isEquipped;
            IsCompatible = isCompatible;
            Swatch = swatch;
            Group = group;
            Requirement = requirement;
        }

        public string Id { get; }
        public string Name { get; }
        public string Detail { get; }
        public string Advantage { get; }
        public string Tradeoff { get; }
        public int Price { get; }
        public bool IsOwned { get; }
        public bool IsEquipped { get; }
        public bool IsCompatible { get; }
        public int Group { get; }
        public string Requirement { get; }
        public uint Swatch { get; }
    }
}
