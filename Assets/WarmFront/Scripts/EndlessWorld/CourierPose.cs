using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public readonly struct CourierPose
    {
        public const float SatchelScale = 0.45f;
        public const float BasketScale = 0.65f;

        public CourierPose(Vector3 position, Quaternion rotation, Vector3 bag, Quaternion tilt, float time)
        {
            Position = position;
            Rotation = rotation;
            Bag = bag;
            Tilt = tilt;
            Time = time;
        }

        public Vector3 Position { get; }
        public Quaternion Rotation { get; }
        public Vector3 Bag { get; }
        public Quaternion Tilt { get; }
        public float Time { get; }

        public CourierContact CheckContact(in GliderSweep pilot, in CourierPose previous,
            CourierKind kind = CourierKind.Biplane)
        {
            if (Mathf.Abs(pilot.Position.z - Bag.z) > 24f)
            {
                return CourierContact.None;
            }

            bool isBasket = kind == CourierKind.Airship || kind == CourierKind.Balloon;
            Vector3 hold = new Vector3(3.05f, 2.07f, 1.33f) * SatchelScale;
            if (isBasket)
            {
                hold = new Vector3(3.05f, 2.07f, 1.91f) * BasketScale;
            }

            if (pilot.IsTouching(previous.Bag, Bag, Tilt, hold + Vector3.one * 0.26f))
            {
                return CourierContact.Mailbag;
            }

            if (isBasket)
            {
                return CourierContact.None;
            }

            if (IsTouchingHull(pilot, previous, kind))
            {
                return CourierContact.Airframe;
            }

            return CourierContact.None;
        }

        private bool IsTouchingHull(in GliderSweep pilot, in CourierPose previous, CourierKind kind)
        {
            switch (kind)
            {
                case CourierKind.Floatplane:
                    Vector3 size = new Vector3(0.58f, 0.48f, 3.48f);
                    return IsTouchingPart(pilot, previous, Vector3.zero, new Vector3(1.22f, 1.19f, 3.34f)) ||
                        IsTouchingPart(pilot, previous, new Vector3(0f, 2.1f, 0.45f), new Vector3(9.62f, 0.24f, 1f)) ||
                        IsTouchingPart(pilot, previous, new Vector3(-2.11f, -2.49f, 0.38f), size) ||
                        IsTouchingPart(pilot, previous, new Vector3(2.11f, -2.49f, 0.38f), size) ||
                        IsTouchingPart(pilot, previous, new Vector3(0f, 0.1f, -5.38f), new Vector3(3.54f, 0.3f, 1f));

                case CourierKind.Helicopter:
                    return IsTouchingPart(pilot, previous, Vector3.forward * 0.51f, new Vector3(1.84f, 1.82f, 2.84f)) ||
                        IsTouchingPart(pilot, previous, Vector3.back * 5.12f, new Vector3(0.54f, 0.57f, 3.19f));

                case CourierKind.Racer:
                    return IsTouchingPart(pilot, previous, Vector3.zero, new Vector3(0.94f, 0.87f, 3.6f)) ||
                        IsTouchingPart(pilot, previous, new Vector3(0f, 0.1f, -0.65f),
                            new Vector3(3.8f, 0.29f, 1.3f)) ||
                        IsTouchingPart(pilot, previous, new Vector3(0f, 0.5f, -1.65f), new Vector3(7.5f, 0.33f, 0.58f));
            }

            return IsTouchingPart(pilot, previous, new Vector3(0f, 0f, 0.13f), new Vector3(1.16f, 1.15f, 3.09f)) ||
                IsTouchingPart(pilot, previous, new Vector3(0f, 2.1f, 0.86f), new Vector3(8.17f, 0.23f, 1.13f)) ||
                IsTouchingPart(pilot, previous, new Vector3(0f, -0.5f, 0.09f), new Vector3(7.28f, 0.23f, 1.13f)) ||
                IsTouchingPart(pilot, previous, new Vector3(0f, 0.31f, -4.13f), new Vector3(3.08f, 0.39f, 0.86f)) ||
                IsTouchingPart(pilot, previous, new Vector3(0f, 1f, -4.67f), new Vector3(0.23f, 1.04f, 0.59f));
        }

        private bool IsTouchingPart(in GliderSweep pilot, in CourierPose previous, Vector3 offset, Vector3 size)
        {
            Vector3 start = previous.Position + previous.Rotation * offset;
            return pilot.IsTouching(start, Position + Rotation * offset, Rotation, size);
        }
    }
}
