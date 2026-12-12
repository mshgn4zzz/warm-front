using System;
using System.Collections.Generic;

namespace WarmFront.Domain.Endless
{
    public class FleetProgress
    {
        private const double MinimumFlightFactor = 0.55d;
        private const double MaximumFlightFactor = 1.8d;

        private readonly HangarProgress _wallet;
        private readonly FleetCatalog _catalog;
        private readonly FleetPart[] _equipped;
        private readonly HashSet<string> _owned = new HashSet<string>(StringComparer.Ordinal);

        public FleetProgress(HangarProgress wallet, FleetCatalog catalog, string[] ownedIds = null,
            string[] equippedIds = null)
        {
            _wallet = wallet;
            _catalog = catalog;
            if (_wallet == null)
            {
                throw new ArgumentNullException(nameof(wallet));
            }

            if (_catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            _equipped = new FleetPart[_catalog.SlotCount];
            for (int slot = 0; slot < _equipped.Length; slot++)
            {
                _equipped[slot] = _catalog.GetStarter((PartSlot)slot);
            }

            foreach (FleetPart part in _catalog.Parts)
            {
                if (part.Price == 0 && part.Award == FleetAward.None)
                {
                    _owned.Add(part.Id);
                }
            }

            RestoreInventory(ownedIds);
            RestoreLoadout(equippedIds);
        }

        public FleetPart GetEquipped(PartSlot slot)
        {
            int index = (int)slot;
            if (index < 0 || index >= _equipped.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }

            return _equipped[index];
        }

        public bool Owns(string id)
        {
            if (_catalog.TryGetPart(id, out FleetPart part) == false)
            {
                return false;
            }

            switch (part.Award)
            {
                case FleetAward.DistrictStamps:
                    return _wallet.Journal.Stamps == FlightJournal.StampMask;

                case FleetAward.ExpressSeals:
                    return _wallet.Journal.Express == FlightJournal.StampMask;

                default:
                    return _owned.Contains(id);
            }
        }

        public bool IsCompatible(string id)
        {
            return _catalog.TryGetPart(id, out FleetPart part) && IsCompatible(part);
        }

        public bool TryBuyOrEquip(string id)
        {
            if (_catalog.TryGetPart(id, out FleetPart part) == false || IsCompatible(part) == false)
            {
                return false;
            }

            int slot = (int)part.Slot;
            if (_equipped[slot] == part)
            {
                return false;
            }

            if (Owns(part.Id) == false)
            {
                if (part.Award != FleetAward.None || _wallet.TrySpendCoins(part.Price) == false)
                {
                    return false;
                }

                _owned.Add(part.Id);
            }

            _equipped[slot] = part;
            if (part.Slot == PartSlot.Airframe)
            {
                ReplaceIncompatibleParts();
            }

            return true;
        }

        public GlideTuning ReadTuning()
        {
            double mass = 1d;
            double lift = 1d;
            double drag = 1d;
            double roll = 1d;
            double pitch = 1d;
            double fold = 1d;
            double lateral = 1d;
            double inertia = 1d;
            double foldedDrag = 1d;
            foreach (FleetPart part in _equipped)
            {
                FlightModifiers modifiers = part.Modifiers;
                mass *= modifiers.Mass;
                lift *= modifiers.Lift;
                drag *= modifiers.Drag;
                roll *= modifiers.Roll;
                pitch *= modifiers.Pitch;
                fold *= modifiers.Fold;
                lateral *= modifiers.Lateral;
                inertia *= modifiers.Inertia;
                foldedDrag *= modifiers.FoldedDrag;
            }

            FlightModifiers combined = new FlightModifiers(ClampFlightFactor(mass), ClampFlightFactor(lift),
                ClampFlightFactor(drag), ClampFlightFactor(roll), ClampFlightFactor(pitch), ClampFlightFactor(fold),
                ClampFlightFactor(lateral), ClampFlightFactor(inertia),
                ClampFlightFactor(foldedDrag));
            GlideTuning upgrades = _wallet.Tuning;
            return new GlideTuning(upgrades.GlideLevel, upgrades.ControlLevel, upgrades.WingLevel, combined);
        }

        public string[] CopyOwnedIds()
        {
            string[] owned = new string[_owned.Count];
            int index = 0;
            foreach (FleetPart part in _catalog.Parts)
            {
                if (_owned.Contains(part.Id))
                {
                    owned[index++] = part.Id;
                }
            }

            return owned;
        }

        public string[] CopyEquippedIds()
        {
            string[] equipped = new string[_equipped.Length];
            for (int slot = 0; slot < _equipped.Length; slot++)
            {
                equipped[slot] = _equipped[slot].Id;
            }

            return equipped;
        }

        private static float ClampFlightFactor(double factor)
        {
            return (float)Math.Clamp(factor, MinimumFlightFactor, MaximumFlightFactor);
        }

        private bool IsCompatible(FleetPart part)
        {
            return part.Slot == PartSlot.Airframe || part.Family.Length == 0
                || part.Family == _equipped[(int)PartSlot.Airframe].Family;
        }

        private void RestoreInventory(string[] ownedIds)
        {
            if (ownedIds == null)
            {
                return;
            }

            foreach (string id in ownedIds)
            {
                if (_catalog.TryGetPart(id, out FleetPart part) && part.Award == FleetAward.None)
                {
                    _owned.Add(part.Id);
                }
            }
        }

        private void RestoreLoadout(string[] equippedIds)
        {
            if (equippedIds == null)
            {
                return;
            }

            foreach (string id in equippedIds)
            {
                if (Owns(id) && _catalog.TryGetPart(id, out FleetPart part) && part.Slot == PartSlot.Airframe)
                {
                    _equipped[(int)PartSlot.Airframe] = part;
                    break;
                }
            }

            foreach (string id in equippedIds)
            {
                if (Owns(id) && _catalog.TryGetPart(id, out FleetPart part) && part.Slot != PartSlot.Airframe
                    && IsCompatible(part))
                {
                    _equipped[(int)part.Slot] = part;
                }
            }
        }

        private void ReplaceIncompatibleParts()
        {
            for (int slot = 0; slot < _equipped.Length; slot++)
            {
                if (IsCompatible(_equipped[slot]) == false)
                {
                    _equipped[slot] = _catalog.GetStarter((PartSlot)slot);
                }
            }
        }
    }
}
