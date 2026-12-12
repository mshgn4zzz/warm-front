using System;
using System.Numerics;
using WarmFront.Application.Endless;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessChecks
{
    public static class DispatchChecks
    {
        private const float Step = 0.02f;

        public static void CheckGlideLoss()
        {
            for (int input = 0; input < 3; input++)
            {
                FlightTrajectory pilot = new FlightTrajectory(Vector3.UnitY * 108f, default);
                for (int tick = 0; tick < 2400 && pilot.State.Position.Y > 0f; tick++)
                {
                    GlideInput command = default;
                    if (input == 1)
                    {
                        command = new GlideInput(MathF.Sin(tick * 0.044f), 0f, false);
                    }
                    else if (input == 2 && tick < 175)
                    {
                        command = new GlideInput(0f, 1f, false);
                    }

                    pilot.Step(command, Vector3.UnitZ * 1.9f, GlideEnergy.AmbientLift, Step);
                }

                Check(pilot.State.Position.Y <= 0f, "Idle gliding became perpetual.");
                Check(pilot.State.Speed * 3.6f < 115f, "Airspeed is still pinned above a usable glide speed.");
            }
        }

        public static void CheckBestGliderLoss()
        {
            FlightModifiers parts = new FlightModifiers(mass: 0.55f, lift: 1.8f, drag: 0.55f);
            GlideEnergy energy = new GlideEnergy(new GlideTuning(3, 3, 3, parts));
            for (float speed = GlideEnergy.MinimumSpeed; speed <= GlideEnergy.MaximumSpeed; speed += 0.5f)
            {
                float loss = energy.ReadVertical(0f, speed, 0f, 0f, GlideEnergy.AmbientLift);
                Check(loss < -0.5f, "Upgraded parts can fly forever in neutral air.");
                Check(energy.ReadVertical(0f, speed, 0f, 0f, 1f) > loss, "The sink limit suppressed a thermal.");
            }
        }

        public static void CheckEnergyExchange()
        {
            FlightTrajectory pilot = new FlightTrajectory(Vector3.UnitY * 108f, default);
            for (int tick = 0; tick < 250; tick++)
            {
                pilot.Step(new GlideInput(0f, 1f, false), Vector3.Zero, GlideEnergy.AmbientLift, Step);
            }

            Check(pilot.State.Speed <= GlideEnergy.LowSpeed && pilot.State.Velocity.Y < -3f,
                "Pulling up indefinitely did not exhaust the climb.");
            float altitude = pilot.State.Position.Y;
            for (int tick = 0; tick < 65; tick++)
            {
                pilot.Step(new GlideInput(0f, -0.75f, false), Vector3.Zero, GlideEnergy.AmbientLift, Step);
            }

            Check(pilot.State.Speed > 44f && pilot.State.Position.Y < altitude,
                "The glider did not trade height for enough recovery speed.");
            for (int tick = 0; tick < 50; tick++)
            {
                pilot.Step(default, Vector3.Zero, 1f, Step);
            }

            Check(pilot.State.Velocity.Y > 8f, "A restored airspeed could not catch a thermal.");
        }

        public static void CheckBirdPass()
        {
            AirContact brush = new AirContact();
            brush.Apply(FlockPass.Feathers, 40f);
            float change = 0f;
            for (int index = 0; index < 7; index++)
            {
                change += brush.Advance(0f, Step);
            }

            Check(MathF.Abs(change + 6f) < 0.001f, "Flock braking was not 15 percent.");
            for (int index = 7; index < 70; index++)
            {
                change += brush.Advance(0f, Step);
            }

            Check(MathF.Abs(change) < 0.001f, "Flock braking was still applied after the recovery.");
            brush.Apply(FlockPass.Slipstream, 40f);
            Check(brush.Advance(0.7f, Step) == 0f, "A wake stacked with the full coin boost.");
            Check(brush.Advance(0f, Step) > 0f, "A close pass gave no lift in speed.");
            Check(brush.Advance(0f, 1.1f) > 0f && brush.Advance(0f, Step) == 0f,
                "Wake impulses did not end after a second.");
        }

        public static void CheckElasticLead()
        {
            ExpressChase far = Launch();
            ExpressChase near = Launch();
            for (int tick = 0; tick < 140; tick++)
            {
                far.Advance(far.Position - 96f, 35f, Step);
                near.Advance(near.Position - 19f, 35f, Step);
            }

            Check(far.Speed < 16f && near.Speed > 28f, "The biplane did not react to the pilot's lead.");
            Check(near.TryHandoff(CourierContact.None) == false, "Depth alone registered an interception.");
            Check(near.TryHandoff(CourierContact.Airframe) && near.TryHandoff(CourierContact.Mailbag) == false,
                "An express target could be caught twice.");
        }

        public static void CheckChaseWindow()
        {
            for (int speed = 15; speed <= 76; speed++)
            {
                float finish = ReadIntercept(speed, Step);
                float alternate = ReadIntercept(speed, 1f / 60f);
                Check(finish < RouteTicket.RegionLength && MathF.Abs(alternate - finish) < 3f,
                    $"No consistent catch window at {speed} m/s, first intercept at {finish:F2} m.");
            }

            Check(ReadIntercept(60f, Step) < ReadIntercept(31f, Step) - 70f,
                "Diving or boosting no longer shortens the pursuit.");
        }

        public static void CheckMissedChase()
        {
            ExpressChase courier = Launch();
            float player = RouteTicket.EnvelopeOffset;
            for (int step = 0; step < 1600 && courier.IsActive; step++)
            {
                player += 29f * Step;
                courier.Advance(player, 29f, Step);
                Check(courier.TryHandoff(CourierContact.None) == false, "Missing the route awarded express service.");
            }

            Check(courier.IsActive == false && courier.IsCaught == false, "The pursuit did not expire.");
            courier.Reset();
            Check(courier.Position == 0f && courier.Speed == 0f, "The next leg inherited an old target.");
        }

        public static void CheckSecondContact()
        {
            EndlessRun run = new EndlessRun(new HangarProgress(), new RouteTicket(384));
            PostAt(run, RouteTicket.EnvelopeOffset);
            Check(run.Post.TryCollectEnvelope(), "The mailbag approach could not start.");
            ExpressChase chase = run.Post.Chase;
            float distance = RouteTicket.EnvelopeOffset;
            while (chase.IsActive && distance < PostalFlight.RegionLength && chase.Position + 6f > distance)
            {
                distance += 45f * Step;
                PostAt(run, distance);
            }

            Check(run.Post.ReadFrame().Signal == DispatchSignal.Alongside && run.Coins == 0,
                "Passing the mailbag did not point to the reachable airframe.");
            Check(run.TryHandoff(CourierContact.Airframe) && run.Coins == PostalFlight.SpecialReward,
                "Touching the airframe after the satchel passed paid the wrong fare.");
            PostAt(run, PostalFlight.RegionLength);
            Check(chase.IsAlongside == false && run.Coins == PostalFlight.SpecialReward,
                "The next leg inherited an aim point or a second transfer.");
        }

        public static void CheckStationPay()
        {
            HangarProgress profile = new HangarProgress();
            RouteTicket ticket = new RouteTicket(1567);
            EndlessRun run = new EndlessRun(profile, ticket);
            PostAt(run, 0f);
            Check(run.Post.TryCollectEnvelope() == false, "An envelope was taken from the wrong region.");
            PostAt(run, RouteTicket.EnvelopeOffset);
            Check(run.Post.TryCollectEnvelope(), "An envelope was missed at its departure point.");
            Check(run.Post.TryCollectEnvelope() == false, "A second biplane spawned for one envelope.");
            Check(run.Post.ReadFrame().Signal == DispatchSignal.Loaded, "Pickup feedback was missing.");
            for (float distance = RouteTicket.EnvelopeOffset; distance < 890f; distance += Step * 45f)
            {
                PostAt(run, distance);
                if (MathF.Abs(run.Post.Chase.Position - distance) < 3f && run.TryHandoff(CourierContact.Mailbag))
                {
                    break;
                }
            }

            Check(run.Post.Chase.IsCaught && run.Post.IsCarrying == false, "A handoff left mail on board.");
            Check(run.Post.IsCheckpoint && run.Coins == PostalFlight.SpecialReward, "Express payout was delayed.");
            Check(run.TryHandoff(CourierContact.Airframe) == false, "Multiple parts awarded the same letter.");
            PostAt(run, 900f);
            Check(run.Post.IsCheckpoint == false && run.Coins == PostalFlight.SpecialReward,
                "A station repeated the air transfer.");
            PostAt(run, 900f + RouteTicket.EnvelopeOffset);
            Check(run.Post.TryCollectEnvelope(), "A new leg did not allow a second pickup.");
            PostAt(run, 1800f);
            int total = PostalFlight.SpecialReward + PostalFlight.StandardReward;
            Check(run.Coins == total && run.Post.Express == 1 && run.Post.Delivered == 2,
                "An ordinary flight did not get its own stamp or fare.");
            run.Finish();
            run.Finish();
            Check(profile.Coins == total && profile.Journal.Delivered == 2, "A replay doubled the postal reward.");
            Check(profile.Journal.ReadRecord(ticket) == 1800, "The run did not record its distance.");
        }

        public static void CheckEmptyFlight()
        {
            HangarProgress progress = new HangarProgress();
            EndlessRun run = new EndlessRun(progress, new RouteTicket(254));
            PostAt(run, 320f);
            Check(run.Post.ReadFrame().Signal == DispatchSignal.Envelope, "The letter had no approach cue.");
            PostAt(run, 510f);
            Check(run.Post.ReadFrame().Signal == DispatchSignal.Empty, "A missed letter had no feedback.");
            PostAt(run, 900f);
            Check(run.Coins == 0 && run.Post.Delivered == 0 && run.Post.Leg == 1,
                "A pilot with empty hands earned delivery credit.");
            Check(progress.Journal.Stamps == 0 && run.Post.IsCheckpoint == false, "A phantom stamp was saved.");
            PostAt(run, 900f + RouteTicket.EnvelopeOffset);
            Check(run.Post.TryCollectEnvelope(), "After a miss, the next letter was not collectible.");
            PostAt(run, 1800f);
            Check(run.Coins == PostalFlight.StandardReward && progress.Journal.LongestRoute == 1,
                "An empty sector counted towards the consecutive delivery award.");
        }

        public static void CheckFallbackDelivery()
        {
            HangarProgress profile = new HangarProgress();
            EndlessRun run = new EndlessRun(profile, new RouteTicket(1520));
            PostAt(run, RouteTicket.EnvelopeOffset);
            Check(run.Post.TryCollectEnvelope(), "Unable to start the alternate delivery.");
            bool isOvertaken = false;
            for (float z = RouteTicket.EnvelopeOffset; z < 891f; z += Step * 45f)
            {
                PostAt(run, z);
                isOvertaken |= run.Post.Chase.Position <= z;
                Check(run.TryHandoff(CourierContact.None) == false, "A side-by-side pass awarded the express fare.");
            }

            Check(isOvertaken && run.Post.IsCarrying && run.Post.Chase.IsActive == false,
                "The courier did not leave the letter with the pilot after a miss.");
            Check(run.Post.ReadFrame().Signal == DispatchSignal.Approach, "The station was not marked.");
            PostAt(run, 900f);
            Check(run.Post.IsCarrying == false && run.Coins == PostalFlight.StandardReward,
                "Flying past the station did not deliver the letter.");
            PostAt(run, 901f);
            Check(profile.Journal.Delivered == 1 && profile.Journal.Express == 0, "A missed pass got a seal.");
        }

        public static void CheckHandoffCard()
        {
            FlightJournalData saved = new FlightJournalData
            {
                Cards = FlightJournal.TraceCount,
                BestChain = 6,
                Thermals = 8,
                Parcels = 14
            };

            FlightJournal book = new FlightJournal(saved);
            PostalFlight flight = new PostalFlight(book, new RouteTicket(30));
            flight.Advance(At(RouteTicket.EnvelopeOffset), Step, 0, 0f, 0, FlockPass.None);
            Check(flight.TryCollectEnvelope(), "Missing envelope for a final card.");
            for (int tick = 1; tick <= 280; tick++)
            {
                flight.Advance(At(RouteTicket.EnvelopeOffset + tick * Step * 45f), Step, 0, 0f, 0, FlockPass.None);
            }

            Check(flight.TryHandoff(CourierContact.Mailbag, out int coins), "Card handoff failed.");
            Check(coins == PostalFlight.RepeatCardReward + PostalFlight.SpecialReward && book.Cards == 6,
                "A completed card obscured or duplicated the express reward.");
            Check(flight.TryHandoff(CourierContact.Mailbag, out _) == false, "A card reopened the handoff.");
        }

        public static void CheckJournalAwards()
        {
            HangarProgress profile = new HangarProgress();
            RouteTicket route = new RouteTicket(29381);
            EndlessRun run = new EndlessRun(profile, route);
            for (int leg = 1; leg <= FlightJournal.RegionCount; leg++)
            {
                PostAt(run, (leg - 1) * RouteTicket.RegionLength + RouteTicket.EnvelopeOffset);
                Check(run.Post.TryCollectEnvelope(), "An envelope was not available at a station.");
                PostAt(run, leg * RouteTicket.RegionLength);
            }

            run.Finish();
            JournalFrame stamp = run.GetFrame(RunPhase.Journal).ReadJournal();
            Check(stamp.Collected == 8 && stamp.LongestRoute == 8 && stamp.IsBadgeUnlocked && stamp.IsMapUnlocked,
                "The eight distinct destinations did not unlock the map.");
            FlightJournal book = profile.Journal;
            book.RecordChain(4);
            for (int index = 0; index < 3; index++)
            {
                book.RecordThermal();
            }

            Check(book.Cards == 1 && book.Trace == 1 && book.Parcels == 0, "A full card did not unlock a trail.");
            book.ToggleDecoration();
            book.SelectNextTrace();
            FlightJournal copy = new FlightJournal(book.CopyData());
            Check(copy.Trace == 0 && copy.IsDecorationHidden && copy.ReadRecord(route) == 7200,
                "A saved reward choice was lost.");
            copy.RecordThermal();
            Check(book.Thermals == 0, "Two pilots shared mutable journal data.");
        }

        public static void CheckDailyAndReplay()
        {
            DateTime date = new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc);
            RouteTicket dawn = RouteTicket.CreateDaily(date);
            RouteTicket evening = RouteTicket.CreateDaily(date.AddHours(23));
            RouteTicket tomorrow = RouteTicket.CreateDaily(date.AddDays(1));
            Check(dawn.Seed == evening.Seed && dawn.Day == 20261212 && dawn.Seed != tomorrow.Seed,
                "Daily routes did not use consistent date boundaries.");
            FlightJournal log = new FlightJournal();
            RouteTicket ordinary = new RouteTicket(dawn.Seed);
            log.RecordDistance(ordinary, 470f);
            log.RecordDistance(dawn, 1080f);
            log.RecordDistance(evening, 800f);
            Check(log.ReadRecord(tomorrow) == 0 && log.ReadRecord(ordinary) == 470,
                "Daily results leaked into another route.");
            Check(log.ReadRecord(evening) == 1080, "A shorter replay replaced the record.");
            log.RecordDistance(tomorrow, 810f);
            log.RecordDistance(dawn, 2520f);
            Check(log.ReadRecord(tomorrow) == 810, "A late previous-day result reset the daily route.");
        }

        public static void CheckThermalCredit()
        {
            FlightJournal journal = new FlightJournal();
            PostalFlight flight = new PostalFlight(journal, new RouteTicket(321));
            for (int tick = 0; tick < 90; tick++)
            {
                flight.Advance(At(tick), Step, 0, 0.94f, 1, FlockPass.None);
            }

            Check(journal.Thermals == 1, "The same column was counted more than once.");
            flight.Advance(At(176f), Step, 1, 0.98f, 2, FlockPass.None);
            Check(journal.Thermals == 2, "New thermal not counted.");
        }

        public static void CheckRepeatCard()
        {
            FlightJournal book = new FlightJournal(new FlightJournalData { Cards = FlightJournal.TraceCount });
            for (int index = 0; index < book.ReadMailTarget(); index++)
            {
                book.Deliver(1, index + 1, false);
            }

            for (int index = 0; index < book.ReadThermalTarget(); index++)
            {
                book.RecordThermal();
            }

            PostalFlight flight = new PostalFlight(book, new RouteTicket(321));
            int chain = book.ReadChainTarget();
            int coins = flight.Advance(At(110f), Step, 1, 0f, chain, FlockPass.None);
            Check(coins == PostalFlight.RepeatCardReward && flight.IsCheckpoint && flight.IsTraceReward == false,
                "Completing a late card did not pay the repeat fare.");
            coins = flight.Advance(At(112f), Step, 1, 0f, chain, FlockPass.None);
            Check(book.BestChain == 0 && coins == 0, "One chain filled two cards.");
            flight.Advance(At(125f), Step, 1, 0f, chain + 1, FlockPass.None);
            Check(book.BestChain == 1, "The extra pickup after an unlock was lost.");
            flight.Advance(At(175f), Step, 1, 0f, 0, FlockPass.None);
            flight.Advance(At(310f), Step, 1, 0f, 3, FlockPass.None);
            Check(book.BestChain == 3, "Starting a fresh streak failed after unlocking a card.");
        }

        public static void CheckSlowWarning()
        {
            PostalFlight flight = new PostalFlight(new FlightJournal(), new RouteTicket(1234));
            flight.Advance(At(170f, 24f), 3f, 0, 0f, 0, FlockPass.None);
            Check(flight.ReadFrame().Signal == DispatchSignal.Slow, "The low-energy warning was missing.");
            flight.Advance(At(180f, 25f), Step, 0, 0f, 0, FlockPass.None);
            Check(flight.ReadFrame().Signal == DispatchSignal.Slow, "The warning flickered near the threshold.");
            flight.Advance(At(190f, 29f), Step, 0, 0f, 0, FlockPass.None);
            Check(flight.ReadFrame().Signal == DispatchSignal.Clear, "The warning stayed after recovery.");
        }

        private static ExpressChase Launch(float speed = 35f)
        {
            ExpressChase courier = new ExpressChase();
            courier.Begin(RouteTicket.EnvelopeOffset, RouteTicket.RegionLength, speed);
            return courier;
        }

        private static float ReadIntercept(float speed, float dt)
        {
            ExpressChase courier = Launch(speed);
            float z = RouteTicket.EnvelopeOffset;
            for (int tick = 0; tick < 2000 && courier.IsActive; tick++)
            {
                z += dt * speed;
                courier.Advance(z, speed, dt);
                if (MathF.Abs(courier.Position - z) < 4f && courier.TryHandoff(CourierContact.Mailbag))
                {
                    return z;
                }
            }

            return float.PositiveInfinity;
        }

        private static void PostAt(EndlessRun run, float z)
        {
            run.RecordFlight(At(z));
            run.AdvanceRoute(0, 0f, FlockPass.None, Step);
        }

        private static GlideState At(float z, float speed = 45f)
        {
            Vector3 position = new Vector3(0f, 110f, z);
            return new GlideState(position, Vector3.UnitZ * speed, Vector3.UnitZ, Vector3.UnitY, 0f, speed, 0f);
        }

        private static void Check(bool isReady, string message)
        {
            if (isReady == false)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
