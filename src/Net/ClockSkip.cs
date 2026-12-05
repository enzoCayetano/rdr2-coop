// The host's game clock jumped (a sleep, a wait, a mission setting the hour), seen from two readings of it
// (seconds of the day) elapsedMs apart: the clock goes out at once instead of with the next 5 s send, so a
// guest's clock is set while their black screen still covers them (src/Mod/EnvSync.cs).
namespace RDR2Coop.Net
{
    public static class ClockSkip
    {
        /// <summary>The game's clock runs 30 times real time (a game minute every 2 s).</summary>
        public const int Rate = 30;
        /// <summary>More than this (game seconds) ahead of where it should be, or behind at all past it: a skip.</summary>
        public const int SlackS = 600;

        public static bool Jumped(int prevS, int nowS, long elapsedMs)
        {
            int delta = ((nowS - prevS) % 86400 + 86400) % 86400;   // forward round the day
            if (delta > 43200) delta -= 86400;                       // or back, the short way
            long expected = elapsedMs < 0 ? 0 : elapsedMs * Rate / 1000;
            return delta > expected + SlackS || delta < -SlackS;
        }
    }
}
