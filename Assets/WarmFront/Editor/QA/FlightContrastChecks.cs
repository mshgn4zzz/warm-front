using System;
using UnityEngine;

namespace WarmFront.Editor.QA
{
    public static class FlightContrastChecks
    {
        private const int MinimumGliderRange = 130;
        private const int MinimumRouteRange = 75;
        private const int LowerMedianLimit = 45;
        private const int UpperMedianLimit = 230;
        private const int TailDivisor = 40;

        public static void Validate(string name, Color32[] pixels, int width, int height)
        {
            Rect gliderBand = Rect.MinMaxRect(0.12f, 0.617f, 0.88f, 0.685f);
            Rect routeBand = Rect.MinMaxRect(0.20f, 0.46f, 0.80f, 0.606f);
            Rect horizonBand = Rect.MinMaxRect(0.08f, 0.245f, 0.92f, 0.405f);
            int glider = ReadRange(pixels, width, height, gliderBand, out _);
            int route = ReadRange(pixels, width, height, routeBand, out int middle);
            int horizon = ReadRange(pixels, width, height, horizonBand, out _);
            string sample = $"{name} glider={glider}, route={route}, horizon={horizon}, route median={middle}";

            if (glider < MinimumGliderRange || route < MinimumRouteRange || route < horizon ||
                middle < LowerMedianLimit || middle > UpperMedianLimit)
            {
                throw new InvalidOperationException("Low flight readability in " + sample);
            }

            Debug.Log("Flight contrast " + sample);
        }

        private static int ReadRange(Color32[] pixels, int width, int height, Rect band, out int middle)
        {
            int left = Mathf.CeilToInt(width * band.xMin);
            int right = Mathf.FloorToInt(width * band.xMax);
            int top = Mathf.CeilToInt(height * band.yMin);
            int bottom = Mathf.FloorToInt(height * band.yMax);
            int[] bins = new int[256];
            for (int y = top; y < bottom; y++)
            {
                int row = (height - 1 - y) * width;
                for (int x = left; x < right; x++)
                {
                    Color32 pixel = pixels[row + x];
                    int luma = (54 * pixel.r + 183 * pixel.g + 19 * pixel.b + 128) >> 8;
                    bins[luma]++;
                }
            }

            int count = (right - left) * (bottom - top);
            middle = ReadRank(bins, count / 2);
            int low = ReadRank(bins, count / TailDivisor);
            int high = ReadRank(bins, count * (TailDivisor - 1) / TailDivisor);
            return high - low;
        }

        private static int ReadRank(int[] bins, int rank)
        {
            for (int value = 0; value < bins.Length; value++)
            {
                rank -= bins[value];
                if (rank < 0)
                {
                    return value;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(rank));
        }
    }
}
