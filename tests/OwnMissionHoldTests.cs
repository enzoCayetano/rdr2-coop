using System;
using RDR2Coop.Net;

// A guest's own story mission keeps running under the host's, and moving the guest while it ran failed them
// ("die when teleporting to them", 5 Dec). The mod ends it; this holds every move until it has, and 3 s longer
// in case the game starts it again. Pure so the tests can run it.
static class OwnMissionHoldTests
{
    public static void Run(Action<bool, string> check)
    {
        var h = new OwnMissionHold();
        h.Update(false, 0);
        check(!h.Held, "no mission of our own: moves go ahead");
        h.Update(true, 1000);
        check(h.Held, "our own mission runs: held");
        h.Update(true, 60000);
        check(h.Held, "held for as long as it runs");
        h.Update(false, 61000);
        check(h.Held, "just ended: it may start again");
        h.Update(false, 63999);
        check(h.Held, "still inside the 3 s");
        h.Update(true, 64000);
        h.Update(false, 65000);
        h.Update(false, 67999);
        check(h.Held, "a restart starts the 3 s again");
        h.Update(false, 68000);
        check(!h.Held, "3 s without it: released");
        h.Update(true, 70000);
        h.Reset();
        check(!h.Held, "session over: released");
    }
}
