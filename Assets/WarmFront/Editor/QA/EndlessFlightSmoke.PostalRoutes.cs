using UnityEngine;
using WarmFront.Application.Endless;
using WarmFront.Domain.Endless;
using WarmFront.EndlessWorld;
using WarmFront.Presentation.Endless;

namespace WarmFront.Editor.QA
{
    public partial class EndlessFlightSmoke
    {
        private static void CheckCourierEntry(EndlessLandscape world)
        {
            const int MesaSeed = 1596721202;
            const int Leg = 6;
            const float Speed = 31f;
            const float Step = 0.02f;
            LandscapeLayout layout = new LandscapeLayout(MesaSeed);
            PostalLane lane = new PostalLane();
            lane.SetCourse(layout, Leg);
            Vector3 start = lane.Letter;
            world.Begin(layout);
            world.Advance(start, 0f);
            Physics.SyncTransforms();

            ExpressChase chase = new ExpressChase();
            GliderSweep pickup = SampleSweep(start, start);
            world.UpdateCourier(Leg, chase, pickup, 0f);
            chase.Begin(start.z, (Leg + 1) * RouteTicket.RegionLength, Speed);
            world.UpdateCourier(Leg, chase, pickup, 0f);
            world.DrawMail(1f, new Pose(start, Quaternion.identity));
            Transform plane = RequireActive("Red post biplane").transform;
            Vector3 previous = start;
            for (float time = Step; time < ExpressChase.JoinDuration; time += Step)
            {
                Vector3 pilot = lane.Sample(start.z + time * Speed);
                chase.Advance(pilot.z, Speed, Step);
                world.UpdateCourier(Leg, chase, SampleSweep(previous, pilot), time);
                world.DrawMail(1f, new Pose(pilot, Quaternion.identity));
                Vector3 center = plane.position + plane.up;
                Vector3 wing = plane.right * 6.8f;
                Require(Physics.CheckCapsule(center - wing, center + wing, 1.6f, EndlessLandscape.TerrainMask,
                    QueryTriggerInteraction.Ignore) == false, "The biplane clipped a mesa on entry.");
                previous = pilot;
            }
        }

        private static void CheckTokenPass(EndlessLandscape world, LandscapeLayout layout)
        {
            world.Begin(layout);
            Transform token = RequireActive("Flight token").transform;
            Material gold = token.GetComponent<MeshRenderer>().sharedMaterial;
            Require(gold.shader.name == "WarmFront/Flight Gold" && gold.shader.isSupported,
                "The pickup did not use the lens fade shader.");
            Vector3 center = token.position;
            Vector3 bypass = center + Vector3.down * 8f;
            Vector3 forward = Vector3.forward * 12f;
            Require(world.Collect(bypass - forward, bypass + forward) == 0, "A distant coin was taken.");
            world.Advance(bypass + forward, 0.3f);
            Require(token.gameObject.activeSelf && token.localScale == Vector3.one && token.position == center,
                "A missed coin vanished or shrank between the glider and the camera.");
            world.Advance(bypass + Vector3.forward * 56f, 1.2f);
            Require(token.gameObject.activeSelf, "A missed coin was removed before clearing the lens.");

            world.Begin(layout);
            token = RequireActive("Flight token").transform;
            center = token.position;
            Require(world.Collect(center, center) == 1, "A coin with a direct hit did not pay once.");
            Require(world.Collect(center, center) == 0, "A pickup in progress awarded another coin.");
            world.Advance(center + Vector3.forward * 3f, 0.075f);
            Require(token.gameObject.activeSelf && token.localScale.x > 0.1f && token.localScale.x < 0.9f,
                "The coin disappeared without travelling towards the glider.");
            RequireActive("Mint glint");
            world.Advance(center + forward, 0.35f);
            Require(token.gameObject.activeSelf == false && FindActive("Mint glint") == null,
                "The finished pickup survived its collection animation.");
        }

        private static void CheckDeparture(EndlessLandscape world, PostalLane lane, EndlessRun run, Vector3 start,
            Transform biplane, float clock)
        {
            Vector3 last = biplane.position;
            Vector3 previous = start;
            int fare = run.Coins;
            for (int tick = 1; tick <= 95; tick++)
            {
                float time = tick * 0.02f;
                Vector3 point = lane.Sample(start.z + 44f * time);
                AdvanceMail(run, point, 0.02f);
                GliderSweep pilot = SampleSweep(previous, point);
                CourierContact contact = world.UpdateCourier(run.Post.Leg, run.Post.Chase, pilot, clock + time);
                world.DrawMail(1f, new Pose(point, Quaternion.identity));
                Require(contact == CourierContact.None && run.Coins == fare, "Departure gave a second reward.");
                Require((biplane.position - last).sqrMagnitude < 6f, "The biplane jumped away after the handoff.");
                if (tick <= 25)
                {
                    Require(biplane.gameObject.activeSelf && biplane.localScale == Vector3.one,
                        "The biplane disappeared on contact.");
                }

                last = biplane.position;
                previous = point;
            }

            Require(last.y > start.y + 35f, "The departing courier did not climb.");
            Require(FindActive("Mail in transit") == null, "The glider kept the delivered letter.");
        }

        private void CaptureStationDelivery(EndlessLandscape world, LandscapeLayout layout, EndlessView view,
            Transform craft, Camera camera, float noon)
        {
            PostalLane lane = new PostalLane();
            lane.SetCourse(layout, 0);
            world.Begin(layout);
            EndlessRun run = new EndlessRun(new HangarProgress(), new RouteTicket(LandscapeSeed + 1));
            PostalFlight post = run.Post;
            Vector3 letter = lane.Letter;
            GliderSweep pickup = SampleSweep(letter, letter);
            AdvanceMail(run, letter, 1f);
            world.UpdateCourier(0, post.Chase, pickup, noon);
            Require(world.TryTouchLetter(pickup) && post.TryCollectEnvelope(), "The second test missed its letter.");
            world.UpdateCourier(0, post.Chase, pickup, noon);
            Vector3 previous = letter;
            bool isMarked = false;
            for (int tick = 1; tick <= 550; tick++)
            {
                float time = tick * 0.02f;
                Vector3 point = lane.Sample(letter.z + 44f * time);
                float turn = Mathf.SmoothStep(0f, 1f, time * 0.66f);
                point.x += 24f * turn * Mathf.SmoothStep(1f, 0f, (time - 8.6f) / 0.9f);
                AdvanceMail(run, point, 0.02f);
                GliderSweep pilot = SampleSweep(previous, point);
                CourierContact contact = world.UpdateCourier(post.Leg, post.Chase, pilot, noon + time);
                world.DrawMail(1f, new Pose(point, Quaternion.identity));
                previous = point;
                Require(contact == CourierContact.None, "Flying alongside the plane was enough to deliver mail.");
                if (post.ReadFrame().Signal == DispatchSignal.Approach)
                {
                    isMarked = true;
                    RequireActive("Mail in transit");
                    Require(run.Coins == 0, "The station paid before the distance marker.");
                }

                if (tick == 488)
                {
                    RequireActive("Delivery chute");
                    DisplayMail(view, run);
                    CaptureBiome("13-post-office", point, noon + time, world, craft, camera, 0f);
                }
            }

            Require(isMarked && run.Coins == PostalFlight.StandardReward && post.Delivered == 1 && post.Express == 0,
                "Station delivery was not clearly marked or paid.");
            Require(FindActive("Delivery chute") == null && FindActive("Mail in transit") == null,
                "The previous delivery leaked into the next leg.");
        }
    }
}
