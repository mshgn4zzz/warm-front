using System;

namespace WarmFront.Domain.Endless
{
    public class RegionSequence
    {
        private const int CacheSize = 3;

        private readonly int _seed;
        private readonly int _count;
        private readonly int[][] _orders = new int[CacheSize][];
        private readonly int[] _cached = new int[CacheSize];

        public RegionSequence(int seed, int count)
        {
            if (count < 3)
            {
                throw new ArgumentOutOfRangeException(nameof(count), "At least three regions are required.");
            }

            _seed = seed;
            _count = count;
            for (int i = 0; i < CacheSize; i++)
            {
                _orders[i] = new int[count];
                _cached[i] = int.MinValue;
            }
        }

        public int Read(int region)
        {
            int index = Wrap(region, _count);
            int group = (int)(((long)region - index) / _count);
            int slot = Wrap(group, CacheSize);
            if (_cached[slot] != group)
            {
                Shuffle(_orders[slot], group);
                _cached[slot] = group;
            }

            return _orders[slot][index];
        }

        private static int Wrap(int number, int modulus)
        {
            int index = number % modulus;
            if (index < 0)
            {
                index += modulus;
            }

            return index;
        }

        private static void Swap(int[] order, int a, int b)
        {
            int previous = order[a];
            order[a] = order[b];
            order[b] = previous;
        }

        private int ReadFirst(int group)
        {
            return Wrap(unchecked(_seed + group * 7919), _count);
        }

        private void Shuffle(int[] order, int group)
        {
            for (int i = 0; i < _count; i++)
            {
                order[i] = i;
            }

            Swap(order, 0, ReadFirst(group));
            Random random = new Random(unchecked(_seed ^ (group * 104729)));
            for (int i = _count - 1; i > 1; i--)
            {
                Swap(order, i, random.Next(1, i + 1));
            }

            int last = _count - 1;
            if (order[last] == ReadFirst(group + 1))
            {
                Swap(order, last, random.Next(1, last));
            }
        }
    }
}
