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
            const int Leg = 3;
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
            chase.Begin(start.z, (Leg + 1) * RouteTicket.MailInterval - ExpressChase.RunOut, Speed);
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
            for (int tick = 1; tick <= 155; tick++)
            {
                float time = tick * 0.02f;
                Vector3 point = lane.Sample(start.z + 44f * time);
                AdvanceMail(run, point, 0.02f);
                GliderSweep pilot = SampleSweep(previous, point);
                CourierContact contact = world.UpdateCourier(run.Post.Leg, run.Post.Chase, pilot, clock + time);
                world.DrawMail(1f, new Pose(point, Quaternion.identity));
                Require(contact == CourierContact.None && run.Coins == fare, "Departure gave a second reward.");
                Require((biplane.position - last).sqrMagnitude < 6f, "The biplane jumped away after the handoff.");
                if (tick <= 55)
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
            Transform craft, Camera camera, float noon, bool isThroughRing)
        {
            PostalLane lane = new PostalLane();
            lane.SetCourse(layout, 0);
            world.Begin(layout);
            EndlessRun run = new EndlessRun(new HangarProgress(), new RouteTicket(59314017));
            PostalFlight post = run.Post;
            Vector3 letter = lane.Letter;
            GliderSweep pickup = SampleSweep(letter, letter);
            AdvanceMail(run, letter, 1f);
            world.UpdateCourier(0, post.Chase, pickup, noon);
            Require(world.TryTouchLetter(pickup) && post.TryCollectEnvelope(), "The second test missed its letter.");
            world.UpdateCourier(0, post.Chase, pickup, noon);
            Transform satchel = RequireActive("Courier mailbag").transform;
            Transform hull = RequireActive("Red post biplane").transform;
            Vector3 previous = letter;
            int postage = post.Chase.Order.ReadFare(false, 1);
            bool isMarked = false;
            bool isReeledIn = false;
            Vector3 aim = Vector3.zero;
            int resolved = 0;
            for (int tick = 1; tick <= 2600; tick++)
            {
                float time = tick * 0.02f;
                float z = letter.z + 44f * time;
                Vector3 point = layout.GetRoute(z);
                if (z < RouteTicket.MailInterval)
                {
                    point = lane.Sample(z);
                }

                point.x += 26f * Mathf.SmoothStep(0f, 1f, time * 0.66f);
                if (isMarked)
                {
                    float blend = Mathf.SmoothStep(0f, 1f, (point.z - aim.z + 224f) / 160f);
                    point = Vector3.Lerp(point, new Vector3(aim.x, aim.y, point.z), blend);
                }

                AdvanceMail(run, point, 0.02f);
                GliderSweep pilot = SampleSweep(previous, point);
                CourierContact contact = world.UpdateCourier(post.Leg, post.Chase, pilot, noon + time);
                world.DrawMail(1f, new Pose(point, Quaternion.identity));
                previous = point;
                if (post.Chase.IsActive)
                {
                    Require(FindActive("Reserve post office") == null, "A station appeared before the courier left.");
                    Require(contact == CourierContact.None, "Flying alongside the plane was enough to deliver mail.");
                    if (point.z > post.Chase.Position + 11f)
                    {
                        Require((satchel.position - hull.position).sqrMagnitude < 16f,
                            "The bag remained in the camera path after overtaking.");
                        isReeledIn = true;
                    }
                }

                if (post.Chase.IsDiverted && post.Chase.RingDistance - point.z > DeliveryRing.RevealDistance)
                {
                    Require(FindActive("Reserve post office") == null, "The reserve station appeared too early.");
                    continue;
                }

                if (post.Chase.IsDiverted && isMarked == false)
                {
                    isMarked = true;
                    RequireActive("Mail in transit");
                    RequireActive("Reserve post office");
                    Require(world.TryReadTarget(false, out aim), "The reserve ring had no approach point.");
                    Vector3 center = RequireActive("Airmail drop ring").transform.position;
                    Require(aim == center, "The HUD did not point through the ring.");
                    Bounds hoop = RequireActive("Airmail drop ring").GetComponent<MeshFilter>().sharedMesh.bounds;
                    Require(hoop.size.y > 36f && hoop.size.z < 5f, "The mail ring must stand upright.");
                    Require(aim.z - point.z > 387f && aim.z - point.z <= DeliveryRing.RevealDistance,
                        "The station was revealed at the wrong distance.");
                    if (isThroughRing == false)
                    {
                        aim.x += 27f;
                    }
                }

                if (isMarked && isThroughRing && aim.z - point.z > 103f && aim.z - point.z <= 103.88f)
                {
                    DisplayMail(view, run);
                    CaptureBiome("13-approach", point, noon + time, world, craft, camera);
                }

                if (contact != CourierContact.None)
                {
                    Require(isThroughRing && contact == CourierContact.Ring, "Unintended delivery near the station.");
                    Require(run.TryHandoff(contact), "The ring refused a valid delivery.");
                    Require(run.TryHandoff(contact) == false, "The same ring paid twice.");
                    RequireActive("Postal confirmation flag");
                    RequireActive("Post office dove");
                    resolved = tick;
                }
                else if (post.Chase.IsLost && resolved == 0)
                {
                    Require(isThroughRing == false, "The ring missed the courier's delivery.");
                    resolved = tick;
                }

                if (resolved == 0 || isThroughRing == false)
                {
                    Require(run.Coins == 0 && post.Delivered == 0, "A missed or pending shipment paid a reward.");
                    Require(FindActive("Delivery chute") == null, "A missed parcel opened a parachute.");
                }

                if (resolved > 0 && tick == resolved + 27)
                {
                    DisplayMail(view, run);
                    RequireActive("Mail in transit");
                    if (isThroughRing)
                    {
                        RequireActive("Delivery chute");
                        CaptureBiome("13-post-office", point, noon + time, world, craft, camera, 0f);
                    }
                    else
                    {
                        CaptureBiome("13-lost", point, noon + time, world, craft, camera, 0f);
                    }
                }

                if (resolved > 0 && tick >= resolved + 107)
                {
                    break;
                }
            }

            Require(isReeledIn, "The overtake did not exercise the winch.");
            Require(isMarked && resolved > 0 && post.Express == 0, "The reserve route never resolved.");
            if (isThroughRing)
            {
                Require(run.Coins == postage && post.Delivered == 1, "The post office did not pay the right fare.");
            }

            Require(FindActive("Delivery chute") == null && FindActive("Mail in transit") == null,
                "The previous delivery leaked into the next leg.");
        }
    }
}
