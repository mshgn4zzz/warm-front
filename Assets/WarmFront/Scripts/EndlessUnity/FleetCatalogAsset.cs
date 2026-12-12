using System;
using System.Collections.Generic;
using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.Endless.Unity
{
    [CreateAssetMenu(menuName = "Warm Front/Fleet catalog")]
    public class FleetCatalogAsset : ScriptableObject
    {
        [SerializeField] private FleetPartAsset[] _parts;
        [SerializeField] private int _stockRevision;

        public int StockRevision => _stockRevision;

        public IReadOnlyList<FleetPartAsset> Parts => _parts;

        public void SetUp(FleetPartAsset[] parts, int stockRevision)
        {
            _parts = parts;
            _stockRevision = stockRevision;
        }

        public FleetCatalog CreateCatalog()
        {
            FleetPart[] definitions = new FleetPart[_parts.Length];
            for (int index = 0; index < _parts.Length; index++)
            {
                FleetPartAsset part = _parts[index];
                if (part == null)
                {
                    throw new InvalidOperationException("The fleet catalog has an empty part slot.");
                }

                ValidateVisual(part);
                definitions[index] = part.CreateDefinition();
            }

            return new FleetCatalog(definitions);
        }

        public FleetPartAsset ReadPart(string id)
        {
            foreach (FleetPartAsset part in _parts)
            {
                if (string.Equals(part.Id, id, StringComparison.Ordinal))
                {
                    return part;
                }
            }

            throw new InvalidOperationException("Unknown fleet asset " + id + ".");
        }

        public FleetPartAsset ReadDefault(PartSlot slot)
        {
            foreach (FleetPartAsset part in _parts)
            {
                if (part.Slot == slot && part.Price == 0 && part.Award == FleetAward.None &&
                    string.IsNullOrEmpty(part.Family))
                {
                    return part;
                }
            }

            throw new InvalidOperationException("The fleet has no universal base asset for " + slot + ".");
        }

        public FleetAssembly ReadAssembly(FleetProgress fleet, FleetPartAsset preview = null)
        {
            FleetPartAsset airframe = ReadPart(fleet.GetEquipped(PartSlot.Airframe).Id);
            if (preview != null && preview.Slot == PartSlot.Airframe)
            {
                airframe = preview;
            }

            return new FleetAssembly(airframe, ReadModule(fleet, airframe, PartSlot.Coating, preview),
                ReadModule(fleet, airframe, PartSlot.Wing, preview),
                ReadModule(fleet, airframe, PartSlot.Canopy, preview));
        }

        private static void ValidateVisual(FleetPartAsset part)
        {
            switch (part.Slot)
            {
                case PartSlot.Coating when part.Paint != null:
                case PartSlot.Canopy when part.Model != null:
                    return;

                case PartSlot.Airframe when part.Model != null:
                    if (part.Model.TryGetComponent(out AirframeMounts airframe) && airframe.IsConfigured)
                    {
                        return;
                    }

                    throw new InvalidOperationException("The airframe prefab needs its mounts: " + part.Id + ".");

                case PartSlot.Wing when part.Model != null:
                    if (part.Model.TryGetComponent(out WingMounts wing) && wing.IsConfigured)
                    {
                        return;
                    }

                    throw new InvalidOperationException("The wing prefab needs its hinges and tips: " + part.Id + ".");

                default:
                    throw new InvalidOperationException("Missing the visual asset for " + part.Id + ".");
            }
        }

        private FleetPartAsset ReadModule(FleetProgress fleet, FleetPartAsset airframe, PartSlot slot,
            FleetPartAsset preview)
        {
            FleetPartAsset part = ReadPart(fleet.GetEquipped(slot).Id);
            if (preview != null && preview.Slot == slot)
            {
                part = preview;
            }

            if (string.IsNullOrEmpty(part.Family) || part.Family == airframe.Family)
            {
                return part;
            }

            return ReadDefault(slot);
        }
    }
}
