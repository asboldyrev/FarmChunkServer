using System;

namespace QuanChunkLoader.Core
{
    // Pure helper, also compiled into the standalone parser tests.
    internal static class TamingProgress
    {
        internal static bool TryPercent(float duration, float remaining, out int percent)
        {
            percent = 0;
            if (float.IsNaN(duration) || float.IsInfinity(duration) || duration <= 0f ||
                float.IsNaN(remaining) || float.IsInfinity(remaining) ||
                remaining < 0f || remaining >= duration)
                return false;
            // Do not display 100% until the vanilla tamed flag is actually set.
            percent = Math.Min(99, Math.Max(0, (int)Math.Floor(100d * (1d - (double)remaining / duration))));
            return true;
        }
    }
}
