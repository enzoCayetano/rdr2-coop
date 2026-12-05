// The words of the on-screen party list (src/Mod/PartyList.cs draws them): one
// row per player, its name (who hosts, who is you) and what's up with them
// (their health or what's up, then how far away and, with the arrows off, which
// way). Pure, so the tests run it without the game.
using System;
using System.Globalization;
using System.Linq;

namespace RDR2Coop.Net
{
    public static class PartyLines
    {
        const int MaxName = 20;
        static readonly string[] Points = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        // Health for PlayerState.Health: 1..255 of full, so 0 keeps meaning "unknown" (versions before 0.8.0 send none).
        public static byte HealthByte(int health, int max) =>
            (byte)Math.Max(1, Math.Min(255, (int)Math.Round(255.0 * health / Math.Max(1, max))));

        // The compass point from one place to another (the map's north is +Y, east +X).
        public static string Direction(Vec3 from, Vec3 to) =>
            Points[(int)Math.Round(Math.Atan2(to.X - from.X, to.Y - from.Y) * 4 / Math.PI) & 7];

        public static string Distance(float m) =>
            m < 1000f ? m.ToString("0", CultureInfo.InvariantCulture) + " m"
                      : (m / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " km";

        // One player's row in two parts: the name, and what's up with them. s: their latest state, null before any
        // arrived; you: the row is ours (no distance); compass: add the direction in words too (the off-screen arrows
        // point the way when they are on).
        public static (string who, string state) Row(string name, bool host, bool you, PlayerState? s, Vec3 me, bool compass)
        {
            // Names come from strangers: no control characters or game markup (~ < >), and not too long.
            string who = new string((name ?? "").Where(c => !char.IsControl(c) && c != '~' && c != '<' && c != '>').Take(MaxName).ToArray());
            who = (who.Length > 0 ? who : "?") + (you ? (host ? " (you, host)" : " (you)") : host ? " (host)" : "");
            if (s == null) return (who, "loading");
            var st = s.Value;
            string state = st.Dead ? "dead" : (st.Flags & StateFlags.Downed) != 0 ? "DOWN"
                         : (st.Flags & StateFlags.InCutscene) != 0 ? "in a cutscene"
                         : st.Health > 0 ? (st.Health * 100 + 127) / 255 + "%" : "";
            string where = "";
            if (!you)
            {
                where = Distance(Vec3.Distance(me, st.Position));
                if (compass) where += " " + Direction(me, st.Position);
            }
            return (who, string.Join("   ", new[] { state, where }.Where(p => p.Length > 0)));
        }

        /// <summary>How many lines of join addresses the panel can take with this many players: none once four
        /// players fill it, and never more than three.</summary>
        public static int JoinLines(int players) => players >= 4 ? 0 : Math.Min(3, 5 - players);

        /// <summary>The panel's height on the 1280x720 grid: header, a gap, one 22 px row each, the bottom, and the
        /// join addresses under a rule when it shows them.</summary>
        public static float PanelHeight(int players, int joinLines) =>
            40f + 6f + 22f * players + 8f + (joinLines > 0 ? 8f + 16f * joinLines : 0f);
    }
}
