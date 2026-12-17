using System;

namespace Verse
{
    public static class GenMath
    {
        public static int RoundRandom(float value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
    }
}
