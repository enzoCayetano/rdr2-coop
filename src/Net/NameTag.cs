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

        // The tag's anchor over time. A ped's idle animation sways it a centimetre or two every frame, which a
        // still camera turns into a name that shivers. While the ped only sways, the anchor holds; once it really
        // moves, it follows within Follow seconds. A real move (spawn, teleport, remount) snaps.
        public const float SpeedWindow = 0.2f;   // seconds over which "how fast is the ped moving" is averaged
        public const float Move = 0.45f;         // m/s: slower than this is sway, faster is walking
        public const float Follow = 0.05f;       // seconds to close the gap once moving
        public const float Snap = 1.5f;
        public struct Anchor
        {
            public Vec3 Shown;
            Vec3 _last, _velocity;
            public Anchor(Vec3 at) { Shown = at; _last = at; _velocity = new Vec3(0f, 0f, 0f); }
            public void Step(Vec3 target, float dt)
            {
                if (dt <= 0f) { _last = target; return; }
                var speed = new Vec3((target.X - _last.X) / dt, (target.Y - _last.Y) / dt, (target.Z - _last.Z) / dt);
                _velocity = Vec3.Lerp(_velocity, speed, 1f - (float)Math.Exp(-dt / SpeedWindow));
                if (Vec3.Distance(Shown, target) > Snap) { Shown = target; _velocity = new Vec3(0f, 0f, 0f); }
                else if (_velocity.Length > Move) Shown = Vec3.Lerp(Shown, target, 1f - (float)Math.Exp(-dt / Follow));
                _last = target;
            }
        }
    }
}
