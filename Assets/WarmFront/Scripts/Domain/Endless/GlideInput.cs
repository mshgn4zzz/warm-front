using System;

namespace WarmFront.Domain.Endless
{
    public readonly struct GlideInput
    {
        public GlideInput(float bank, float pitch, bool isFolded)
        {
            if (float.IsFinite(bank) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(bank));
            }

            if (float.IsFinite(pitch) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(pitch));
            }

            Bank = Math.Clamp(bank, -1f, 1f);
            Pitch = Math.Clamp(pitch, -1f, 1f);
            IsFolded = isFolded;
        }

        public float Bank { get; }
        public float Pitch { get; }
        public bool IsFolded { get; }
    }
}
