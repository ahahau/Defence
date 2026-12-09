namespace Code.Habitat
{
    /// <summary>
    /// 시드 + 줄기 + 자리로 뽑는 난수. 같은 판에서 같은 자리면 늘 같은 값이라 다시 불러도 결과가 바뀌지 않는다.
    /// 시드는 판 상태가 들고 있고 여기에는 상태가 없다(FTL의 RunRandom 시드와 섞지 않는다).
    /// </summary>
    public static class HabitatRandom
    {
        /// <summary>[0, 1) 사이 값.</summary>
        public static double Value(int seed, HabitatRandomStream stream, int a, int b = 0)
        {
            uint h = Hash(seed, (int)stream, a, b);
            return (h >> 8) / 16777216.0;
        }

        /// <summary>[0, count) 사이 정수. count가 1보다 작으면 0이다.</summary>
        public static int Range(int seed, HabitatRandomStream stream, int count, int a, int b = 0)
        {
            if (count <= 1) return 0;
            int value = (int)(Value(seed, stream, a, b) * count);
            return value >= count ? count - 1 : value;
        }

        private static uint Hash(int seed, int stream, int a, int b)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = Mix(h, (uint)seed);
                h = Mix(h, (uint)stream);
                h = Mix(h, (uint)a);
                h = Mix(h, (uint)b);
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return h;
            }
        }

        private static uint Mix(uint h, uint value)
        {
            unchecked
            {
                h ^= value;
                h *= 16777619u;
                h ^= h >> 13;
                return h;
            }
        }
    }
}
