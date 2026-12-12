using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.Endless.Unity
{
    public readonly struct FlightInsignia
    {
        private const float AtlasLength = RouteTicket.RegionLength * FlightJournal.RegionCount;
        private const float CompletePainting = AtlasLength * 4f;

        public FlightInsignia(HangarProgress progress)
        {
            Print = Vector4.zero;
            Trace = Color.white;
            if (progress == null)
            {
                return;
            }

            FlightJournal book = progress.Journal;
            Trace = ReadTrace(book.Trace);
            if (book.IsDecorationHidden || book.LongestRoute < FlightJournal.BadgeDistance)
            {
                return;
            }

            float atlas = 0f;
            float line = 0f;
            if (book.LongestRoute >= FlightJournal.RegionCount)
            {
                atlas = 1f;
                line = Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(AtlasLength, CompletePainting, progress.BestDistance));
            }

            Print = new Vector4(1f, atlas, line, 0f);
        }

        public Vector4 Print { get; }
        public Color Trace { get; }

        private static Color ReadTrace(int trace)
        {
            switch (trace)
            {
                case 1:
                    return new Color32(54, 247, 232, 255);

                case 2:
                    return new Color32(255, 104, 87, 255);

                case 3:
                    return new Color32(255, 195, 43, 255);

                case 4:
                    return new Color32(180, 129, 255, 255);

                case 5:
                    return new Color32(160, 255, 87, 255);

                default:
                    return Color.white;
            }
        }
    }
}
