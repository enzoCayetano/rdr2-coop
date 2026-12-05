// Partners' names over their heads (0.8.0, Visuals.Names): what a tag says and how
// big it is, kept out of the game code so the tests can check it.
using System;
using System.Text.RegularExpressions;

namespace RDR2Coop.Net
{
    /// <summary>How much of a partner's tag shows at a distance: the game's own tag levels (none, icon, simple, complex).</summary>
    public enum TagLevel { Hidden = 0, Icon = 1, Full = 3 }

    public static class NameTag
    {
        public const float Range = 40f;   // further from you than this: no name
        public const float IconRange = 100f;   // past this: only the icon (the game's own tag), then nothing
        public const float DownedRange = 150f; // a downed partner is worth finding: his tag reaches further
        const int MaxLength = 32;         // the protocol's name length (a hostile server could send 255)

        // Names come from other players: the game's ~x~ formatting codes come out, and so does any stray
        // ~ < > (the drawing drops them as well).
        public static string Clean(string name)
        {
            string s = Regex.Replace(name ?? "", "~[^~]*~", "");
            var b = new System.Text.StringBuilder(s.Length);
            foreach (char c in s) if (c != '~' && c != '<' && c != '>') b.Append(c);
            s = b.ToString().Trim();
            return s.Length > MaxLength ? s.Substring(0, MaxLength) : s;
        }

        // What shows at this distance: the whole tag up to Range, the icon up to IconRange, nothing past it.
        // A downed partner's tag is worth reaching further for.
        public static TagLevel Level(float distance, bool downed)
        {
            float full = downed ? IconRange : Range;
            float icon = downed ? DownedRange : IconRange;
            return distance <= full ? TagLevel.Full : distance <= icon ? TagLevel.Icon : TagLevel.Hidden;
        }

        // Text size: 0.40 up close, shrinking to 0.24 at Range.
        public static float Scale(float distance) => Math.Max(0.24f, Math.Min(0.40f, 0.42f - 0.0045f * distance));

        // Native text starts at the left edge. Allow for wide glyphs and the line's full height.
        public static HudRect Bounds(float x, float y, int characters, float scale, float aspect)
        {
            float glyphScale = scale * (16f / 9f) / aspect;
            return new HudRect(x - characters * 0.00875f * glyphScale, y - 0.07f * scale,
                characters * 0.022f * glyphScale, 0.078f * scale);
        }

        // The name fits whole on the screen. Centred text near an edge gets a box narrower than the name
        // (the game's box runs to the screen's right edge), and it breaks up per word or letter there.
        public static bool Fits(HudRect label) => label.Left >= 0f && label.Left + label.Width <= 1f;

        // The tag's anchor: the ped's animation and a partner's interpolation nudge it every frame, which a still
        // camera turns into a shiver. Close most of the gap over Lag seconds; a real move (spawn, teleport,
        // remount) is not sway and snaps.
        public const float Lag = 0.08f;
        public const float Snap = 1.5f;
        public static Vec3 Smooth(Vec3 shown, Vec3 target, float dt)
        {
            if (dt <= 0f) return shown;
            if (Vec3.Distance(shown, target) > Snap) return target;
            return Vec3.Lerp(shown, target, 1f - (float)Math.Exp(-dt / Lag));
        }
    }
}
