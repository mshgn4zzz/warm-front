using System;

namespace WarmFront.Domain.Endless
{
    public readonly struct GlideTuning
    {
        public const int MaximumLevel = 3;

        public GlideTuning(int glideLevel, int controlLevel, int wingLevel)
            : this(glideLevel, controlLevel, wingLevel, default)
        {
        }

        public GlideTuning(int glideLevel, int controlLevel, int wingLevel, FlightModifiers modifiers)
        {
            GlideLevel = Math.Clamp(glideLevel, 0, MaximumLevel);
            ControlLevel = Math.Clamp(controlLevel, 0, MaximumLevel);
            WingLevel = Math.Clamp(wingLevel, 0, MaximumLevel);
            Modifiers = modifiers;
        }

        public int GlideLevel { get; }
        public int ControlLevel { get; }
        public int WingLevel { get; }
        public FlightModifiers Modifiers { get; }
    }
}
