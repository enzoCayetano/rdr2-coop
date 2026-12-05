using System;
using RDR2Coop.Net;

static class DownedPanelTests
{
    public static void Run(Action<bool, string> check)
    {
        DownedPanel P(long left = 134000, long calm = -1, string helper = null, long revive = 0,
                      string near = "Pine", float m = 6f, string key = "F9") =>
            DownedPanel.From(left, 180000, calm, helper, revive, near, m, key);

        var p = P();
        check(p.Clock == "2:14" && Math.Abs(p.Fill - 134f / 180f) < 0.001f && !p.Urgent, "the bar and clock show the time left");
        check(p.Status == "Pine is 6 m away" && p.Hint == "[F9] Watch partner", "a close partner by name");
        check(P(m: 50f).Status == "Pine is 50 m away" && P(m: 140f).Status == "Nearest partner: 140 m", "a far partner by distance");
        check(P(near: null).Status == "Waiting for a partner", "no invented distance");
        check(P(left: 30000).Urgent && !P(left: 30001).Urgent, "urgent for the last 30 s");
        check(P(left: 1).Clock == "0:01" && P(left: 0).Clock == "0:00" && P(left: -5).Fill == 0f, "rounds up, never below zero");
        check(P(calm: 7000).Status == "Getting up in 7" && P(calm: 8001).Status == "Pine is 6 m away", "a short lull doesn't flicker");
        var r = P(left: 10000, calm: 3000, helper: "Oak", revive: SupportRules.ReviveMs / 2);
        check(r.Reviving && r.Status == "Oak is reviving you" && Math.Abs(r.Fill - 0.5f) < 0.001f
              && r.Clock == "" && r.Hint == "" && !r.Urgent, "a revive takes over the panel");
        check(P(helper: "Oak", revive: 99999).Fill == 1f, "the revive bar stops at full");
        check(P(key: null).Hint == "", "no hint when there's nobody to watch");
        check(P(near: "~r~<b>" + new string('W', 40)).Status.IndexOfAny(new[] { '~', '<', '>' }) < 0
              && P(near: new string('W', 40)).Status.Length <= 20 + " is 6 m away".Length, "names are cleaned and cut");
        check(Math.Abs(DownedPanel.Mood(180000, 180000) - 0.25f) < 0.001f && Math.Abs(DownedPanel.Mood(90000, 180000) - 0.475f) < 0.001f
              && Math.Abs(DownedPanel.Mood(0, 180000) - 0.7f) < 0.001f && Math.Abs(DownedPanel.Mood(-5, 180000) - 0.7f) < 0.001f,
              "the picture fades as time runs out, never past 0.7");

        var hold = new CalmHold();
        check(hold.Tick(3000, 0) == 3000 && hold.Tick(-1, 300) == 2700 && hold.Tick(-1, 1501) == -1
              && hold.Tick(-1, 2000) == -1, "a lull that ends in gunfire keeps the countdown for 1.5 s");
    }
}
