using System;

namespace WarmFront.Presentation.Endless
{
    public class WingFoldGesture
    {
        public const float DialRadius = 83f;
        public const float GripTravel = 46f;
        public const float FoldDistance = DialRadius + 23f;

        private const float ReleaseDistance = DialRadius - 5f;
        private const float MaximumSideRatio = 0.8f;
        private const float SideFade = 0.35f;
        private const float BottomPadding = 12f;
        private const float MinimumScale = 0.5f;

        public bool IsFolded { get; private set; }
        public float Scale { get; private set; } = 1f;
        public float ExtraTravel { get; private set; }

        public void Begin(float roomBelow)
        {
            Release();
            Scale = Math.Clamp(roomBelow / (FoldDistance + BottomPadding), MinimumScale, 1f);
        }

        public void Drag(float horizontal, float vertical)
        {
            float down = -vertical / Scale;
            if (down <= ReleaseDistance)
            {
                IsFolded = false;
            }

            if (down <= GripTravel)
            {
                ExtraTravel = 0f;
                return;
            }

            float sideRatio = MathF.Abs(horizontal / vertical);
            if (down >= FoldDistance && sideRatio <= MaximumSideRatio)
            {
                IsFolded = true;
            }

            float alignment = 1f - Math.Clamp((sideRatio - MaximumSideRatio) / SideFade, 0f, 1f);
            ExtraTravel = (MathF.Min(down, FoldDistance) - GripTravel) * alignment;
        }

        public void Release()
        {
            IsFolded = false;
            ExtraTravel = 0f;
        }
    }
}
