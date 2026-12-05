// What the downed panel says (game side: src/Mod/DownedScreen.cs): the time until we bleed out, who is coming to
// help, and the revive's progress. Pure so the wording is tested (tests/DownedPanelTests.cs).
using System;
using System.Globalization;

namespace RDR2Coop.Net
{
    public sealed class DownedPanel
    {
        public const int UrgentMs = 30000, RecoverShowMs = 8000, NameChars = 20;
        public const float CloseM = 50f;

        public string Clock, Status, Hint;   // "" when there is nothing to show
        public float Fill;                   // 0-1
        public bool Urgent, Reviving;

        /// <summary>calmLeftMs: -1 while a fight is on. helper: null unless someone is reviving us.
        /// nearest: null when no partner who can help has a known position. watchKey: null hides the hint.</summary>
        public static DownedPanel From(long bleedLeftMs, int bleedOutMs, long calmLeftMs, string helper,
                                       long reviveElapsedMs, string nearest, float nearestM, string watchKey)
        {
            var p = new DownedPanel { Clock = "", Status = "", Hint = "" };
            if (!string.IsNullOrEmpty(helper))
            {
                p.Reviving = true;
                p.Status = PosseHudRow.Plain(helper, NameChars) + " is reviving you";
                p.Fill = Clamp(reviveElapsedMs / (float)SupportRules.ReviveMs);
                return p;
            }
            p.Fill = Clamp(bleedLeftMs / (float)Math.Max(1, bleedOutMs));
            p.Urgent = bleedLeftMs <= UrgentMs;
            p.Clock = Seconds(bleedLeftMs);
            // A short lull in the firing must not flicker this line on and off.
            p.Status = calmLeftMs >= 0 && calmLeftMs <= RecoverShowMs ? "Getting up in " + ((Math.Max(0, calmLeftMs) + 999) / 1000).ToString(CultureInfo.InvariantCulture)
                     : string.IsNullOrEmpty(nearest) ? "Waiting for a partner"
                     : nearestM <= CloseM ? PosseHudRow.Plain(nearest, NameChars) + " is " + PartyLines.Distance(nearestM) + " away"
                     : "Nearest partner: " + PartyLines.Distance(nearestM);
            p.Hint = string.IsNullOrEmpty(watchKey) ? "" : "[" + watchKey + "] Watch partner";
            return p;
        }

        /// <summary>How strong the screen effect is: 0.25 on going down, rising evenly to 0.7 as the bleed-out nears
        /// (0.9 blurred the picture too much at night).</summary>
        public static float Mood(long bleedLeftMs, int bleedOutMs) =>
            Clamp(0.25f + 0.45f * (1f - bleedLeftMs / (float)Math.Max(1, bleedOutMs)));

        // mm:ss, rounded up so it never reads 0:00 while time is left.
        static string Seconds(long ms)
        {
            long s = Math.Max(0, ms + 999) / 1000;
            return (s / 60).ToString(CultureInfo.InvariantCulture) + ":" + (s % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        static float Clamp(float v) => Math.Max(0f, Math.Min(1f, v));
    }

    /// <summary>Keeps the get-up countdown up for a moment after a lull ends, so short bursts of gunfire don't
    /// blink it away (the panel would drop back to the partner's distance).</summary>
    public sealed class CalmHold
    {
        public const int HoldMs = 1500;
        long _left = -1, _at;

        /// <summary>The countdown to show now; -1 hides it.</summary>
        public long Tick(long calmLeftMs, long now)
        {
            if (calmLeftMs >= 0) { _left = calmLeftMs; _at = now; return calmLeftMs; }
            if (_left < 0) return -1;
            long shown = _left - (now - _at);
            if (now - _at > HoldMs || shown <= 0) { _left = -1; return -1; }
            return shown;
        }
    }
}
