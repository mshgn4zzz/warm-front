using System;
using System.Collections.Generic;

namespace WarmFront.Domain.Endless
{
    public class FleetCatalog
    {
        private readonly FleetPart[] _starters = new FleetPart[(int)PartSlot.Canopy + 1];
        private readonly Dictionary<string, FleetPart> _byId = new Dictionary<string, FleetPart>(StringComparer.Ordinal);

        public FleetCatalog(IReadOnlyList<FleetPart> parts)
        {
            if (parts == null)
            {
                throw new ArgumentNullException(nameof(parts));
            }

            FleetPart[] entries = new FleetPart[parts.Count];
            for (int index = 0; index < parts.Count; index++)
            {
                FleetPart part = parts[index];
                if (part == null || _byId.TryAdd(part.Id, part) == false)
                {
                    throw new ArgumentException("A fleet catalog must contain unique and defined parts.", nameof(parts));
                }

                entries[index] = part;
                int slot = (int)part.Slot;
                bool isUniversal = part.Slot == PartSlot.Airframe || part.Family.Length == 0;
                if (part.Price == 0 && part.Award == FleetAward.None && isUniversal && _starters[slot] == null)
                {
                    _starters[slot] = part;
                }
            }

            for (int slot = 0; slot < _starters.Length; slot++)
            {
                if (_starters[slot] == null)
                {
                    throw new ArgumentException($"Missing a free standard part for {(PartSlot)slot}.", nameof(parts));
                }
            }

            Parts = Array.AsReadOnly(entries);
        }

        public IReadOnlyList<FleetPart> Parts { get; }
        public int SlotCount => _starters.Length;

        public FleetPart GetStarter(PartSlot slot)
        {
            int index = (int)slot;
            if (index < 0 || index >= _starters.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }

            return _starters[index];
        }

        public bool TryGetPart(string id, out FleetPart part)
        {
            part = null;
            return id != null && _byId.TryGetValue(id, out part);
        }
    }
}
