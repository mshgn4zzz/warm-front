using System;
using System.Numerics;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessChecks
{
    public static class FlightChecks
    {
        private const float Tick = 1f / 50f;

        public static void Main()
        {
            ValidateInertialGlide();
            ValidateForwardCorridor();
            ValidateTurnCoordination();
            ValidateGravityAndFolding();
            ValidateDivingExchange();
            ValidateThermalAndWind();
            ValidateStallAndRecovery();
            ValidateRecoveryAssist();
            ValidateFoldedHighAngleStall();
            ValidateFixedStepSensitivity();
            ValidateUpgradeAndLiveryPurchases();
            ValidateLoadedProgress();
            ValidateUpgradeEffects();
            FleetChecks.ValidatePurchasesAndCompatibility();
            FleetChecks.ValidateSaveRoundTrip();
            FleetChecks.ValidateCatalogExtensions();
            FleetChecks.ValidateFlightCharacteristics();
            FleetChecks.ValidateHandlingModifiers();
            Console.WriteLine("Passed 18 Warm Front endless flight, hangar and fleet checks.");
        }

        private static void ValidateInertialGlide()
        {
            FlightTrajectory glider = Launch();
            GlideState start = glider.State;
            GlideState firstTurn = glider.Step(new GlideInput(1f, 0f, false), Vector3.Zero, 0f, Tick);
            Check(firstTurn.Velocity.X > -0.02f && firstTurn.Velocity.X < 0.4f, "Bank input snapped the velocity.");
            Check(firstTurn.Speed > start.Speed - 0.4f, "A single tick removed too much speed.");
            Advance(glider, new GlideInput(0f, 0f, false), 3f);
            Check(glider.State.Position.Z > 60f, "Neutral glide lost forward momentum.");
            Check(glider.State.Position.Y > start.Position.Y - 16f, "Neutral glide sank too quickly.");
            Check(glider.State.IsSpinning == false, "Neutral glide entered a spin.");
        }

        private static void ValidateForwardCorridor()
        {
            ValidateCorridorDirection(1f);
            ValidateCorridorDirection(-1f);
        }

        private static void ValidateCorridorDirection(float side)
        {
            FlightTrajectory glider = Launch();
            GlideInput steer = new GlideInput(side, 0f, false);
            Vector3 wind = new Vector3(side * 2.7f, 0f, 1.9f);
            float farthest = 0f;
            for (int step = 0; step < 3000; step++)
            {
                GlideState state = glider.Step(steer, wind, 0.13f, Tick);
                farthest = Math.Max(farthest, state.Position.X * side);
                Check(state.Velocity.Z > 0f && state.Forward.Z > 0f, "Held steering turned the glider backwards.");
                Check(MathF.Abs(ReadCourse(state)) < ArcadeFlightDynamics.MaximumCourseAngle + 0.045f,
                    "Held steering exceeded the usable course angle.");
                if (step == 299)
                {
                    Check(farthest > 94f, "The side lanes could not be reached in time.");
                }
            }

            Check(farthest > 250f && farthest < ArcadeFlightDynamics.CorridorHalfWidth,
                "The corridor made side routes unreachable or allowed the glider to leave.");
            float edgePosition = glider.State.Position.X * side;
            Advance(glider, default, 2f, 0.13f);
            Check(glider.State.Position.X * side < edgePosition - 2f && glider.State.Velocity.Z > 0f,
                "Releasing steering near the edge did not guide the glider back toward the course.");
        }

        private static void ValidateTurnCoordination()
        {
            FlightTrajectory glider = Launch();
            GlideInput rightTurn = new GlideInput(1f, 0.18f, false);
            Advance(glider, rightTurn, 0.20f);
            float firstCourse = ReadCourse(glider.State);
            Check(glider.State.Bank > 0.15f && glider.State.Bank < 0.45f &&
                firstCourse > 0.045f && firstCourse < 0.15f,
                "Bank and course did not start responding gradually.");

            Advance(glider, rightTurn, 0.66f);
            float middleCourse = ReadCourse(glider.State);
            Check(middleCourse > 0.35f && middleCourse < 0.49f,
                "The course did not build at a manageable rate.");

            Advance(glider, rightTurn, 1.14f);
            GlideState turn = glider.State;
            Vector3 travel = Vector3.Normalize(new Vector3(turn.Velocity.X, 0f, turn.Velocity.Z));
            Vector3 nose = Vector3.Normalize(new Vector3(turn.Forward.X, 0f, turn.Forward.Z));
            Check(ReadCourse(turn) > ArcadeFlightDynamics.MaximumCourseAngle * 0.9f &&
                turn.Position.X > 26f && Vector3.Dot(travel, nose) > 0.99f,
                "The turn did not settle into a coordinated diagonal flight path.");

            FlightTrajectory adjustment = Launch();
            Advance(adjustment, new GlideInput(0.32f, 0f, false), 2f);
            float adjustmentCourse = ReadCourse(adjustment.State);
            Check(adjustmentCourse > 0.17f && adjustmentCourse < 0.24f,
                "Small stick inputs did not produce precise analog adjustments.");

            GlideInput leftTurn = new GlideInput(-1f, 0.18f, false);
            glider.Step(leftTurn, Vector3.Zero, 0f, Tick);
            float velocityStep = Vector3.Distance(glider.State.Velocity, turn.Velocity);
            Check(MathF.Abs(glider.State.Bank - turn.Bank) < 0.08f && velocityStep < turn.Speed * Tick * 0.7f,
                "Reversing the stick snapped the bank or the velocity.");
            Advance(glider, leftTurn, 2f);
            Check(ReadCourse(glider.State) < -0.35f && glider.State.Velocity.Z > 0f,
                "An S-turn did not reach the opposite route.");

            Advance(glider, default, 2f);
            Check(MathF.Abs(ReadCourse(glider.State)) < 0.035f && MathF.Abs(glider.State.Bank) < 0.045f,
                "Centering the stick did not level the roll and course.");
        }

        private static void ValidateGravityAndFolding()
        {
            FlightTrajectory open = Launch();
            FlightTrajectory folded = Launch();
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
            FlightTrajectory dive = Launch();
            FlightTrajectory neutral = Launch();
            Advance(dive, new GlideInput(0f, -0.75f, false), 3.4f);
            Advance(neutral, default, 3.4f);
            Check(dive.State.Forward.Y < -0.48f && dive.State.Position.Y < neutral.State.Position.Y - 25f,
                "Pushing the nose down did not create an effective descent.");
            Check(dive.State.Speed > neutral.State.Speed + 8.5f && dive.State.Position.Z > 60f,
                "The descent did not convert altitude into forward airspeed.");
        }

        private static void ValidateThermalAndWind()
        {
            FlightTrajectory calm = Launch();
            FlightTrajectory thermal = Launch();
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
            FlightTrajectory glider = Launch(270f);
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
            GlideInput spin = new GlideInput(1f, 1f, false);
            for (int step = 0; step < 70; step++)
            {
                GlideState state = glider.Step(spin, Vector3.Zero, 0f, Tick);
                Check(state.Velocity.Z > 0f && state.Forward.Z > 0f &&
                    MathF.Abs(state.Position.X) < ArcadeFlightDynamics.CorridorHalfWidth,
                    "A spin let the glider fly backwards or escape the corridor.");
            }

            Check(glider.State.IsSpinning && Vector3.Dot(headingBeforeSpin, glider.State.Forward) < 0.9f,
                "Holding back did not sustain a rotating spin.");
            Check(glider.State.Velocity.Y < -1f, "Spin did not pull the glider into a descent.");

            Advance(glider, new GlideInput(0f, -1f, false), 3f);
            Check(glider.State.IsSpinning == false && glider.State.Speed > 21f,
                "Opening the wings and lowering the nose did not restore flight.");
        }

        private static void ValidateRecoveryAssist()
        {
            FlightTrajectory glider = Launch();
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

        private static void ValidateFoldedHighAngleStall()
        {
            const float Thermal = 0.8f;

            FlightTrajectory glider = Launch();
            GlideInput foldedClimb = new GlideInput(0f, 1f, true);
            Advance(glider, new GlideInput(0f, -1f, false), 0.38f, Thermal);
            Advance(glider, foldedClimb, 0.68f, Thermal);
            GlideState warning = glider.State;
            Check(warning.IsFolded && warning.Speed > 30f && warning.Stall01 > 0.55f,
                "A sharp pull-up with folded wings did not warn above the low-speed stall range.");

            Advance(glider, foldedClimb, 0.52f, Thermal);
            Check(glider.State.IsSpinning && glider.TryRecover(),
                "Sustained high-angle airflow separation did not lead to a recoverable spin.");
            Advance(glider, foldedClimb, 0.42f, Thermal);
            Check(glider.State.IsFolded == false, "Recovery did not open the wings before returning control.");
            Advance(glider, default, 1f, Thermal);
            Check(glider.State.IsSpinning == false && glider.State.IsRecovering == false,
                "Recovery did not regain control after a folded high-angle stall.");

            FlightTrajectory cruise = Launch();
            Advance(cruise, new GlideInput(0f, 0f, true), 2f, Thermal);
            Check(cruise.State.IsFolded && cruise.State.Stall01 < 0.42f && cruise.State.IsSpinning == false,
                "Folding in a neutral glide caused a stall without a high-angle maneuver.");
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
            Check(responsive.State.Bank > standard.State.Bank + 0.08f, "Control upgrades did not improve response.");
            Check(folding.State.WingFold > standard.State.WingFold + 0.06f, "Wing upgrades did not improve folding.");

            FlightTrajectory unmodified = Launch();
            FlightTrajectory efficient = new FlightTrajectory(spawn, new GlideTuning(3, 0, 0));
            Advance(unmodified, default, 8f);
            Advance(efficient, default, 8f);
            float efficientLoss = spawn.Y - efficient.State.Position.Y;
            float standardLoss = spawn.Y - unmodified.State.Position.Y;
            Check(efficientLoss > 0f && efficientLoss < standardLoss * 0.65f &&
                efficient.State.Position.Z > unmodified.State.Position.Z * 0.9f,
                "Glide upgrades did not improve altitude retention over a comparable distance.");
        }

        private static float ReadCourse(GlideState state)
        {
            return MathF.Atan2(state.Velocity.X, state.Velocity.Z);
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
