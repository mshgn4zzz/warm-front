using UnityEngine;

namespace WarmFront.Editor
{
    public static class WingProfiles
    {
        public static Vector4[] CreateThermal()
        {
            return new[]
            {
                new Vector4(0f, 0f, 1.08f, -1.03f), new Vector4(2.6f, 0.1f, 0.94f, -0.81f),
                new Vector4(2.88f, 0.14f, 0.93f, -0.77f), new Vector4(4.4f, 0.34f, 0.77f, -0.73f),
                new Vector4(5.41f, 0.59f, 0.46f, -0.72f), new Vector4(5.78f, 1.13f, -0.02f, -0.71f)
            };
        }

        public static Vector4[] CreateSprint()
        {
            return new[]
            {
                new Vector4(0f, 0f, 1.37f, -1.07f), new Vector4(1.34f, 0.2f, 0.96f, -1.68f),
                new Vector4(1.65f, 0.25f, 0.83f, -1.76f), new Vector4(2.15f, 0.31f, 0.62f, -1.89f),
                new Vector4(4.62f, 0.32f, -0.43f, -2.35f), new Vector4(5.35f, 0.2f, -1.39f, -2.51f)
            };
        }

        public static Vector4[] CreateRay()
        {
            return new[]
            {
                new Vector4(0f, 0f, 1.34f, -1.09f), new Vector4(1.85f, 0.09f, 0.83f, -1.8f),
                new Vector4(2.27f, 0.11f, 0.61f, -2.13f), new Vector4(2.61f, 0.15f, 0.37f, -2.23f),
                new Vector4(5.43f, 0.34f, -1.73f, -2.48f), new Vector4(5.61f, 0.91f, -2.17f, -2.47f)
            };
        }

        public static Vector4[] CreateSickle()
        {
            return new[]
            {
                new Vector4(0f, 0f, 0.75f, -1.04f), new Vector4(2.04f, 0.07f, 1.38f, -0.61f),
                new Vector4(2.49f, 0.08f, 1.52f, -0.35f), new Vector4(3.21f, 0.14f, 1.76f, 0.05f),
                new Vector4(4.85f, 0.34f, 2.21f, 1.13f), new Vector4(5.28f, 0.79f, 2.45f, 1.91f)
            };
        }

        public static Vector4[] CreateGull()
        {
            return new[]
            {
                new Vector4(0f, 0f, 1.01f, -1.03f), new Vector4(1.77f, 0.83f, 1.4f, -0.66f),
                new Vector4(2.12f, 0.89f, 1.46f, -0.5f), new Vector4(3.43f, 0.44f, 0.96f, -0.59f),
                new Vector4(4.96f, 0.07f, 0.41f, -0.76f), new Vector4(5.56f, 0.27f, -0.28f, -0.91f)
            };
        }

        public static Vector4[] CreateStandard()
        {
            return new[]
            {
                new Vector4(0f, 0f, 1.24f, -1.04f), new Vector4(1.67f, 0.21f, 0.91f, -1.26f),
                new Vector4(1.93f, 0.24f, 0.85f, -1.28f), new Vector4(3.31f, 0.38f, 0.42f, -1.28f),
                new Vector4(5.23f, 0.54f, -0.04f, -0.99f), new Vector4(5.48f, 0.91f, -0.41f, -0.97f)
            };
        }

        public static Vector4[] CreatePetrel()
        {
            return new[]
            {
                new Vector4(0f, 0f, 1.1f, -1.02f), new Vector4(1.25f, -0.42f, 0.81f, -1.38f),
                new Vector4(2.2f, -0.51f, 0.69f, -1.42f), new Vector4(3.55f, -0.18f, 0.5f, -1.07f),
                new Vector4(4.89f, 0.6f, -0.22f, -1.3f), new Vector4(5.56f, 0.93f, -1.16f, -1.56f)
            };
        }

        public static Vector4[] CreateComet()
        {
            return new[]
            {
                new Vector4(0f, 0f, 1.27f, -1.04f), new Vector4(1.6f, 0.18f, 0.44f, -1.87f),
                new Vector4(2.63f, 0.38f, 0.24f, -2.34f), new Vector4(3.2f, 0.48f, -0.23f, -2.38f),
                new Vector4(4.3f, 0.56f, -1.54f, -2.96f), new Vector4(5.15f, 0.6f, -3.45f, -3.62f)
            };
        }

        public static Vector4[] CreateHeron()
        {
            return new[]
            {
                new Vector4(0f, 0f, 0.95f, -1.03f), new Vector4(1.8f, 0.06f, 0.81f, -0.97f),
                new Vector4(3.8f, 0.13f, 0.74f, -0.68f), new Vector4(5.6f, 0.2f, 0.48f, -0.59f),
                new Vector4(6.11f, 0.43f, 0.28f, -0.61f), new Vector4(6.2f, 1.24f, -0.1f, -0.68f),
                new Vector4(6.24f, 1.56f, -0.54f, -0.77f)
            };
        }

        public static Vector4[] CreateEllipse()
        {
            return new[]
            {
                new Vector4(0f, 0f, 1.28f, -1.03f), new Vector4(1.2f, 0.09f, 1.49f, -1.32f),
                new Vector4(2.62f, 0.21f, 1.54f, -1.56f), new Vector4(3.56f, 0.24f, 1.33f, -1.41f),
                new Vector4(4.16f, 0.24f, 0.88f, -0.92f), new Vector4(4.37f, 0.27f, 0.5f, -0.6f),
                new Vector4(4.46f, 0.3f, 0.03f, -0.14f)
            };
        }

        public static Vector4[] CreateMantis()
        {
            return new[]
            {
                new Vector4(0f, 0f, 1.07f, -1.02f), new Vector4(1.2f, 0.42f, 1.21f, -0.62f),
                new Vector4(2.56f, 0.64f, 0.74f, -0.48f), new Vector4(3.4f, 0.57f, 0.94f, -0.29f),
                new Vector4(4.74f, 0.31f, 1.61f, 0.29f), new Vector4(5.43f, 0.32f, 2.07f, 1.66f)
            };
        }

        public static Vector4[] CreateMerlin()
        {
            return new[]
            {
                new Vector4(0f, 0f, 1.19f, -1.01f), new Vector4(1.7f, 0.41f, 0.53f, -1.61f),
                new Vector4(2.7f, 0.49f, 0.12f, -1.98f), new Vector4(3.1f, 0.5f, 0.28f, -1.79f),
                new Vector4(4.76f, 0.52f, -0.47f, -2.11f), new Vector4(5.12f, 0.32f, -0.77f, -2.14f),
                new Vector4(5.34f, -0.52f, -1.65f, -2.25f)
            };
        }
    }
}
