using System;

namespace WarmFront.Domain.Endless
{
    public class FleetPart
    {
        public FleetPart(string id, PartSlot slot, int price, FlightModifiers modifiers, string family = "",
            FleetAward award = FleetAward.None)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
            {
                throw new ArgumentException("A part needs a stable identifier without surrounding whitespace.",
                    nameof(id));
            }

            if (slot < PartSlot.Airframe || slot > PartSlot.Canopy)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }

            if (price < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(price));
            }

            if (award < FleetAward.None || award > FleetAward.ExpressSeals)
            {
                throw new ArgumentOutOfRangeException(nameof(award));
            }

            if (award != FleetAward.None && price != 0)
            {
                throw new ArgumentException("Collection rewards cannot have a price.", nameof(price));
            }

            Award = award;
            Id = id;
            Slot = slot;
            Price = price;
            Modifiers = modifiers;
            Family = string.Empty;
            if (string.IsNullOrWhiteSpace(family) == false)
            {
                Family = family.Trim();
            }
        }

        public string Id { get; }
        public PartSlot Slot { get; }
        public int Price { get; }
        public FlightModifiers Modifiers { get; }
        public string Family { get; }
        public FleetAward Award { get; }
    }
}
