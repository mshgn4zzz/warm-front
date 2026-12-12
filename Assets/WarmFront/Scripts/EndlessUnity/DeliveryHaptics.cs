using UnityEngine;
using UnityEngine.Android;

namespace WarmFront.Endless.Unity
{
    public static class DeliveryHaptics
    {
        public static void Play(bool isDelivery)
        {
            if (UnityEngine.Application.platform != RuntimePlatform.Android)
            {
                return;
            }

            if (isDelivery)
            {
                AndroidApplication.InvokeOnUIThread(Confirm);
            }
            else
            {
                AndroidApplication.InvokeOnUIThread(Tick);
            }
        }

        private static void Tick()
        {
            const int KeyboardTap = 3;
            TryTrigger(KeyboardTap);
        }

        private static void Confirm()
        {
            const int ConfirmAction = 16;
            const int VirtualKey = 1;
            if (TryTrigger(ConfirmAction) == false)
            {
                TryTrigger(VirtualKey);
            }
        }

        private static bool TryTrigger(int effect)
        {
            AndroidJavaObject activity = AndroidApplication.currentActivity;
            if (activity == null)
            {
                return false;
            }

            using AndroidJavaObject window = activity.Call<AndroidJavaObject>("getWindow");
            using AndroidJavaObject decor = window.Call<AndroidJavaObject>("getDecorView");
            return decor.Call<bool>("performHapticFeedback", effect);
        }
    }
}
