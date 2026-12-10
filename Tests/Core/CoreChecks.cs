using System;
using System.Numerics;
using WarmFront.Application;
using WarmFront.Domain;

namespace WarmFront.CoreChecks
{
    public class CoreChecks
    {
        public static void Main()
        {
            CoreChecks checks = new();
            checks.CheckDiveTradesAltitudeForSpeed();
            checks.CheckWingsChangeSpeedAndLift();
            checks.CheckGateAwardAndExactFinish();
            checks.CheckMissCannotScore();
            checks.CheckPauseFreezesSimulation();
            checks.CheckObstacleStopsRace();
            checks.CheckBestTimePersistsOnlyWhenLower();
            Console.WriteLine("Passed 7 Warm Front core checks.");
        }

        private void CheckDiveTradesAltitudeForSpeed()
        {
            FlightDynamics flight = new();
            FlightState initial = flight.Launch(new Vector3(0f, 50f, 0f));
            FlightState dive = flight.Step(initial, new FlightControl(0f, 1f, false), 0f, 2f);
            FlightState climb = flight.Step(initial, new FlightControl(0f, -1f, false), 0f, 2f);
            Expect(dive.Speed > initial.Speed && dive.Position.Y < initial.Position.Y, "Dive energy transfer.");
            Expect(climb.Speed < initial.Speed && climb.Position.Y > initial.Position.Y, "Climb energy transfer.");
        }

        private void CheckWingsChangeSpeedAndLift()
        {
            FlightDynamics flight = new();
            FlightState initial = flight.Launch(new Vector3(0f, 50f, 0f));
            ThermalVolume thermal = new(initial.Position, new Vector3(12f), 1f);
            float lift = thermal.Sample(initial.Position);
            FlightState open = flight.Step(initial, new FlightControl(0f, 0f, false), lift, 1f);
            FlightState folded = flight.Step(initial, new FlightControl(0f, 0f, true), lift, 1f);
            Expect(open.Velocity.Y > 0f && open.Position.Y > initial.Position.Y, "Open wings catch thermals.");
            Expect(folded.IsFolded && folded.Velocity.Y < 0f && folded.Speed > open.Speed, "Folding trades lift.");
            Expect(thermal.Sample(initial.Position + new Vector3(20f, 0f, 0f)) == 0f, "Lift volume boundary.");
        }

        private void CheckGateAwardAndExactFinish()
        {
            FlightSession run = CreateSession(0f, new ClearCourse(), new MemoryRecords());
            run.Begin();
            run.Advance(new FlightControl(0f, 0f, false), 2f);
            Expect(run.Phase == FlightPhase.Finished && run.GatesPassed == 2, "All gates counted in order.");
            Expect(MathF.Abs(run.State.Position.Z - 31f) < 0.0001f, "Finish at the crossing.");
            Expect(MathF.Abs(run.Seconds - 31f / 30f) < 0.0001f, "Finish time interpolates within a step.");
        }

        private void CheckMissCannotScore()
        {
            FlightSession run = CreateSession(25f, new ClearCourse(), new MemoryRecords());
            run.Begin();
            run.Advance(new FlightControl(0f, 0f, false), 2f);
            Expect(run.Phase == FlightPhase.MissedGate && run.GatesPassed == 0, "Opening is required.");
            Expect(run.BestSeconds == 0f, "A missed gate cannot save a record.");
        }

        private void CheckPauseFreezesSimulation()
        {
            FlightSession run = CreateSession(0f, new ClearCourse(), new MemoryRecords());
            FlightControl control = new(0f, 0f, false);
            run.Begin();
            run.Advance(control, 0.10f);
            run.Pause();
            Vector3 position = run.State.Position;
            float seconds = run.Seconds;
            run.Advance(control, 0.50f);
            Expect(run.Phase == FlightPhase.Paused && run.Seconds == seconds, "Pause freezes timer.");
            Expect(run.State.Position == position, "Pause freezes movement.");
            run.Resume();
            run.Advance(control, 2f);
            Expect(run.Phase == FlightPhase.Finished, "Resume continues the same race.");
        }

        private void CheckObstacleStopsRace()
        {
            FlightSession run = CreateSession(0f, new BlockedCourse(), new MemoryRecords());
            run.Begin();
            run.Advance(new FlightControl(0f, 0f, false), 2f);
            Expect(run.Phase == FlightPhase.Crashed && run.State.Position.Z < 4f, "Sweep prevents penetration.");
            Expect(run.GatesPassed == 0 && run.BestSeconds == 0f, "Crash cannot score.");
            run.Begin();
            Expect(run.Phase == FlightPhase.Racing && run.Seconds == 0f, "Restart resets collision state.");
        }

        private void CheckBestTimePersistsOnlyWhenLower()
        {
            MemoryRecords records = new();
            FlightSession first = CreateSession(0f, new ClearCourse(), records);
            first.Begin();
            first.Advance(new FlightControl(0f, 0f, true), 2f);
            float record = first.BestSeconds;
            Expect(first.IsNewBest && record > 0f, "First flight records a result.");

            FlightSession second = CreateSession(0f, new ClearCourse(), records);
            second.Begin();
            second.Advance(new FlightControl(0f, 0f, false), 2f);
            Expect(second.Phase == FlightPhase.Finished, "Slower run still finishes.");
            Expect(second.IsNewBest == false && second.BestSeconds == record, "Slow finish keeps previous record.");
        }

        private FlightSession CreateSession(float gateOffset, IRaceObstacles obstacles, IRaceRecords records)
        {
            RouteGate[] gates = {
                new(new Vector3(gateOffset, 50f, 10f), 8f, 12f),
                new(new Vector3(0f, 50f, 31f), 12f, 14f)
            };
            CourseRoute course = new("test", "Test flight", new Vector3(0f, 50f, 0f), gates,
                Array.Empty<ThermalVolume>(), 90f, -8f, 140f);
            return new FlightSession(new[] { course }, new FlightDynamics(), obstacles, records);
        }

        private void Expect(bool isSatisfied, string message)
        {
            if (isSatisfied == false)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
