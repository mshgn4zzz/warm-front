using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessWorld
{
    public readonly struct CourierPose
    {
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

        public CourierContact CheckContact(in GliderSweep pilot, in CourierPose previous)
        {
            if (Mathf.Abs(pilot.Position.z - Bag.z) > 24f)
            {
                return CourierContact.None;
            }

            if (pilot.IsTouching(previous.Bag, Bag, Tilt, new Vector3(3.05f, 2.07f, 1.33f)))
            {
                return CourierContact.Mailbag;
            }

            if (IsTouchingPart(pilot, previous, new Vector3(0f, 0f, 0.13f), new Vector3(1.16f, 1.15f, 3.09f)) ||
                IsTouchingPart(pilot, previous, new Vector3(0f, 2.1f, 0.86f), new Vector3(8.17f, 0.23f, 1.13f)) ||
                IsTouchingPart(pilot, previous, new Vector3(0f, -0.5f, 0.09f), new Vector3(7.28f, 0.23f, 1.13f)) ||
                IsTouchingPart(pilot, previous, new Vector3(0f, 0.31f, -4.13f), new Vector3(3.08f, 0.39f, 0.86f)) ||
                IsTouchingPart(pilot, previous, new Vector3(0f, 1f, -4.67f), new Vector3(0.23f, 1.04f, 0.59f)))
            {
                return CourierContact.Airframe;
            }

            return CourierContact.None;
        }

        private bool IsTouchingPart(in GliderSweep pilot, in CourierPose previous, Vector3 offset, Vector3 size)
        {
            Vector3 start = previous.Position + previous.Rotation * offset;
            return pilot.IsTouching(start, Position + Rotation * offset, Rotation, size);
        }
    }
}
