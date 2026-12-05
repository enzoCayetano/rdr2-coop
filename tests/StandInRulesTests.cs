using System;
using RDR2Coop.Net;

// A stand-in the game removed during a loading screen was never made again: the respawn test only looked for
// a missing stand-in and a changed model, not for one that no longer exists (review of 5 Dec, Task 5).
static class StandInRulesTests
{
    public static void Run(Action<bool, string> check)
    {
        check(!StandInRules.NeedsRebuild(hasPuppet: true, exists: true, model: 7, wanted: 7), "the stand-in is there, the right model: kept");
        check(StandInRules.NeedsRebuild(hasPuppet: false, exists: false, model: 0, wanted: 7), "no stand-in yet: made");
        check(StandInRules.NeedsRebuild(hasPuppet: true, exists: false, model: 7, wanted: 7), "the game removed it (a load, a teleport): made again");
        check(StandInRules.NeedsRebuild(hasPuppet: true, exists: true, model: 7, wanted: 8), "they changed model: made again");
    }
}
