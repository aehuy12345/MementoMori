namespace Shared.Combat
{
    /// <summary>
    /// RNG tất định (PCG32), chỉ dùng số nguyên. Cùng seed → cùng chuỗi số trên mọi máy.
    /// Dùng thay cho System.Random / UnityEngine.Random trong logic trận.
    /// </summary>
    public sealed class SeededRng
    {
        const ulong Multiplier = 6364136223846793005UL;

        ulong _state;
        readonly ulong _inc;

        public SeededRng(ulong seed, ulong stream = 54UL)
        {
            _inc = (stream << 1) | 1UL;
            _state = 0UL;
            NextUInt();
            _state += seed;
            NextUInt();
        }

        public uint NextUInt()
        {
            ulong old = _state;
            _state = unchecked(old * Multiplier + _inc);
            uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
            int rot = (int)(old >> 59);
            return (xorShifted >> rot) | (xorShifted << ((-rot) & 31));
        }

        /// <summary>Số nguyên trong [0, maxExclusive), không lệch phân phối.</summary>
        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(maxExclusive));

            uint bound = (uint)maxExclusive;
            uint threshold = unchecked((uint)(0x100000000UL - bound) % bound);
            while (true)
            {
                uint r = NextUInt();
                if (r >= threshold)
                    return (int)(r % bound);
            }
        }

        /// <summary>Số nguyên trong [minInclusive, maxExclusive).</summary>
        public int NextInt(int minInclusive, int maxExclusive)
        {
            return minInclusive + NextInt(maxExclusive - minInclusive);
        }
    }
}
