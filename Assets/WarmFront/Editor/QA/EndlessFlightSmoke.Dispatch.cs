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

        private static void AdvanceMail(EndlessRun run, Vector3 position, float dt, FlockPass pass = FlockPass.None)
        {
            NumericsVector point = new NumericsVector(position.x, position.y, position.z);
            GlideState state = new GlideState(point, NumericsVector.UnitZ * 44f, NumericsVector.UnitZ,
                NumericsVector.UnitY, 0f, 44f, 0f);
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

        private void CaptureDispatch(EndlessLandscape world, Transform craft, Camera camera)
        {
            const int Seed = LandscapeSeed + 1;
            const int TargetDistance = 747;
            LandscapeLayout layout = new LandscapeLayout(Seed);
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
                world.UpdateCourier(0, post.Chase, from, noon);
                Require(world.TryReadTarget(false, out Vector3 mail), "The envelope was not visible.");
                Require(world.TryTouchLetter(from, from) == false, "A remote envelope triggered a chase.");
                DisplayMail(view, run);
                CaptureBiome("10-letter", from, noon, world, craft, camera, 0f);
                AdvanceMail(run, mail, 1.7f);
                Require(world.TryTouchLetter(mail - Vector3.forward, mail) && post.TryCollectEnvelope(),
                    "Touching the envelope failed to launch a courier.");
                world.UpdateCourier(0, post.Chase, mail, noon);
                Require(FindActive("Express envelope") == null, "Picking up mail left a second envelope.");
                Vector3 previous = mail;
                for (int tick = 1; tick <= 450; tick++)
                {
                    float time = tick * 0.02f;
                    Vector3 point = lane.Sample(letter.z + time * 44f);
                    run.ReceivePickups(world.Collect(previous, point), 0.02f);
                    previous = point;
                    AdvanceMail(run, point, 0.02f);
                    float distance = world.UpdateCourier(0, post.Chase, point, noon + time);
                    if (tick == 78)
                    {
                        RequireActive("Red post biplane");
                        Require(world.TryReadTarget(true, out Vector3 target) && target.z > point.z,
                            "The courier spawned behind the glider.");
                        DisplayMail(view, run);
                        CaptureBiome("11-courier", point, noon + time, world, craft, camera, 0f);
                    }

                    if (post.TryIntercept(distance))
                    {
                        DisplayMail(view, run);
                        CaptureBiome("12-intercept", point, noon + time, world, craft, camera, 0f);
                        break;
                    }
                }

                Require(post.Chase.IsCaught, "Following the mail lane never caught the biplane.");
                Vector3 station = layout.GetRoute(901f);
                int earned = run.Coins;
                AdvanceMail(run, station, 2.8f);
                world.UpdateCourier(1, post.Chase, station, noon + 10f);
                Require(post.Express == 1 && run.Coins - earned == PostalFlight.SpecialReward,
                    "Express fare not credited.");
                Require(FindActive("Personal best flag") == null, "The record marker stayed behind the player.");
                DisplayMail(view, run);
                CaptureBiome("13-station", station, noon + 10f, world, craft, camera, 0f);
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
