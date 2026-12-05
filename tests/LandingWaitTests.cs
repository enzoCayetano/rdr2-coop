using System;
using RDR2Coop.Net;

// Every automatic move to the host waits for the ground there before it lets the guest stand (review of 5 Dec:
// two paths moved them with no wait at all). Pure so the tests can run it.
static class LandingWaitTests
{
    public static void Run(Action<bool, string> check)
    {
        check(LandingWait.Next(0, false, false) == LandingStep.Wait, "nothing loaded yet: wait");
        check(LandingWait.Next(0, false, true) == LandingStep.Wait, "a floor without collision is not trusted");
        check(LandingWait.Next(16, true, true) == LandingStep.Land, "ground is there: land at once");
        check(LandingWait.Next(1999, true, false) == LandingStep.Wait, "collision but no floor yet: wait");
        check(LandingWait.Next(2000, true, false) == LandingStep.GiveUp, "a boat or ledge: let go after 2 s");
        check(LandingWait.Next(2000, false, true) == LandingStep.Wait, "a floor found without collision still waits");
        check(LandingWait.Next(9999, false, false) == LandingStep.Wait, "slow disk: still waiting");
        check(LandingWait.Next(10000, false, false) == LandingStep.GiveUp, "never black for longer than 10 s");
        check(LandingWait.Next(10000, true, false) == LandingStep.GiveUp, "the 10 s cap wins over the no-floor wait");
        check(LandingWait.Next(10000, true, true) == LandingStep.Land, "ready on the last frame still lands");
    }
}
