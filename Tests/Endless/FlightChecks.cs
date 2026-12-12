using System;
using System.Numerics;
using WarmFront.Application.Endless;
using WarmFront.Domain.Endless;
using WarmFront.Presentation.Endless;

namespace WarmFront.EndlessChecks
{
    public static class FlightChecks
    {
        private const float Tick = 1f / 50f;

        public static void Main()
        {
            ValidateForwardCorridor();
            ValidateCentering();
            ValidateSmallInputs();
            ValidateVerticalControl();
            ValidateFolding();
            ValidateFoldDisplay();
            ValidateFoldGesture();
            ValidateShortStick();
            ValidateAir();
            ValidateCoinBoost();
            ValidateStreakWindow();
            ValidateStreakCarry();
            ValidateMissedPickup();
            ValidateReportRecord();
            ValidatePickupChain();
            ValidateSpeedThreshold();
            ValidateSteeringResistance();
            ValidateWingFlex();
            ValidateBoostRecovery();
            ValidateSymmetry();
            ValidateReversal();
            ValidateFixedStepSensitivity();
            ValidateUpgradeAndLiveryPurchases();
            ValidateLoadedProgress();
            ValidateUpgradeEffects();
            FleetChecks.ValidatePurchasesAndCompatibility();
            FleetChecks.ValidateSaveRoundTrip();
            FleetChecks.ValidateCatalogExtensions();
            FleetChecks.ValidateJournalAwards();
            FleetChecks.ValidateFlightCharacteristics();
            FleetChecks.ValidateHandlingModifiers();
            RegionChecks.ValidateRotation();
            RegionChecks.ValidateStreaming();
            DispatchChecks.CheckGlideLoss();
            DispatchChecks.CheckBestGliderLoss();
            DispatchChecks.CheckEnergyExchange();
            DispatchChecks.CheckBirdPass();
            DispatchChecks.CheckElasticLead();
            DispatchChecks.CheckChaseWindow();
            DispatchChecks.CheckMissedChase();
            DispatchChecks.CheckSecondContact();
            DispatchChecks.CheckStationPay();
            DispatchChecks.CheckEmptyFlight();
            DispatchChecks.CheckFallbackDelivery();
            DispatchChecks.CheckDroppedParcel();
            DispatchChecks.CheckRingGeometry();
            DispatchChecks.CheckSpecialOrders();
            DispatchChecks.CheckFragileLoss();
            DispatchChecks.CheckHandoffCard();
            DispatchChecks.CheckJournalAwards();
            DispatchChecks.CheckDailyAndReplay();
            DispatchChecks.CheckThermalCredit();
            DispatchChecks.CheckRepeatCard();
            DispatchChecks.CheckSlowWarning();
            Console.WriteLine("Passed 54 Warm Front flight, dispatch, gesture, hangar and fleet checks.");
        }

        private static void ValidateForwardCorridor()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                FlightTrajectory glider = Launch();
                GlideInput input = new GlideInput(side, 1f, true);
                for (int tick = 0; tick < 3000; tick++)
                {
                    GlideState state = glider.Step(input, new Vector3(side * 4f, 0f, -8f), 1f, Tick);
                    Check(MathF.Abs(state.Forward.X) < 0.00001f && state.Forward.Z > 0.8f &&
                        state.Velocity.Z >= ArcadeFlightDynamics.MinimumSpeed - 0.001f, "Nose left the forward axis.");
                    Check(MathF.Abs(state.Position.X) <= ArcadeFlightDynamics.CorridorHalfWidth + 0.001f &&
                        state.Position.Y <= ArcadeFlightDynamics.Ceiling + 0.1f, "The envelope leaked.");
                }

                Check(side * glider.State.Position.X > 220f && MathF.Abs(glider.State.Velocity.X) < 0.02f,
                    "Outward motion did not settle at the edge.");
                Advance(glider, new GlideInput(-side, -1f, false), 0.5f);
                Check(side * glider.State.Velocity.X < -18f && glider.State.Velocity.Y < -20f,
                    "The edge blocked an inward maneuver.");
            }
        }

        private static void ValidateCentering()
        {
            FlightTrajectory glider = Launch();
            Advance(glider, new GlideInput(1f, 0f, false), 0.8f);
            float x = glider.State.Position.X;
            Check(x > 17f && glider.State.Bank > 0.6f, "Full input did not bank and strafe.");
            Advance(glider, default, 0.85f);
            Check(glider.State.Position.X - x < 4.5f && MathF.Abs(glider.State.Velocity.X) < 0.1f &&
                MathF.Abs(glider.State.Bank) < 0.005f, "Release left excessive drift.");
        }

        private static void ValidateSmallInputs()
        {
            FlightTrajectory glider = Launch();
            Advance(glider, new GlideInput(0.15f, 0f, false), 1f);
            Check(glider.State.Position.X > 2f && glider.State.Position.X < 3.5f,
                "Fine stick control cannot center a pickup.");
        }

        private static void ValidateVerticalControl()
        {
            FlightTrajectory dive = Launch();
            FlightTrajectory climb = Launch();
            Advance(dive, new GlideInput(0f, -1f, false), 2f);
            Advance(climb, new GlideInput(0f, 1f, false), 2f);
            Check(dive.State.Forward.Y < -0.2f && dive.State.Speed > 53f && dive.State.Position.Y < 65f,
                "Dive did not accelerate.");
            Check(climb.State.Forward.Y > 0.2f && climb.State.Speed < 33f && climb.State.Position.Y > 138f,
                "Climb did not exchange speed for height.");
        }

        private static void ValidateFolding()
        {
            FlightTrajectory glider = Launch();
            Advance(glider, new GlideInput(0f, 0f, true), 1.5f);
            Check(glider.State.WingFold == 1f && glider.State.Speed > 46f && glider.State.Velocity.Y < -7f,
                "Fold did not trade lift for speed.");
            Advance(glider, default, 0.65f);
            Check(glider.State.WingFold == 0f && glider.State.Velocity.Y > -3.2f, "Wings did not reopen.");
        }

        private static void ValidateFoldDisplay()
        {
            EndlessRun run = new EndlessRun(new HangarProgress());
            FlightTrajectory glider = Launch();
            run.RecordFlight(glider.State);
            RunFrame folding = run.GetFrame(RunPhase.Flying, isFoldRequested: true);
            Check(folding.IsFoldRequested && run.State.IsFolded == false,
                "The fold control waited for the physical wings before reacting to input.");

            GlideInput fold = new GlideInput(0f, 0f, true);
            for (int i = 0; i < 50; i++)
            {
                run.RecordFlight(glider.Step(fold, Vector3.Zero, 0f, Tick));
            }

            RunFrame opening = run.GetFrame(RunPhase.Flying, isFoldRequested: false);
            Check(opening.IsFoldRequested == false && run.State.IsFolded,
                "The fold control ignored the release while the physical wings were folded.");
        }

        private static void ValidateFoldGesture()
        {
            const float Reach = WingFoldGesture.FoldDistance;
            const float Rim = WingFoldGesture.DialRadius;
            WingFoldGesture gesture = new WingFoldGesture();
            gesture.Begin(240f);
            gesture.Drag(0f, Reach * 2f);
            Check(gesture.IsFolded == false && gesture.ExtraTravel == 0f, "Climbing folded the wings.");
            for (int side = -1; side <= 1; side += 2)
            {
                gesture.Drag(side * Reach * 2f, -Reach);
                Check(gesture.IsFolded == false && gesture.ExtraTravel == 0f, "A long bank triggered a fold.");
            }

            gesture.Drag(0f, -Rim);
            Check(gesture.IsFolded == false, "A full dive folded the wings inside the dial.");
            gesture.Drag(0f, -Reach);
            Check(gesture.IsFolded && gesture.ExtraTravel + WingFoldGesture.GripTravel == Reach,
                "The grip did not follow the finger to the fold mark.");
            gesture.Drag(Reach, -Reach);
            Check(gesture.IsFolded, "Banking released the wings during a folded dive.");
            gesture.Drag(0f, -Rim);
            Check(gesture.IsFolded, "Finger jitter at the rim released the wings.");
            gesture.Drag(0f, -WingFoldGesture.GripTravel);
            Check(gesture.IsFolded == false, "Pulling back into the dial did not open the wings.");
            gesture.Drag(0f, -Rim);
            Check(gesture.IsFolded == false, "A return to the rim retriggered the fold.");
            gesture.Drag(0f, -Reach * 3f);
            Check(gesture.IsFolded && gesture.ExtraTravel + WingFoldGesture.GripTravel == Reach,
                "Long downward travel did not stop at the fold mark.");
            gesture.Release();
            Check(gesture.IsFolded == false && gesture.ExtraTravel == 0f, "The fold persisted after release.");
        }

        private static void ValidateShortStick()
        {
            const float Room = 64f;
            WingFoldGesture gesture = new WingFoldGesture();
            gesture.Begin(Room);
            float rim = WingFoldGesture.DialRadius * gesture.Scale;
            float reach = WingFoldGesture.FoldDistance * gesture.Scale;
            Check(gesture.Scale < 1f && reach < Room && reach > rim, "The lower fold mark is unreachable.");
            gesture.Drag(0f, -rim);
            Check(gesture.IsFolded == false, "The compact dial lost its normal dive range.");
            gesture.Drag(0f, -reach - 1f);
            Check(gesture.IsFolded, "The fold gesture did not adapt to the bottom edge.");
            gesture.Begin(300f);
            Check(gesture.IsFolded == false && gesture.Scale == 1f && gesture.ExtraTravel == 0f,
                "A new press inherited the previous gesture.");
        }

        private static void ValidateAir()
        {
            FlightTrajectory open = Launch();
            FlightTrajectory folded = Launch();
            Advance(open, default, 2f, 1f);
            Advance(folded, new GlideInput(0f, 0f, true), 2f, 1f);
            Check(open.State.Position.Y > folded.State.Position.Y + 20f && open.State.Position.Y > 125f,
                "Thermals should lift the extended wing more.");
            FlightTrajectory stillAir = Launch();
            Advance(stillAir, default, 2f, 1f);
            float exitSpeed = open.State.Speed;
            for (int i = 0; i < 100; i++)
            {
                open.Step(default, new Vector3(-3f, 0f, 4f), 0f, Tick);
                stillAir.Step(default, Vector3.Zero, 0f, Tick);
            }

            Check(open.State.Position.X == 0f && open.State.Speed > stillAir.State.Speed,
                "A tailwind did not extend the glide along the neutral course.");
            Check(open.State.Speed < exitSpeed, "Speed did not decay after leaving the thermal.");
        }

        private static void ValidateCoinBoost()
        {
            EndlessRun run = new EndlessRun(new HangarProgress());
            for (int i = 1; i < CoinStreak.Target; i++)
            {
                run.ReceivePickups(1, 0.21f);
                Check(run.Boost == 0f && run.PickupChain == i, "An incomplete trail triggered a boost.");
            }

            run.ReceivePickups(1, Tick);
            Check(run.Boost == 1f && run.Coins == 6, "The sixth pickup did not start a boost.");
            FlightTrajectory glider = Launch();
            for (int i = 0; i < 50; i++)
            {
                glider.Step(default, Vector3.Zero, 0f, Tick, run.Boost);
                run.ReceivePickups(0, Tick);
            }

            Check(glider.State.Speed > 53f && glider.State.Pressure.Intensity > 0.5f,
                "The boost did not build airspeed and pressure.");
            run.ReceivePickups(CoinStreak.Target + 1, Tick);
            Check(run.Boost == 1f && run.Coins == 13, "Multi-pickup missed a boost threshold.");
            run.ReceivePickups(0, CoinStreak.BoostDuration);
            Check(run.Boost == 0f, "Boost did not expire.");
        }

        private static void ValidateStreakWindow()
        {
            EndlessRun run = new EndlessRun(new HangarProgress());
            run.ReceivePickups(5, Tick);
            run.ReceivePickups(0, CoinStreak.MaximumGap + Tick);
            Check(run.GetFrame(RunPhase.Flying).StreakCount == 0, "Expired streak lamps stayed lit.");
            run.ReceivePickups(1, Tick);
            Check(run.Coins == 6 && run.Boost == 0f, "Unrelated pickups triggered a boost.");
            for (int i = 1; i < CoinStreak.Target; i++)
            {
                run.ReceivePickups(1, CoinStreak.MaximumGap);
            }

            Check(run.Coins == 11 && run.Boost == 1f, "A streak at the time limit did not give a boost.");
        }

        private static void ValidateStreakCarry()
        {
            EndlessRun run = new EndlessRun(new HangarProgress());
            run.ReceivePickups(7, Tick);
            RunFrame frame = run.GetFrame(RunPhase.Flying);
            Check(frame.BoostSeconds == 3f && frame.StreakCount == 1, "The extra pickup was lost.");
            run.ReceivePickups(0, 0.5f);
            RunFrame paused = run.GetFrame(RunPhase.Paused);
            float window = (CoinStreak.MaximumGap - 0.5f) / CoinStreak.MaximumGap;
            Check(paused.BoostSeconds == 2.5f && paused.StreakWindow == window, "Pause changed streak timers.");
            run.ReceivePickups(5, 0.3f);
            RunFrame refreshed = run.GetFrame(RunPhase.Flying);
            Check(refreshed.BoostSeconds == 3f && refreshed.StreakCount == 0, "The streak did not refresh.");
            run.ReceivePickups(0, 3f);
            Check(run.Boost == 0f && run.Coins == 12, "Boost expiry changed the wallet.");
        }

        private static void ValidateMissedPickup()
        {
            EndlessRun run = new EndlessRun(new HangarProgress());
            run.ReceivePickups(5, Tick);
            for (int tick = 0; tick < 125; tick++)
            {
                run.ReceivePickups(0, Tick);
            }

            Check(run.PickupChain == 5 && run.Boost == 0f, "A gap between coin rows cleared the lamps.");
            run.ReceivePickups(1, Tick);
            Check(run.PickupChain == 6 && run.Boost == 1f, "A missed coin prevented a valid six-coin boost.");
        }

        private static void ValidateReportRecord()
        {
            HangarProgress progress = new HangarProgress(20, 200f);
            EndlessRun run = new EndlessRun(progress);
            FlightTrajectory glider = Launch();
            Advance(glider, default, 6f);
            run.RecordFlight(glider.State);
            run.ReceivePickups(7, Tick);
            run.Finish();
            run.Finish();
            RunFrame report = run.GetFrame(RunPhase.Crashed);
            Check(report.IsNewRecord && report.Coins == 27 && report.RunCoins == 7, "Incorrect record payout.");
            EndlessRun next = new EndlessRun(progress);
            next.RecordFlight(glider.State);
            next.Finish();
            Check(next.GetFrame(RunPhase.Crashed).IsNewRecord == false, "A tie was marked as a new record.");
        }

        private static void ValidatePickupChain()
        {
            EndlessRun run = new EndlessRun(new HangarProgress());
            run.ReceivePickups(4, Tick);
            run.ReceivePickups(2, 0.3f);
            Check(run.PickupChain == 6 && run.Boost == 1f, "Boost activation broke the ascending coin phrase.");
            run.ReceivePickups(1, 0.25f);
            Check(run.PickupChain == 7 && run.GetFrame(RunPhase.Flying).StreakCount == 1,
                "The continuous sound sequence lost the seventh pickup.");
            run.ReceivePickups(1, CoinStreak.MaximumGap + Tick);
            Check(run.PickupChain == 1 && run.Boost > 0f, "The pitch did not reset during an active boost.");
            run.ReceivePickups(0, CoinStreak.MaximumGap + Tick);
            Check(run.PickupChain == 0 && run.Coins == 8, "An expired phrase changed the wallet.");
        }

        private static void ValidateSpeedThreshold()
        {
            FlightPressure air = default;
            air = air.Advance(204f / 3.6f, 0f, 0f, 1f);
            Check(air.Intensity == 0f, "The flight effect started below the threshold.");
            air = air.Advance(212f / 3.6f, 0f, 0f, Tick);
            Check(air.Intensity > 0f && air.Intensity < 0.12f, "The effect jumped at the threshold.");
            air = air.Advance(220f / 3.6f, 0f, 0f, 0.3f);
            Check(air.Intensity > 0.4f && air.Intensity < 0.6f, "Moderate speed saturated the effect.");
            air = air.Advance(80f, 1f, 0f, 0.35f);
            Check(air.Intensity > 0.96f && air.Intensity <= 1f, "Combined pressure exceeded the envelope.");
            air = air.Advance(40f, 0f, 0f, Tick);
            Check(air.Intensity > 0.8f, "The effect snapped off.");
            FlightTrajectory dive = Launch();
            Advance(dive, new GlideInput(0f, -1f, true), 2f);
            Check(dive.State.Pressure.Intensity > 0.55f, "A dive without coins never produced airflow.");
        }

        private static void ValidateSteeringResistance()
        {
            for (int sign = -1; sign <= 1; sign += 2)
            {
                FlightTrajectory light = Launch();
                FlightTrajectory fast = Launch();
                GlideInput input = new GlideInput(sign, sign, false);
                for (int step = 0; step < 32; step++)
                {
                    GlideInput command = default;
                    if (step >= 24)
                    {
                        command = input;
                    }

                    light.Step(command, Vector3.Zero, 0f, Tick);
                    fast.Step(command, Vector3.Zero, 0f, Tick, 1f);
                }

                GlideState cruise = light.State;
                GlideState rush = fast.State;
                Check(rush.Speed > cruise.Speed && MathF.Abs(rush.Bank) < MathF.Abs(cruise.Bank) * 0.82f,
                    "The boosted aircraft did not prefer forward travel.");
                Check(sign * rush.Velocity.X > 7f && sign * rush.Velocity.X < sign * cruise.Velocity.X &&
                    sign * rush.Velocity.Y > 3f && sign * rush.Velocity.Y < sign * cruise.Velocity.Y,
                    "Pressure must slow steering on both axes while preserving control.");
            }
        }

        private static void ValidateWingFlex()
        {
            FlightPressure air = default;
            float peak = 0f;
            float trough = 0f;
            for (int i = 0; i < 100; i++)
            {
                air = air.Advance(75f, 0f, 0f, Tick);
                peak = Math.Max(peak, air.TipBend.X);
                trough = Math.Min(trough, air.TipBend.X);
                Check(Math.Abs(air.TipBend.X) < 0.15f && Math.Abs(air.TipBend.Y) < 0.15f,
                    "Wing vibration became too strong.");
            }

            Check(peak > 0.07f && trough < -0.07f, "The open tips did not oscillate.");
            Check(air.Advance(75f, 0f, 1f, Tick).TipBend == Vector2.Zero, "A folded wing kept shaking.");
        }

        private static void ValidateBoostRecovery()
        {
            FlightTrajectory flight = Launch();
            for (int i = 0; i < 40; i++)
            {
                flight.Step(default, Vector3.Zero, 0f, Tick, 1f);
            }

            Advance(flight, default, 3f);
            Check(flight.State.Pressure.Intensity == 0f && flight.State.Pressure.TipBend == Vector2.Zero,
                "Pressure or flex persisted after decelerating.");
            Advance(flight, new GlideInput(1f, 0f, false), 0.25f);
            Check(flight.State.Bank > 0.6f, "The controls stayed heavy after slowing.");
        }

        private static void ValidateSymmetry()
        {
            FlightTrajectory port = Launch();
            FlightTrajectory starboard = Launch();
            Advance(port, new GlideInput(-0.74f, 0.5f, false), 1.2f);
            Advance(starboard, new GlideInput(0.74f, 0.5f, false), 1.2f);
            Check(MathF.Abs(port.State.Position.X + starboard.State.Position.X) < 0.001f &&
                MathF.Abs(port.State.Bank + starboard.State.Bank) < 0.001f, "The two banks are asymmetric.");
        }

        private static void ValidateReversal()
        {
            FlightTrajectory glider = Launch();
            Advance(glider, new GlideInput(-1f, 0f, false), 1f);
            GlideInput opposite = new GlideInput(1f, 0f, false);
            GlideState first = glider.Step(opposite, Vector3.Zero, 0f, Tick);
            Check(first.Bank < -0.45f && first.Velocity.X < -18f, "Changing direction snapped the pose.");
            Advance(glider, opposite, 0.25f);
            Check(glider.State.Bank > 0.5f && glider.State.Velocity.X > 20f, "Reversal felt delayed.");
        }

        private static void ValidateFixedStepSensitivity()
        {
            FlightTrajectory normal = Launch();
            FlightTrajectory finer = Launch();
            GlideInput input = new GlideInput(0.75f, -0.3f, true);
            for (int step = 0; step < 50; step++)
            {
                normal.Step(input, Vector3.Zero, 0f, Tick);
            }

            for (int step = 0; step < 100; step++)
            {
                finer.Step(input, Vector3.Zero, 0f, Tick * 0.5f);
            }

            Check(Vector3.Distance(normal.State.Position, finer.State.Position) < 0.75f &&
                MathF.Abs(normal.State.Speed - finer.State.Speed) < 0.5f,
                "Flight forces were too sensitive to realistic fixed step sizes.");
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
            FlightTrajectory standard = Launch();
            FlightTrajectory responsive = new FlightTrajectory(spawn, new GlideTuning(0, 3, 0));
            FlightTrajectory folding = new FlightTrajectory(spawn, new GlideTuning(0, 0, 3));
            GlideInput maneuver = new GlideInput(0.8f, 0f, true);
            Advance(standard, maneuver, 0.24f);
            Advance(responsive, maneuver, 0.24f);
            Advance(folding, maneuver, 0.24f);
            Check(responsive.State.Bank > standard.State.Bank + 0.025f, "Control upgrades did not improve response.");
            Check(folding.State.WingFold > standard.State.WingFold + 0.06f, "Wing upgrades did not improve folding.");

            FlightTrajectory unmodified = Launch();
            FlightTrajectory efficient = new FlightTrajectory(spawn, new GlideTuning(3, 0, 0));
            Advance(unmodified, default, 8f);
            Advance(efficient, default, 8f);
            float efficientLoss = spawn.Y - efficient.State.Position.Y;
            float standardLoss = spawn.Y - unmodified.State.Position.Y;
            Check(efficientLoss > 0f && efficientLoss < standardLoss * 0.70f &&
                efficient.State.Position.Z > unmodified.State.Position.Z * 0.9f,
                "Glide upgrades did not improve altitude retention over a comparable distance.");
        }

        private static FlightTrajectory Launch(float lateralPosition = 0f)
        {
            return new FlightTrajectory(new Vector3(lateralPosition, 108f, 0f), new GlideTuning(0, 0, 0));
        }

        private static void Advance(FlightTrajectory glider, GlideInput input, float duration, float thermal = 0f)
        {
            int steps = (int)Math.Round(duration / Tick);
            for (int step = 0; step < steps; step++)
            {
                glider.Step(input, Vector3.Zero, thermal, Tick);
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
