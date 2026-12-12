using UnityEngine;
using WarmFront.Application.Endless;
using WarmFront.Domain.Endless;
using WarmFront.EndlessWorld;
using WarmFront.Presentation.Endless;

namespace WarmFront.Editor.QA
{
    public partial class EndlessFlightSmoke
    {
        private void CaptureCouriers(EndlessLandscape world, EndlessView view, Transform craft, Camera camera)
        {
            CaptureRecipient(world, view, craft, camera, 59314017, CourierKind.Biplane, "Red post biplane");
            CaptureRecipient(world, view, craft, camera, 33, CourierKind.Floatplane, "Sunfish postal floatplane");
            CaptureRecipient(world, view, craft, camera, 8, CourierKind.Helicopter, "Emerald post helicopter");
            CaptureRecipient(world, view, craft, camera, 30, CourierKind.Airship, "Marigold airmail dirigible");
            CaptureRecipient(world, view, craft, camera, 20, CourierKind.Balloon, "Rose mail balloon");
            CaptureRecipient(world, view, craft, camera, 7, CourierKind.Racer, "Blue racing courier");
            CheckMissedPickup(world);
        }

        private static void CheckMissedPickup(EndlessLandscape world)
        {
            const int Seed = 1;
            LandscapeLayout layout = new LandscapeLayout(Seed);
            world.Begin(layout);
            EndlessRun run = new EndlessRun(new HangarProgress(), new RouteTicket(Seed));
            for (float z = 320f; z < PostalFlight.LegLength; z += 13f)
            {
                Vector3 point = layout.GetRoute(z) + Vector3.right * 24f;
                AdvanceMail(run, point, 0.3f);
                world.UpdateCourier(0, run.Post.Chase, SampleSweep(point, point), z / 44f);
                Require(FindActive("Reserve post office") == null, "A missed pickup opened an empty post office.");
            }

            Require(run.Coins == 0 && run.Post.Delivered == 0, "A missed envelope was delivered.");
        }

        private void CaptureRecipient(EndlessLandscape world, EndlessView view, Transform craft, Camera camera,
            int seed, CourierKind kind, string model)
        {
            const float Step = 0.02f;
            float speed = 44f;
            if (kind == CourierKind.Racer)
            {
                speed = 56f;
            }

            LandscapeLayout layout = new LandscapeLayout(seed);
            PostalLane lane = new PostalLane();
            lane.SetCourse(layout, 0);
            world.Begin(layout);
            EndlessRun run = new EndlessRun(new HangarProgress(), new RouteTicket(seed));
            PostalFlight post = run.Post;
            ExpressChase chase = post.Chase;
            Require(chase.Order.Courier == kind, "The reference route does not contain " + model);
            float noon = Mathf.Repeat(0.23f - FlightDaylight.ReadStartPhase(layout), 1f) * FlightDaylight.Period;
            Vector3 letter = lane.Letter;
            world.Advance(letter, noon);
            Physics.SyncTransforms();
            AdvanceMail(run, letter, 1f, speed: speed);
            GliderSweep pickup = SampleSweep(letter, letter);
            world.UpdateCourier(0, chase, pickup, noon);
            Require(world.TryTouchLetter(pickup) && post.TryCollectEnvelope(), "The mail route could not start.");
            world.UpdateCourier(0, chase, pickup, noon);
            world.DrawMail(1f, new Pose(letter, Quaternion.identity));
            DisplayMail(view, run);
            Transform courier = RequireActive(model).transform;
            RequireActive("Airmail confetti");
            RequireActive("Postage glint");
            Vector3 previous = letter;
            Vector3 previousHull = courier.position;
            bool isCaptured = false;
            for (int tick = 1; tick <= 1240; tick++)
            {
                float time = tick * Step;
                Vector3 point = lane.SampleCourier(letter.z + speed * time, kind);
                if (kind == CourierKind.Balloon)
                {
                    point.y = Mathf.Min(point.y + Mathf.Min(16f, time * 0.93f), ArcadeFlightDynamics.Ceiling - 14f);
                    point.y = lane.LimitHeight(point.z, point.y, 30f);
                }

                GliderSweep pilot = SampleSweep(previous, point);
                AdvanceMail(run, point, Step, speed: speed);
                CourierContact contact = world.UpdateCourier(0, chase, pilot, noon + time);
                world.DrawMail(1f, new Pose(point, Quaternion.identity));
                Require((courier.position - previousHull).sqrMagnitude < 19f,
                    model + " jumped between simulation steps.");
                previousHull = courier.position;
                previous = point;
                if (time > ExpressChase.JoinDuration && isCaptured == false && chase.Position - point.z < 51f)
                {
                    Require(world.TryReadTarget(true, out Vector3 target) && target.z > point.z,
                        "The HUD did not point to " + model);
                    DisplayMail(view, run);
                    Vector3 position = new Vector3(target.x, target.y - 6f, point.z);
                    CaptureBiome("14-" + kind, position, noon + time, world, craft, camera, 0.14f);
                    isCaptured = true;
                }

                if (contact != CourierContact.None)
                {
                    Require(contact == CourierContact.Mailbag && run.TryHandoff(contact),
                        "The hanging target did not accept the package on " + model);
                    Require(time > 10f && time < 24f, "Unexpected catch time for " + model);
                    break;
                }
            }

            Require(chase.IsCaught && isCaptured && post.Express == 1, "Could not reach " + model);
            Require(run.Coins == chase.Order.ReadFare(true, 1), "Incorrect payment from " + model);
            Require(FindActive("Reserve post office") == null, "An express delivery created a reserve station.");
        }
    }
}
