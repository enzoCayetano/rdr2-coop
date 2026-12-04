using System;
using RDR2Coop.Net;

// What a partner's stand-in does on our screen that the state alone doesn't show:
// their reload plays once per reload (src/Net/ReloadCue.cs).
static class PartnerVisualTests
{
    public static void Run(Action<bool, string> check)
    {
        Reloads(check);
    }

    static void Reloads(Action<bool, string> check)
    {
        var r = new ReloadCue();
        check(!r.Update(false, true, 0) && !r.Playing, "not reloading");
        check(r.Update(true, true, 100) && r.Playing, "a reload starts");
        check(!r.Update(true, true, 200) && r.Playing, "once per reload");
        check(!r.Update(false, true, 900) && !r.Playing, "over when theirs is");
        check(r.Update(true, true, 1000), "the next reload plays too");
        for (long ms = 1100; ms < 1000 + ReloadCue.PlayMs; ms += 100) r.Update(true, true, ms);
        check(!r.Update(true, true, 1000 + ReloadCue.PlayMs) && !r.Playing, "a stuck flag lets go");

        var wait = new ReloadCue();
        wait.Update(false, false, 0);
        check(!wait.Update(true, false, 100) && !wait.Playing, "its gun isn't in hand yet");
        check(wait.Update(true, true, 300), "plays once the gun is there");

        var gap = new ReloadCue();
        gap.Update(false, true, 0);
        check(!gap.Update(true, true, 5000) && !gap.Playing, "already reloading after a break: not a new one");
    }
}
