using System;
using WarmFront.Domain.Endless;

namespace WarmFront.EndlessChecks
{
    public static class RegionChecks
    {
        public static void ValidateRotation()
        {
            const int Count = 8;
            for (int seed = 0; seed < 512; seed++)
            {
                RegionSequence sequence = new RegionSequence(seed, Count);
                int previous = -1;
                for (int group = -3; group < 21; group++)
                {
                    int mask = 0;
                    for (int index = 0; index < Count; index++)
                    {
                        int region = sequence.Read(group * Count + index);
                        if (region == previous || (mask & (1 << region)) != 0)
                        {
                            throw new InvalidOperationException("The route repeated a region.");
                        }

                        previous = region;
                        mask |= 1 << region;
                    }
                }

                if (sequence.Read(0) != seed % Count)
                {
                    throw new InvalidOperationException("Unexpected launch site.");
                }
            }
        }

        public static void ValidateStreaming()
        {
            RegionSequence continuous = new RegionSequence(78655, 6);
            RegionSequence seeking = new RegionSequence(78655, 6);
            Random random = new Random(198);
            for (int index = -12; index < 2048; index++)
            {
                seeking.Read(random.Next(-5000, 5000));
                if (seeking.Read(index) != continuous.Read(index))
                {
                    throw new InvalidOperationException("The route changed after a region was evicted.");
                }
            }
        }
    }
}
