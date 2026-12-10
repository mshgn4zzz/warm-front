using System;

namespace WarmFront.Application.Endless
{
    public readonly struct AudioSettingsFrame
    {
        public AudioSettingsFrame(float music, float effects)
        {
            Music = Math.Clamp(music, 0f, 1f);
            Effects = Math.Clamp(effects, 0f, 1f);
        }

        public float Music { get; }
        public float Effects { get; }
    }
}
