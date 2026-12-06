using System;
using RDR2Coop.Net;

static class LawSpawnTests
{
    public static void Run(Action<bool, string> check)
    {
        check(LawSpawnRules.Active(true, false, false), "on and in free roam: dispatch spawns further out");
        check(!LawSpawnRules.Active(true, true, false), "a story mission keeps the game's own law");
        check(!LawSpawnRules.Active(true, false, true), "a mission scene too");
        check(!LawSpawnRules.Active(false, false, false), "switched off: nothing");
        check(LawSpawnRules.MinMetres < LawSpawnRules.IdealMetres && LawSpawnRules.IdealMetres < LawSpawnRules.MaxMetres,
              "min is closer than ideal, ideal closer than max");
        check(!LawSpawnRules.ShouldReapply(4999, 0) && LawSpawnRules.ShouldReapply(5000, 0), "re-applied every 5 s");
        check(LawSpawnRules.AppearedClose(39.9f) && !LawSpawnRules.AppearedClose(40f), "under 40 m counts as close");
    }
}
