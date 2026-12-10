using System;
using System.Numerics;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessChecks
{
    public static class FlightChecks
    {
        private const float Tick = 1f / 60f;

        public static void Main()
        {
            ValidateInertialGlide();
            ValidateUnrestrictedTurn();
            ValidateTurnCoordination();
            ValidateGravityAndFolding();
            ValidateDivingExchange();
            ValidateThermalAndWind();
            ValidateStallAndRecovery();
            ValidateRecoveryAssist();
            ValidateFramePartition();
            ValidateUpgradeAndLiveryPurchases();
            ValidateLoadedProgress();
            ValidateUpgradeEffects();
            FleetChecks.ValidatePurchasesAndCompatibility();
            FleetChecks.ValidateSaveRoundTrip();
            FleetChecks.ValidateCatalogExtensions();
            FleetChecks.ValidateFlightCharacteristics();
            FleetChecks.ValidateHandlingModifiers();
            Console.WriteLine("Passed 17 Warm Front endless flight, hangar and fleet checks.");
        }

        private static void ValidateInertialGlide()
        {
            EndlessGlider glider = Launch();
            GlideState start = glider.State;
            GlideState firstTurn = glider.Step(new GlideInput(1f, 0f, false), Vector3.Zero, 0f, Tick);
            Check(firstTurn.Velocity.X > -0.02f && firstTurn.Velocity.X < 0.4f, "Bank input snapped the velocity.");
            Check(firstTurn.Speed > start.Speed - 0.4f, "A single tick removed too much speed.");
            Advance(glider, new GlideInput(0f, 0f, false), 3f);
            Check(glider.State.Position.Z > 60f, "Neutral glide lost forward momentum.");
            Check(glider.State.Position.Y > start.Position.Y - 16f, "Neutral glide sank too quickly.");
            Check(glider.State.IsSpinning == false, "Neutral glide entered a spin.");
        }

        private static void ValidateUnrestrictedTurn()
        {
            EndlessGlider right = Launch();
            EndlessGlider left = Launch();
            GlideInput rightBank = new GlideInput(1f, 0.18f, false);
            GlideInput leftBank = new GlideInput(-1f, 0.18f, false);
            for (int step = 0; step < 480; step++)
            {
                right.Step(rightBank, Vector3.Zero, 0f, Tick);
                left.Step(leftBank, Vector3.Zero, 0f, Tick);
                if (right.State.Forward.Z < -0.5f && right.State.Velocity.Z < -9f)
                {
                    break;
                }
            }

            Check(right.State.Forward.Z < -0.45f && left.State.Forward.Z < -0.45f,
                $"A sustained bank did not turn the aircraft around. {right.State.Forward}");
            Check(right.State.Velocity.Z < -6f && left.State.Velocity.Z < -6f,
                "The aircraft turned visually but retained its forward-only movement.");
            Check(right.State.Position.X > 40f && left.State.Position.X < -40f,
                "Left and right turns did not lead to distinct routes.");
        }

        private static void ValidateTurnCoordination()
        {
            EndlessGlider glider = Launch();
            GlideInput rightTurn = new GlideInput(0.90f, 0.18f, false);
            Advance(glider, rightTurn, 0.15f);
            Check(glider.State.Bank > 0.12f && Math.Abs(glider.State.Forward.X) < 0.04f,
                "The nose yawed before the wings banked.");

            Advance(glider, rightTurn, 2.4f);
            GlideState turn = glider.State;
            Vector3 travel = Vector3.Normalize(new Vector3(turn.Velocity.X, 0f, turn.Velocity.Z));
            Vector3 nose = Vector3.Normalize(new Vector3(turn.Forward.X, 0f, turn.Forward.Z));
            Check(turn.Position.X > 12f && travel.X > 0.5f && Vector3.Dot(travel, nose) > 0.99f,
                "A sustained bank did not coordinate the nose with the curving flight path.");

            glider.Step(new GlideInput(-0.9f, 0.18f, false), Vector3.Zero, 0f, Tick);
            Check(glider.State.Bank > 0.70f && Vector3.Distance(glider.State.Velocity, turn.Velocity) < 0.35f,
                "Reversing the stick snapped the bank or the velocity.");
            Advance(glider, default, 0.85f);
            Check(Math.Abs(glider.State.Bank) < 0.06f, "Centering the stick did not level the roll.");
        }

        private static void ValidateGravityAndFolding()
        {
            EndlessGlider open = Launch();
            EndlessGlider folded = Launch();
            Advance(open, new GlideInput(0f, -0.75f, false), 4f);
            Advance(folded, new GlideInput(0f, -0.75f, true), 4f);
            Check(folded.State.IsFolded && folded.State.Speed > open.State.Speed + 2f,
                $"Folding did not materially speed up the dive. {open.State.Speed:F1}/{folded.State.Speed:F1}");
            Check(folded.State.Position.Y < open.State.Position.Y - 6f, "Folding did not reduce wing lift.");
            Advance(folded, new GlideInput(0f, 0f, false), 1f);
            Check(folded.State.IsFolded == false, "Opening the wings did not complete.");
        }

        private static void ValidateDivingExchange()
        {
            EndlessGlider dive = Launch();
            EndlessGlider neutral = Launch();
            Advance(dive, new GlideInput(0f, -0.75f, false), 3f);
            Advance(neutral, default, 3f);
            Check(dive.State.Forward.Y < -0.48f && dive.State.Position.Y < neutral.State.Position.Y - 25f,
                "Pushing the nose down did not create an effective descent.");
            Check(dive.State.Speed > neutral.State.Speed + 8.5f && dive.State.Position.Z > 60f,
                "The descent did not convert altitude into forward airspeed.");
        }

        private static void ValidateThermalAndWind()
        {
            EndlessGlider calm = Launch();
            EndlessGlider thermal = Launch();
            Advance(calm, new GlideInput(0f, 0f, false), 3.5f);
            Vector3 wind = new Vector3(8f, 0f, 0f);
            for (int step = 0; step < 210; step++)
            {
                thermal.Step(new GlideInput(0f, 0f, false), wind, 0.85f, Tick);
            }

            Check(thermal.State.Position.Y > calm.State.Position.Y + 12f, "Thermal did not supply climbing air.");
            Check(thermal.State.Position.X > calm.State.Position.X + 10f, "Sidewind did not move the glider.");
        }

        private static void ValidateStallAndRecovery()
        {
            EndlessGlider glider = Launch();
            float launchSpeed = glider.State.Speed;
            float launchHeight = glider.State.Position.Y;
            float heightPeak = launchHeight;
            float minimumSpeed = launchSpeed;
            for (int step = 0; step < 480 && glider.State.IsSpinning == false; step++)
            {
                glider.Step(new GlideInput(0.35f, 1f, false), Vector3.Zero, 0f, Tick);
                heightPeak = Math.Max(heightPeak, glider.State.Position.Y);
                minimumSpeed = Math.Min(minimumSpeed, glider.State.Speed);
            }

            Check(heightPeak > launchHeight + 8f, "Pulling up did not create an initial climb.");
            Check(minimumSpeed < launchSpeed - 8f, "Climbing did not trade airspeed for altitude.");
            Check(glider.State.IsSpinning, "Sustained low-speed climb did not develop a spin.");
            Vector3 headingBeforeSpin = glider.State.Forward;
            Advance(glider, new GlideInput(0f, 1f, false), 1.4f);
            Check(glider.State.IsSpinning && Vector3.Dot(headingBeforeSpin, glider.State.Forward) < 0.9f,
                "Holding back did not sustain a rotating spin.");
            Check(glider.State.Velocity.Y < -1f, "Spin did not pull the glider into a descent.");

            Advance(glider, new GlideInput(0f, -1f, false), 3f);
            Check(glider.State.IsSpinning == false && glider.State.Speed > 21f,
                "Opening the wings and lowering the nose did not restore flight.");
        }

        private static void ValidateRecoveryAssist()
        {
            EndlessGlider glider = Launch();
            Check(glider.TryRecover() == false, "Recovery assist started in normal flight.");
            GlideInput climb = new GlideInput(0.35f, 1f, false);
            for (int step = 0; step < 480 && glider.State.IsSpinning == false; step++)
            {
                glider.Step(climb, Vector3.Zero, 0f, Tick);
            }

            Check(glider.State.IsSpinning, "The recovery test never reached a spin.");
            GlideInput conflictingStick = new GlideInput(0.95f, 0.95f, true);
            Advance(glider, conflictingStick, 0.40f);
            GlideState before = glider.State;
            Check(before.IsFolded && glider.TryRecover() && glider.State.IsRecovering,
                "A single request did not start recovery with the wings folded.");
            Check(glider.TryRecover() == false, "A repeated request reset active recovery.");

            GlideState next = glider.Step(conflictingStick, Vector3.Zero, 0f, Tick);
            Check(Vector3.Distance(next.Position, before.Position) < before.Speed * Tick + 0.10f
                && Vector3.Distance(next.Velocity, before.Velocity) < 0.35f,
                "Recovery teleported the glider or added an artificial velocity impulse.");
            Advance(glider, conflictingStick, 0.56f);
            Check(glider.State.IsFolded == false && glider.State.Forward.Y < -0.38f
                && Math.Abs(glider.State.Bank) < 0.6f, "Recovery ignored the failed flight attitude.");

            for (int step = 0; step < 280 && glider.State.IsRecovering; step++)
            {
                glider.Step(default, Vector3.Zero, 0f, Tick);
            }

            GlideState after = glider.State;
            Check(after.IsSpinning == false && after.IsRecovering == false && after.Speed > 23f
                && Math.Abs(after.Bank) < 0.24f && after.Position.Y < before.Position.Y - 3f,
                "One recovery request did not regain airspeed and level the glider during a descent.");
        }

        private static void ValidateFramePartition()
        {
            EndlessGlider fast = Launch();
            EndlessGlider slow = Launch();
            GlideInput input = new GlideInput(0.46f, -0.2f, true);
            for (int frame = 0; frame < 60; frame++)
            {
                fast.Step(input, Vector3.Zero, 0f, Tick);
            }

            for (int frame = 0; frame < 30; frame++)
            {
                slow.Step(input, Vector3.Zero, 0f, Tick * 2f);
            }

            Check(Vector3.Distance(fast.State.Position, slow.State.Position) < 0.03f,
                "Flight changed when render-frame partitions changed.");
        }

        private static void ValidateUpgradeAndLiveryPurchases()
        {
            HangarProgress hangar = new HangarProgress();
            Check(hangar.TryBuyUpgrade(HangarUpgrade.Glide) == false && hangar.TryBuyLivery(1) == false,
                "The hangar accepted a purchase without enough coins.");
            hangar.CompleteRun(500, 273.8f);
            int nextPrice = hangar.GetUpgradePrice(HangarUpgrade.Glide);
            Check(hangar.TryBuyUpgrade(HangarUpgrade.Glide), "An affordable upgrade failed.");
            Check(hangar.Coins == 500 - nextPrice && hangar.Tuning.GlideLevel == 1,
                "The upgrade spent the wrong amount.");
            Check(hangar.TrySelectLivery(2) == false, "An unowned paint job was selected.");
            Check(hangar.TryBuyLivery(1) && hangar.OwnsLivery(1) && hangar.SelectedLivery == 1,
                "Buying a livery did not unlock and select it.");
            Check(hangar.TryBuyLivery(1) == false, "An owned livery was charged twice.");
            int remaining = hangar.Coins;
            hangar.CompleteRun(4, 195f);
            Check(hangar.Coins == remaining + 4 && Math.Abs(hangar.BestDistance - 273.8f) < 0.01f,
                "A shorter run replaced the record or lost its earnings.");
        }

        private static void ValidateLoadedProgress()
        {
            HangarProgress hangar = new HangarProgress(-3, float.NaN, 9, -1, 2, 1 << 20, 4);
            Check(hangar.Coins == 0 && hangar.BestDistance == 0f, "Malformed saves produced invalid balances.");
            Check(hangar.Tuning.GlideLevel == GlideTuning.MaximumLevel && hangar.Tuning.ControlLevel == 0,
                "Malformed upgrade levels exceeded allowed limits.");
            Check(hangar.LiveryMask == 1 && hangar.SelectedLivery == 0,
                "A damaged paint mask lost the default livery.");
            Check(hangar.TryBuyUpgrade(HangarUpgrade.Glide) == false
                && hangar.GetUpgradePrice(HangarUpgrade.Glide) == 0,
                "The hangar charged for a maxed upgrade.");
        }

        private static void ValidateUpgradeEffects()
        {
            Vector3 spawn = new Vector3(0f, 108f, 0f);
            EndlessGlider standard = Launch();
            EndlessGlider responsive = new EndlessGlider(spawn, new GlideTuning(0, 3, 0));
            EndlessGlider folding = new EndlessGlider(spawn, new GlideTuning(0, 0, 3));
            GlideInput maneuver = new GlideInput(0.8f, 0f, true);
            Advance(standard, maneuver, 0.2f);
            Advance(responsive, maneuver, 0.2f);
            Advance(folding, maneuver, 0.2f);
            Check(responsive.State.Bank > standard.State.Bank + 0.08f, "Control upgrades did not improve response.");
            Check(folding.State.WingFold > standard.State.WingFold + 0.06f, "Wing upgrades did not improve folding.");

            EndlessGlider unmodified = Launch();
            EndlessGlider efficient = new EndlessGlider(spawn, new GlideTuning(3, 0, 0));
            Advance(unmodified, default, 8f);
            Advance(efficient, default, 8f);
            Check(efficient.State.Position.Z > unmodified.State.Position.Z + 2f,
                "Glide upgrades did not improve travel per altitude.");
        }

        private static EndlessGlider Launch()
        {
            return new EndlessGlider(new Vector3(0f, 108f, 0f), new GlideTuning(0, 0, 0));
        }

        private static void Advance(EndlessGlider glider, GlideInput input, float duration)
        {
            int steps = (int)Math.Round(duration / Tick);
            for (int step = 0; step < steps; step++)
            {
                glider.Step(input, Vector3.Zero, 0f, Tick);
            }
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
