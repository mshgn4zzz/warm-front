using System;
using System.Collections.Generic;
using System.Numerics;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessChecks
{
    public static class FleetChecks
    {
        private const string Standard = "kestrel";
        private const string Racing = "swift";
        private const string StandardWing = "wing.standard";
        private const string ThermalWing = "wing.thermal";
        private const string StandardCanopy = "canopy.standard";
        private const string FastCanopy = "canopy.fast";
        private const string StandardCoating = "coating.standard";
        private const string SatinCoating = "coating.satin";

        public static void ValidatePurchasesAndCompatibility()
        {
            HangarProgress wallet = new HangarProgress(120);
            FleetProgress fleet = new FleetProgress(wallet, CreateCatalog());
            Check(fleet.GetEquipped(PartSlot.Airframe).Id == Standard, "The default frame was not installed.");
            Check(fleet.TryBuyOrEquip(null) == false && fleet.TryBuyOrEquip("missing") == false,
                "The fleet accepted an invalid module.");
            Check(fleet.TryBuyOrEquip(FastCanopy) == false && wallet.Coins == 120,
                "The fleet charged for a module that did not fit the active frame.");
            Check(fleet.TryBuyOrEquip(ThermalWing) && wallet.Coins == 90 && fleet.Owns(ThermalWing),
                "A wing purchase did not unlock, install and debit the item.");
            Check(fleet.TryBuyOrEquip(ThermalWing) == false && wallet.Coins == 90, "A purchase was charged twice.");
            Check(fleet.TryBuyOrEquip(SatinCoating) && wallet.Coins == 70, "Coating purchase failed.");
            Check(fleet.TryBuyOrEquip(Racing) && wallet.Coins == 30, "Frame purchase failed.");
            Check(fleet.GetEquipped(PartSlot.Wing).Id == StandardWing && fleet.Owns(ThermalWing),
                "A frame swap neither reset an incompatible wing nor preserved inventory.");
            Check(fleet.GetEquipped(PartSlot.Coating).Id == SatinCoating,
                "A frame swap discarded a compatible coating.");
            Check(fleet.TryBuyOrEquip(FastCanopy) && wallet.Coins == 0, "A racing canopy could not be installed.");
            Check(fleet.TryBuyOrEquip(Standard) && fleet.GetEquipped(PartSlot.Canopy).Id == StandardCanopy,
                "A frame swap retained an incompatible canopy.");
            Check(fleet.TryBuyOrEquip(ThermalWing) && wallet.Coins == 0,
                "A previously bought part could not be equipped for free.");
            Check(new FleetProgress(new HangarProgress(), CreateCatalog()).TryBuyOrEquip(ThermalWing) == false,
                "An unaffordable purchase was accepted.");
        }

        public static void ValidateSaveRoundTrip()
        {
            FleetCatalog catalog = CreateCatalog();
            HangarProgress wallet = new HangarProgress(90, 300f, 1, 2, 3);
            FleetProgress fleet = new FleetProgress(wallet, catalog);
            Check(fleet.TryBuyOrEquip(Racing) && fleet.TryBuyOrEquip(FastCanopy), "Setup purchases failed.");

            FleetProgress restored = new FleetProgress(wallet, catalog, fleet.CopyOwnedIds(), fleet.CopyEquippedIds());
            Check(restored.GetEquipped(PartSlot.Airframe).Id == Racing
                && restored.GetEquipped(PartSlot.Canopy).Id == FastCanopy,
                "The chosen frame and its matching canopy were not restored.");
            GlideTuning tuning = restored.ReadTuning();
            Check(tuning.GlideLevel == 1 && tuning.ControlLevel == 2 && tuning.WingLevel == 3,
                "Existing upgrades were lost while reading aircraft tuning.");
            Check(Math.Abs(tuning.Modifiers.Drag - 0.7134f) < 0.0001f,
                "The frame and canopy aerodynamics were not composed.");

            string[] owned = { "", null, "removed", FastCanopy, FastCanopy };
            string[] equipped = { "removed", FastCanopy, ThermalWing, null };
            FleetProgress repaired = new FleetProgress(wallet, catalog, owned, equipped);
            Check(repaired.GetEquipped(PartSlot.Airframe).Id == Standard
                && repaired.GetEquipped(PartSlot.Canopy).Id == StandardCanopy
                && repaired.GetEquipped(PartSlot.Wing).Id == StandardWing,
                "A stale save preserved an item that is unknown, unowned or incompatible.");
            Check(repaired.Owns(FastCanopy) && repaired.Owns("removed") == false,
                "A stale save lost valid inventory or retained an unknown item.");
        }

        public static void ValidateCatalogExtensions()
        {
            List<FleetPart> parts = new List<FleetPart>(CreateCatalog().Parts)
            {
                new FleetPart("canopy.crosswind", PartSlot.Canopy, 19, new FlightModifiers(roll: 1.07f)),
                new FleetPart("coating.snow", PartSlot.Coating, 25, new FlightModifiers(drag: 1.06f))
            };

            FleetCatalog catalog = new FleetCatalog(parts);
            parts.Clear();
            FleetProgress fleet = new FleetProgress(new HangarProgress(44), catalog);
            Check(fleet.TryBuyOrEquip("canopy.crosswind") && fleet.TryBuyOrEquip("coating.snow"),
                "Extra inventory entries required domain code changes.");
            Check(Math.Abs(fleet.ReadTuning().Modifiers.Roll - 1.07f) < 0.0001f,
                "A new catalog item did not apply its modifier.");
            Check(fleet.GetEquipped(PartSlot.Coating).Id == "coating.snow",
                "A new catalog item did not fit the current slot.");
            ExpectInvalidCatalog(Array.Empty<FleetPart>());

            List<FleetPart> duplicate = new List<FleetPart>(catalog.Parts)
            {
                new FleetPart(Standard, PartSlot.Coating, 1, default)
            };
            ExpectInvalidCatalog(duplicate);
        }

        public static void ValidateJournalAwards()
        {
            const string Mail = "coat-airmail";
            const string Comet = "coat-comet";
            List<FleetPart> parts = new List<FleetPart>
            {
                new FleetPart(Mail, PartSlot.Coating, 0, default, award: FleetAward.DistrictStamps),
                new FleetPart(Comet, PartSlot.Coating, 0, default, award: FleetAward.ExpressSeals)
            };

            parts.AddRange(CreateCatalog().Parts);
            FleetCatalog catalog = new FleetCatalog(parts);
            HangarProgress wallet = new HangarProgress(9000);
            string[] stale = { Mail, Comet };
            FleetProgress fleet = new FleetProgress(wallet, catalog, stale, stale);
            Check(fleet.GetEquipped(PartSlot.Coating).Id == StandardCoating &&
                fleet.TryBuyOrEquip(Mail) == false && fleet.TryBuyOrEquip(Comet) == false,
                "The collection requirement was bypassed by saved inventory or a zero price.");
            for (int index = 0; index < FlightJournal.RegionCount; index++)
            {
                Check(fleet.Owns(Mail) == false, "A repeat visit substituted for a missing district.");
                wallet.Journal.Deliver(index, 1, index > 0);
                wallet.Journal.Deliver(index, 1, false);
            }

            Check(fleet.TryBuyOrEquip(Mail) && fleet.Owns(Comet) == false && wallet.Coins == 9000,
                "Eight districts should award only the first livery when one express is missing.");
            wallet.Journal.Deliver(0, 1, true);
            Check(fleet.TryBuyOrEquip(Comet) && wallet.Coins == 9000, "A complete express set did not pay out.");
            HangarProgress saved = new HangarProgress(journal: wallet.Journal.CopyData());
            FleetProgress restored = new FleetProgress(saved, catalog, fleet.CopyOwnedIds(), fleet.CopyEquippedIds());
            Check(restored.GetEquipped(PartSlot.Coating).Id == Comet && restored.Owns(Mail),
                "Collection rewards or the corresponding loadout did not survive reloading.");
        }

        public static void ValidateFlightCharacteristics()
        {
            GlideState stock = Fly(new FlightModifiers(), new GlideInput(0.65f, -0.5f, true), 0.24f);
            GlideState inert = Fly(new FlightModifiers(mass: 1.28f), new GlideInput(0.65f, -0.5f, true), 0.24f);
            GlideState eager = Fly(new FlightModifiers(roll: 1.3f, pitch: 1.27f, fold: 1.28f),
                new GlideInput(0.65f, -0.5f, true), 0.24f);
            Check(inert.Bank < stock.Bank - 0.012f &&
                inert.Speed < stock.Speed - 0.2f, "Added mass did not increase angular inertia.");
            Check(eager.Bank > stock.Bank + 0.022f && eager.Forward.Y < stock.Forward.Y - 0.016f
                && eager.WingFold > stock.WingFold + 0.075f, "The control modifier did not change maneuver response.");

            GlideInput neutral = new GlideInput(0f, 0f, false);
            GlideState wings = Fly(new FlightModifiers(lift: 1.24f), neutral, 3f);
            GlideState hull = Fly(new FlightModifiers(mass: 1.24f), neutral, 3f);
            GlideState standard = Fly(default, neutral, 3f);
            Check(wings.Position.Y > standard.Position.Y + 1.2f && hull.Position.Y < standard.Position.Y - 1.5f,
                "Wing lift or effective mass did not change altitude retention.");

            GlideInput dive = new GlideInput(0f, -0.5f, true);
            GlideState smooth = Fly(new FlightModifiers(drag: 0.78f), dive, 7f);
            GlideState matte = Fly(new FlightModifiers(drag: 1.24f), dive, 7f);
            Check(smooth.Speed > matte.Speed + 1.5f,
                $"Drag modifiers did not change diving speed enough. {smooth.Speed:F2}/{matte.Speed:F2} m/s.");

            GlideState racing = Fly(new FleetProgress(new HangarProgress(40), CreateCatalog(),
                new[] { Racing }, new[] { Racing }).ReadTuning().Modifiers, neutral, 3f);
            Check(Vector3.Distance(racing.Position, standard.Position) > 2f,
                "A different hull did not change the trajectory.");
        }

        public static void ValidateHandlingModifiers()
        {
            GlideInput turn = new GlideInput(0.8f, 0f, false);
            GlideState lightControls = Fly(new FlightModifiers(inertia: 0.75f), turn, 0.20f);
            GlideState heavyControls = Fly(new FlightModifiers(inertia: 1.35f), turn, 0.20f);
            Check(lightControls.Bank > heavyControls.Bank + 0.095f,
                "Airframe inertia did not make a practical difference to the turn-in.");

            GlideState quick = Fly(new FlightModifiers(lateral: 1.45f), turn, 0.65f);
            GlideState slow = Fly(new FlightModifiers(lateral: 0.62f), turn, 0.65f);
            Check(quick.Velocity.X > slow.Velocity.X + 7f && MathF.Abs(quick.Forward.X) < 0.001f,
                "Lateral authority should change strafe speed while keeping the nose forward.");

            GlideInput dive = new GlideInput(0f, -0.7f, true);
            GlideState cleanFold = Fly(new FlightModifiers(foldedDrag: 0.68f), dive, 6f);
            GlideState roughFold = Fly(new FlightModifiers(foldedDrag: 1.45f), dive, 6f);
            Check(cleanFold.Speed > roughFold.Speed + 1.5f,
                "Wing retainers did not change drag in a folded dive.");

            FleetProgress fleet = new FleetProgress(new HangarProgress(), CreateCatalog());
            FlightModifiers stock = fleet.ReadTuning().Modifiers;
            Check(stock.Inertia == 1f && stock.Lateral == 1f && stock.FoldedDrag == 1f,
                "An existing loadout did not preserve neutral defaults for the new modifiers.");
        }

        private static FleetCatalog CreateCatalog()
        {
            FleetPart[] parts =
            {
                new FleetPart(Standard, PartSlot.Airframe, 0, default, "touring"),
                new FleetPart(Racing, PartSlot.Airframe, 40,
                    new FlightModifiers(mass: 1.06f, lift: 0.93f, drag: 0.82f), "racing"),
                new FleetPart(StandardWing, PartSlot.Wing, 0, default),
                new FleetPart(ThermalWing, PartSlot.Wing, 30, new FlightModifiers(lift: 1.2f), "touring"),
                new FleetPart(StandardCanopy, PartSlot.Canopy, 0, default),
                new FleetPart(FastCanopy, PartSlot.Canopy, 30, new FlightModifiers(drag: 0.87f), "racing"),
                new FleetPart(StandardCoating, PartSlot.Coating, 0, default),
                new FleetPart(SatinCoating, PartSlot.Coating, 20, new FlightModifiers(drag: 0.94f))
            };

            return new FleetCatalog(parts);
        }

        private static GlideState Fly(FlightModifiers modifiers, GlideInput input, float duration)
        {
            const float Tick = 1f / 50f;
            GlideTuning tuning = new GlideTuning(0, 0, 0, modifiers);
            FlightTrajectory glider = new FlightTrajectory(new Vector3(0f, 108f, 0f), tuning);
            int steps = (int)Math.Round(duration / Tick);
            for (int step = 0; step < steps; step++)
            {
                glider.Step(input, Vector3.Zero, 0f, Tick);
            }

            return glider.State;
        }

        private static void ExpectInvalidCatalog(IReadOnlyList<FleetPart> parts)
        {
            try
            {
                _ = new FleetCatalog(parts);
            }
            catch (ArgumentException)
            {
                return;
            }

            throw new InvalidOperationException("The catalog accepted data without complete, unique equipment.");
        }

        private static void Check(bool isSatisfied, string message)
        {
            if (isSatisfied == false)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
