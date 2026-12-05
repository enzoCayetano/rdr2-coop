// When the mod has put a guest at the host but not yet let them stand: wait for the ground there to load,
// then land, but never hold the screen black for longer than MaxMs. A host on a boat or a ledge never gets
// a clear spot; once collision is there with no floor, 2 s is enough to give up on it (review of 5 Dec).
namespace RDR2Coop.Net
{
    public enum LandingStep { Wait, Land, GiveUp }

    public static class LandingWait
    {
        public const int NoFloorMs = 2000;
        public const int MaxMs = 10000;

        /// <summary>elapsedMs since the move, collision loaded round the mover, floor a clear spot or ground under it.</summary>
        public static LandingStep Next(long elapsedMs, bool collision, bool floor)
        {
            if (collision && floor) return LandingStep.Land;
            if (elapsedMs >= MaxMs) return LandingStep.GiveUp;
            if (collision && elapsedMs >= NoFloorMs) return LandingStep.GiveUp;
            return LandingStep.Wait;
        }
    }
}
