using UnityEngine;

namespace WarmFront.Editor
{
    public static class CanopyProfiles
    {
        public static Vector4[] CreateBubble(float height, float length)
        {
            return new[]
            {
                new Vector4(0.06f, 0.04f, 0.29f, -0.75f * length),
                new Vector4(0.36f, 0.31f * height, 0.42f, -0.32f * length),
                new Vector4(0.45f, 0.45f * height, 0.43f, 0.48f * length),
                new Vector4(0.34f, 0.29f * height, 0.4f, 1.24f * length),
                new Vector4(0.05f, 0.03f, 0.26f, 1.92f * length)
            };
        }

        public static Vector4[] CreateTandem()
        {
            return new[]
            {
                new Vector4(0.06f, 0.04f, 0.29f, -1.12f),
                new Vector4(0.38f, 0.39f, 0.45f, -0.85f),
                new Vector4(0.41f, 0.50f, 0.45f, -0.37f),
                new Vector4(0.37f, 0.35f, 0.45f, 0.28f),
                new Vector4(0.45f, 0.48f, 0.45f, 0.75f),
                new Vector4(0.36f, 0.34f, 0.40f, 1.42f),
                new Vector4(0.05f, 0.04f, 0.24f, 2.15f)
            };
        }

        public static Vector4[] CreateWedge()
        {
            return new[]
            {
                new Vector4(0.06f, 0.04f, 0.25f, -0.94f),
                new Vector4(0.36f, 0.22f, 0.38f, -0.8f),
                new Vector4(0.46f, 0.39f, 0.44f, 0.05f),
                new Vector4(0.44f, 0.47f, 0.44f, 0.66f),
                new Vector4(0.39f, 0.26f, 0.4f, 1.1f),
                new Vector4(0.06f, 0.02f, 0.29f, 1.74f)
            };
        }

        public static Vector4[] CreateSkylight()
        {
            return new[]
            {
                new Vector4(0.08f, 0.04f, 0.29f, -0.71f),
                new Vector4(0.43f, 0.46f, 0.39f, -0.43f),
                new Vector4(0.49f, 0.55f, 0.44f, 0.06f),
                new Vector4(0.48f, 0.54f, 0.43f, 0.89f),
                new Vector4(0.42f, 0.45f, 0.42f, 1.18f),
                new Vector4(0.1f, 0.05f, 0.24f, 1.67f)
            };
        }

        public static Vector4[] CreateStreamliner()
        {
            return new[]
            {
                new Vector4(0.04f, 0.04f, 0.21f, -1.28f),
                new Vector4(0.29f, 0.18f, 0.38f, -0.63f),
                new Vector4(0.4f, 0.28f, 0.46f, 0.36f),
                new Vector4(0.42f, 0.30f, 0.47f, 1.03f),
                new Vector4(0.36f, 0.19f, 0.41f, 1.3f),
                new Vector4(0.05f, 0.05f, 0.22f, 2.13f)
            };
        }

        public static Vector4[] CreateObserver()
        {
            return new[]
            {
                new Vector4(0.06f, 0.04f, 0.31f, -0.66f),
                new Vector4(0.43f, 0.3f, 0.46f, -0.07f),
                new Vector4(0.56f, 0.64f, 0.46f, 0.65f),
                new Vector4(0.54f, 0.61f, 0.50f, 0.99f),
                new Vector4(0.44f, 0.4f, 0.42f, 1.34f),
                new Vector4(0.06f, 0.05f, 0.21f, 1.56f)
            };
        }

        public static Vector4[] CreateLantern()
        {
            return new[]
            {
                new Vector4(0.08f, 0.04f, 0.32f, -0.92f),
                new Vector4(0.44f, 0.49f, 0.43f, -0.62f),
                new Vector4(0.46f, 0.58f, 0.46f, -0.35f),
                new Vector4(0.42f, 0.47f, 0.46f, 0.25f),
                new Vector4(0.38f, 0.38f, 0.42f, 0.84f),
                new Vector4(0.31f, 0.23f, 0.38f, 1.25f),
                new Vector4(0.04f, 0.03f, 0.24f, 1.99f)
            };
        }

        public static Vector4[] CreateEclipse()
        {
            return new[]
            {
                new Vector4(0.06f, 0.04f, 0.28f, -1.05f),
                new Vector4(0.34f, 0.24f, 0.4f, -0.75f),
                new Vector4(0.5f, 0.39f, 0.47f, -0.05f),
                new Vector4(0.51f, 0.43f, 0.45f, 0.34f),
                new Vector4(0.35f, 0.25f, 0.42f, 1.21f),
                new Vector4(0.04f, 0.04f, 0.23f, 1.73f)
            };
        }

        public static Vector4[] CreateIce()
        {
            return new[]
            {
                new Vector4(0.08f, 0.06f, 0.3f, -0.68f),
                new Vector4(0.31f, 0.34f, 0.42f, -0.42f),
                new Vector4(0.48f, 0.42f, 0.46f, 0.22f),
                new Vector4(0.5f, 0.62f, 0.44f, 0.72f),
                new Vector4(0.45f, 0.28f, 0.41f, 1.28f),
                new Vector4(0.07f, 0.04f, 0.23f, 1.6f)
            };
        }
    }
}
