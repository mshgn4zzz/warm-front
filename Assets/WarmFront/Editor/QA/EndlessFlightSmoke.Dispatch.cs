using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using VContainer;
using WarmFront.Application.Endless;
using WarmFront.Domain.Endless;
using WarmFront.Endless.Unity;
using WarmFront.EndlessWorld;
using WarmFront.Presentation.Endless;
using Object = UnityEngine.Object;
using NumericsVector = System.Numerics.Vector3;

namespace WarmFront.Editor.QA
{
    public partial class EndlessFlightSmoke
    {
        private static void ValidatePlaylist(string scene)
        {
            HashSet<string> expected = new HashSet<string>(StringComparer.Ordinal)
            {
                "Beyond the Ridge", "Canyon Run", "Harbor Lights", "Salt Spray", "Lift Off", "Thermal Waltz"
            };

            foreach (string path in AssetDatabase.GetDependencies(scene))
            {
                if (path.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase) == false)
                {
                    continue;
                }

                Require(expected.Remove(Path.GetFileNameWithoutExtension(path)), "Unexpected music in " + scene);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                Require(clip != null && clip.length > 35f && clip.loadType == AudioClipLoadType.Streaming,
                    "Expected the full streaming version of " + path);
            }

            Require(expected.Count == 0, "A new theme is missing from " + scene);
        }

        private static void DisplayMail(EndlessView view, EndlessRun run)
        {
            RunFrame frame = run.GetFrame(RunPhase.Flying);
            view.Render(frame);
            RequireActive("Flight HUD").GetComponent<CanvasGroup>().alpha = 1f;
            CanvasGroup notice = RequireActive("Airmail notice").GetComponent<CanvasGroup>();
            notice.alpha = 1f;
            if (frame.Dispatch.Signal == DispatchSignal.Clear)
            {
                notice.alpha = 0f;
            }

            view.Render(frame);
        }

        private static void AdvanceMail(EndlessRun run, Vector3 position, float dt, FlockPass pass = FlockPass.None,
            float speed = 44f)
        {
            NumericsVector point = new NumericsVector(position.x, position.y, position.z);
            GlideState state = new GlideState(point, NumericsVector.UnitZ * speed, NumericsVector.UnitZ,
                NumericsVector.UnitY, 0f, speed, 0f);
            run.RecordFlight(state);
            run.AdvanceRoute(0, 0f, pass, dt);
        }

        private static IEnumerator GroundAircraft(Rigidbody body)
        {
            body.position = new Vector3(body.position.x, 0f, body.position.z);
            float limit = Time.unscaledTime + 4f;
            while (FindActive("Restart flight") == null && Time.unscaledTime < limit)
            {
                yield return null;
            }

            RequireActive("Restart flight");
            yield return Wait(0.65f);
        }

        private IEnumerator ExerciseDailyFlight(FleetCatalogAsset catalog)
        {
            HangarStorage storage = new HangarStorage();
            FleetCatalog parts = catalog.CreateCatalog();
            FleetProgress saved = storage.LoadFleet(parts, storage.Load());
            FleetProgress standard = new FleetProgress(new HangarProgress(), parts);
            Material paint = catalog.ReadAssembly(standard).Coating.Paint;
            yield return Wait(0.42f);
            RouteTicket today = RouteTicket.CreateDaily(DateTime.UtcNow);
            yield return TapMenuButton("Daily departure");
            yield return ObservePassage(EndlessSceneScope.FlightScene);
            yield return Wait(0.31f);
            EndlessSceneScope scope = Object.FindAnyObjectByType<EndlessSceneScope>();
            FlightDeparture departure = scope.Container.Resolve<FlightDeparture>();
            RouteTicket ticket = departure.Route;
            Require(ticket.IsDaily && (ticket.Seed == today.Seed ||
                ticket.Seed == RouteTicket.CreateDaily(DateTime.UtcNow).Seed), "The daily seed was lost in transit.");
            GliderDisplay glider = RequireGlider();
            Require(glider.Paint == paint, "A daily route used personal hangar equipment.");
            Rigidbody body = glider.GetComponentInParent<Rigidbody>();
            Capture("19-daily");
            yield return Wait(1.47f);
            yield return GroundAircraft(body);
            string itinerary = RequireActive("Flight itinerary").GetComponent<TMP_Text>().text;
            Require(itinerary.StartsWith("Маршрут дня", StringComparison.Ordinal), "Missing daily itinerary.");
            int best = storage.Load().Journal.ReadRecord(ticket);
            Require(best > 0, "The daily best was not saved.");
            Capture("20-daily-result");
            yield return TapMenuButton("Revenge flight");
            yield return Wait(0.31f);
            RequireActive("Personal best flag");
            Require(departure.Route.IsDaily && departure.Route.Seed == ticket.Seed && glider.Paint == paint,
                "Revenge changed the day, map or aircraft.");
            yield return GroundAircraft(body);
            Require(storage.Load().Journal.ReadRecord(ticket) == best, "A short retry erased the daily record.");
            yield return TapMenuButton("Return to main menu");
            yield return ObservePassage(EndlessSceneScope.MenuScene);
            FleetProgress actual = storage.LoadFleet(parts, storage.Load());
            foreach (PartSlot slot in Enum.GetValues(typeof(PartSlot)))
            {
                Require(actual.GetEquipped(slot).Id == saved.GetEquipped(slot).Id, "Daily mode replaced saved parts.");
            }
        }

        private static GliderSweep SampleSweep(Vector3 start, Vector3 end, float halfSpan = 6.4f)
        {
            Vector3 wing = Vector3.right * halfSpan;
            return new GliderSweep(start, end, Vector3.forward, start - wing, end - wing, start + wing, end + wing);
        }

        private static void CheckPhysicalHandoff()
        {
            Vector3 bag = Vector3.forward * 30f;
            Vector3 plane = bag + new Vector3(0f, CourierFlight.SuspensionHeight, CourierFlight.TowDistance);
            CourierPose pose = new CourierPose(plane, Quaternion.identity, bag, Quaternion.identity, 0f);
            Vector3 beside = bag + Vector3.right * 12f;
            Vector3 above = bag + Vector3.up * 5f;
            Vector3 tip = bag + Vector3.right * 7.96f;
            Require(pose.CheckContact(SampleSweep(beside, beside), pose) == CourierContact.None,
                "Passing beside the courier was mistaken for a handoff.");
            Require(pose.CheckContact(SampleSweep(above, above), pose) == CourierContact.None,
                "The empty space between the aircraft and its bag was treated as solid.");
            Require(pose.CheckContact(SampleSweep(tip, tip), pose) == CourierContact.Mailbag,
                "An outstretched wing failed to brush the satchel.");
            Require(pose.CheckContact(SampleSweep(tip, tip, 1.56f), pose) == CourierContact.None,
                "A folded wing received the contact width of an open one.");
            Require(pose.CheckContact(SampleSweep(plane, plane), pose) == CourierContact.Airframe,
                "A physical touch of the courier was ignored.");
            Vector3 jump = Vector3.forward * 9f;
            Require(pose.CheckContact(SampleSweep(bag - jump, bag + jump), pose) == CourierContact.Mailbag,
                "A high-speed pass tunneled through the moving mailbag.");
        }

        private void CaptureDispatch(EndlessLandscape world, Transform craft, Camera camera)
        {
            const int Seed = 59314017;
            const int TargetDistance = 747;
            CheckPhysicalHandoff();
            CheckCourierEntry(world);
            LandscapeLayout layout = new LandscapeLayout(Seed);
            CheckTokenPass(world, layout);
            world.Begin(layout, TargetDistance);
            float noon = Mathf.Repeat(0.21f - FlightDaylight.ReadStartPhase(layout), 1f) * FlightDaylight.Period;
            PostalLane lane = new PostalLane();
            lane.SetCourse(layout, 0);
            EndlessView view = Object.FindAnyObjectByType<EndlessView>();
            EndlessRun run = new EndlessRun(new HangarProgress(), new RouteTicket(Seed));
            try
            {
                CaptureFlock(world, layout, run, view, craft, camera, noon);
                PostalFlight post = run.Post;
                Vector3 letter = lane.Letter;
                Vector3 from = letter - Vector3.forward * 78f;
                AdvanceMail(run, from, 5f);
                world.UpdateCourier(0, post.Chase, SampleSweep(from, from), noon);
                Require(world.TryReadTarget(false, out Vector3 mail), "The envelope was not visible.");
                Require(world.TryTouchLetter(SampleSweep(from, from)) == false, "A remote envelope triggered a chase.");
                RequireActive("Silk mail parachute");
                DisplayMail(view, run);
                CaptureBiome("10-letter", from, noon, world, craft, camera, 0f);
                CaptureBiome("10-letter-side", mail + new Vector3(4f, -3f, -32f), noon, world, craft, camera, 0f);
                AdvanceMail(run, mail, 1.7f);
                GliderSweep pickup = SampleSweep(mail - Vector3.forward, mail);
                Require(world.TryTouchLetter(pickup) && post.TryCollectEnvelope(),
                    "Touching the envelope failed to launch a courier.");
                world.UpdateCourier(0, post.Chase, pickup, noon);
                world.DrawMail(1f, new Pose(mail, Quaternion.identity));
                Require(world.TryTouchLetter(pickup) == false, "Picking up mail left a second envelope.");
                Vector3 previous = mail;
                Transform biplane = RequireActive("Red post biplane").transform;
                Transform satchel = RequireActive("Courier mailbag").transform;
                Vector3 initialSize = satchel.lossyScale;
                Require(initialSize.x > 0.4f && initialSize.x < 0.5f, "The bag is out of scale beside the glider.");
                Vector3 last = biplane.position;
                float depth = last.z - previous.z + 27f;
                float height = depth * Mathf.Tan(36f * Mathf.Deg2Rad);
                bool isOutside = Mathf.Abs(last.x - previous.x) > height * 0.75f + 8.2f;
                Require(isOutside || last.y - previous.y > height + 9f, "The courier spawned inside the view.");
                for (int tick = 1; tick <= 1230; tick++)
                {
                    float time = tick * 0.02f;
                    Vector3 point = lane.Sample(letter.z + time * 44f);
                    run.ReceivePickups(world.Collect(previous, point), 0.02f);
                    AdvanceMail(run, point, 0.02f);
                    GliderSweep pilot = SampleSweep(previous, point);
                    CourierContact contact = world.UpdateCourier(post.Leg, post.Chase, pilot, noon + time);
                    world.DrawMail(1f, new Pose(point, Quaternion.identity));
                    previous = point;
                    Require((biplane.position - last).sqrMagnitude < 10f, "The courier teleported during the chase.");
                    Require(biplane.localScale == Vector3.one, "The courier resized as the player caught up.");
                    Require(satchel.lossyScale == initialSize, "The bag grew during the approach.");
                    last = biplane.position;
                    if (tick == 187)
                    {
                        Transform cargo = RequireActive("Mail in transit").transform;
                        Require(Vector3.Distance(cargo.position, point) < 2f, "Mail did not board the glider.");
                        Require(world.TryReadTarget(true, out Vector3 target) && target.z > point.z,
                            "The courier spawned behind the glider.");
                        DisplayMail(view, run);
                        CaptureBiome("11-courier", point, noon + time, world, craft, camera, 0f);
                    }

                    if (tick == 746)
                    {
                        DisplayMail(view, run);
                        CaptureBiome("11-mailbag", point, noon + time, world, craft, camera, 0f);
                    }

                    int balance = run.Coins;
                    if (run.TryHandoff(contact))
                    {
                        int expected = post.Chase.Order.ReadFare(true, 1);
                        Require(contact == CourierContact.Mailbag && run.Coins - balance == expected,
                            "The satchel did not pay on physical contact.");
                        DisplayMail(view, run);
                        CaptureBiome("12-intercept", point, noon + time, world, craft, camera, 0f);
                        CheckDeparture(world, lane, run, point, biplane, noon + time);
                        break;
                    }
                }

                Require(post.Chase.IsCaught, "Following the mail lane never caught the biplane.");
                Vector3 station = layout.GetRoute(RouteTicket.MailInterval + 1f);
                int earned = run.Coins;
                AdvanceMail(run, station, 2.8f);
                world.UpdateCourier(post.Leg, post.Chase, SampleSweep(station, station), noon + 33f);
                world.DrawMail(1f, new Pose(station, Quaternion.identity));
                Require(post.Express == 1 && run.Coins == earned, "The station paid for an express letter twice.");
                Require(FindActive("Personal best flag") == null, "The record marker stayed behind the player.");
                DisplayMail(view, run);
                CaptureBiome("13-station", station, noon + 33f, world, craft, camera, 0f);
                Require(FindActive("Delivery chute") == null, "An express letter was released a second time.");
                Require(FindActive("Reserve post office") == null, "An express delivery spawned a station.");
                CaptureStationDelivery(world, layout, view, craft, camera, noon, true);
                CaptureStationDelivery(world, layout, view, craft, camera, noon, false);
                CaptureCouriers(world, view, craft, camera);
            }
            finally
            {
                view.Render(run.GetFrame(RunPhase.Paused));
            }
        }

        private void CaptureFlock(EndlessLandscape world, LandscapeLayout layout, EndlessRun run, EndlessView view,
            Transform craft, Camera camera, float time)
        {
            Vector3 approach = layout.GetRoute(117f);
            world.Advance(approach, time);
            RequireActive("Wingtip slipstream");
            Transform gull = RequireActive("Coastal swift").transform;
            approach = gull.position - Vector3.forward * 57f;
            AdvanceMail(run, approach, 3f);
            DisplayMail(view, run);
            CaptureBiome("10-flock", approach, time, world, craft, camera, 0f);
            Vector3 hit = gull.position;
            Vector3 start = hit - Vector3.forward;
            FlockPass pass = world.CheckFlock(start, hit, 0f, time, 44f);
            Require(pass == FlockPass.Feathers, "Flying through the flock missed its contact volume.");
            Require(world.CheckFlock(start, hit, 0f, time, 44f) == FlockPass.None, "The same flock hit twice.");
            RequireActive("Loose feather");
            Require(FindActive("Wingtip slipstream") == null, "Wake survived a direct strike.");
            AdvanceMail(run, hit, 1.2f, pass);
            DisplayMail(view, run);
            CaptureBiome("10-feathers", hit + Vector3.forward * 6f, time + 0.18f, world, craft, camera, 0f);
            world.Advance(hit + Vector3.forward * 49f, time + 1.42f);
            Require(FindActive("Loose feather") == null, "Feathers leaked into the next formation.");
        }
    }
}
