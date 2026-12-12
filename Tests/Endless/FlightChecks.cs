using System;
using System.Numerics;
using WarmFront.Application.Endless;
using WarmFront.Domain.Endless;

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
            ValidateAir();
            ValidateCoinBoost();
            ValidateStreakWindow();
            ValidateStreakCarry();
            ValidatePickupChain();
            ValidateSymmetry();
            ValidateReversal();
            ValidateFixedStepSensitivity();
            ValidateUpgradeAndLiveryPurchases();
            ValidateLoadedProgress();
            ValidateUpgradeEffects();
            FleetChecks.ValidatePurchasesAndCompatibility();
            FleetChecks.ValidateSaveRoundTrip();
            FleetChecks.ValidateCatalogExtensions();
            FleetChecks.ValidateFlightCharacteristics();
            FleetChecks.ValidateHandlingModifiers();
            Console.WriteLine("Passed 21 Warm Front endless flight, hangar and fleet checks.");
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

        private static void ValidateAir()
        {
            FlightTrajectory open = Launch();
            FlightTrajectory folded = Launch();
            Advance(open, default, 2f, 1f);
            Advance(folded, new GlideInput(0f, 0f, true), 2f, 1f);
            Check(open.State.Position.Y > folded.State.Position.Y + 20f && open.State.Position.Y > 125f,
                "Thermals should lift the extended wing more.");
            for (int i = 0; i < 100; i++)
            {
                open.Step(default, new Vector3(-3f, 0f, 4f), 0f, Tick);
            }

            Check(open.State.Position.X == 0f && open.State.Speed > 42f, "Wind deflected the neutral course.");
        }

        private static void ValidateCoinBoost()
        {
            EndlessRun run = new EndlessRun(new HangarProgress());
            run.ReceivePickups(2, Tick);
            Check(run.Boost == 0f, "Two pickups triggered a boost.");
            run.ReceivePickups(1, Tick);
            Check(run.Boost == 1f && run.Coins == 3, "The third pickup did not start a boost.");
            FlightTrajectory glider = Launch();
            for (int i = 0; i < 50; i++)
            {
                glider.Step(default, Vector3.Zero, 0f, Tick, run.Boost);
                run.ReceivePickups(0, Tick);
            }

            Check(glider.State.Speed > 45f, "Boost had no effect on velocity.");
            run.ReceivePickups(4, Tick);
            Check(run.Boost == 1f && run.Coins == 7, "Multi-pickup missed a boost threshold.");
            run.ReceivePickups(0, 3f);
            Check(run.Boost == 0f, "Boost did not expire.");
        }

        private static void ValidateStreakWindow()
        {
            EndlessRun run = new EndlessRun(new HangarProgress());
            run.ReceivePickups(1, Tick);
            Check(run.Boost == 0f && run.GetFrame(RunPhase.Flying).StreakCount == 1, "The first coin gave a boost.");
            run.ReceivePickups(1, 0.4f);
            run.ReceivePickups(0, 1.1f);
            Check(run.GetFrame(RunPhase.Flying).StreakCount == 0, "Expired streak lamps stayed lit.");
            run.ReceivePickups(1, Tick);
            Check(run.Coins == 3 && run.Boost == 0f, "Three unrelated pickups triggered a boost.");
            run.ReceivePickups(1, CoinStreak.MaximumGap);
            run.ReceivePickups(1, CoinStreak.MaximumGap);
            Check(run.Coins == 5 && run.Boost == 1f, "A streak at the time limit did not give a boost.");
        }

        private static void ValidateStreakCarry()
        {
            EndlessRun run = new EndlessRun(new HangarProgress());
            run.ReceivePickups(4, Tick);
            RunFrame frame = run.GetFrame(RunPhase.Flying);
            Check(frame.BoostSeconds == 3f && frame.StreakCount == 1, "The extra pickup was lost.");
            run.ReceivePickups(0, 0.5f);
            RunFrame paused = run.GetFrame(RunPhase.Paused);
            Check(paused.BoostSeconds == 2.5f && paused.StreakWindow == 0.5f, "Pause changed streak timers.");
            run.ReceivePickups(2, 0.3f);
            RunFrame refreshed = run.GetFrame(RunPhase.Flying);
            Check(refreshed.BoostSeconds == 3f && refreshed.StreakCount == 0, "The streak did not refresh.");
            run.ReceivePickups(0, 3f);
            Check(run.Boost == 0f && run.Coins == 6, "Boost expiry changed the wallet.");
        }

        private static void ValidatePickupChain()
        {
            EndlessRun run = new EndlessRun(new HangarProgress());
            run.ReceivePickups(2, Tick);
            run.ReceivePickups(2, 0.3f);
            Check(run.PickupChain == 4 && run.Boost == 1f, "Boost activation broke the ascending coin phrase.");
            run.ReceivePickups(3, 0.25f);
            Check(run.PickupChain == 7 && run.GetFrame(RunPhase.Flying).StreakCount == 1,
                "The continuous sound sequence lost the fourth or seventh pickup.");
            run.ReceivePickups(1, CoinStreak.MaximumGap + Tick);
            Check(run.PickupChain == 1 && run.Boost > 0f, "The pitch did not reset during an active boost.");
            run.ReceivePickups(0, 2f);
            Check(run.PickupChain == 0 && run.Coins == 8, "An expired phrase changed the wallet.");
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
