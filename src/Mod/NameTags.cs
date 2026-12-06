// Partners' names over their heads ([Visuals] Names): the game's own title face, the one its name cards use,
// with a shadow so a name reads over grass and sky alike. Honorable or dishonorable sits under it from that
// player's own Arthur. A downed partner gets the game's revive marker, and any partner's tag reaches further
// while they're down (NameTag.Level). Not during story cutscenes, on a black screen, while our own menu covers
// the screen, or past NameTag.Range.
// The game's real player tags (HUD._CREATE_MP_GAMER_TAG_ON_ENTITY) were tried first: they look perfect but crash
// this game in Story Mode (two crashes on 3 Dec), so the mod draws its own.
using System;
using System.Collections.Generic;
using System.Drawing;
using RDR2;
using RDR2.Math;
using RDR2.Native;
using RDR2Coop.Net;

namespace RDR2Coop.Mod
{
    static class NameTags
    {
        static readonly Color Colour = Color.FromArgb(235, 240, 225, 200);   // the cream its name cards use
        static readonly Color TraitColour = Color.FromArgb(230, 196, 168, 120);
        static readonly Color Shadow = Color.FromArgb(160, 0, 0, 0);
        const string Dict = "overhead";
        const string ReviveIcon = "overhead_revive";

        /// <summary>A tap of the same gesture that shows the game's honor and money (Alt / D-pad down) shows tags
        /// for four seconds; holding it keeps them up.</summary>
        public static bool HudShown
        {
            get
            {
                if (Visuals.NamesAlways) return true;
                int now = Environment.TickCount;
                bool held = PAD.IS_CONTROL_PRESSED(0, (uint)eInputType.HudSpecial) || PAD.IS_CONTROL_PRESSED(0, (uint)eInputType.FrontendDown);
                if (held)
                {
                    if (!_held && unchecked(_revealUntil - now) <= 0) _revealStart = now;   // fade in only from hidden
                    _revealUntil = now + 4000;
                }
                _held = held;
                return held || unchecked(_revealUntil - now) > 0;
            }
        }

        static int _revealUntil, _revealStart;
        static bool _held;

        /// <summary>Fades a tag in over a quarter second and out over the last half second of the reveal.</summary>
        public static float RevealAlpha
        {
            get
            {
                if (Visuals.NamesAlways) return 1f;
                int now = Environment.TickCount;
                float fade = Math.Min(1f, unchecked(now - _revealStart) / 250f);
                int left = unchecked(_revealUntil - now);
                if (left < 600) fade = Math.Min(fade, Math.Max(0f, left / 600f));
                return fade;
            }
        }

        static Color Faded(Color c, float k) => Color.FromArgb((int)(c.A * k), c.R, c.G, c.B);

        public static unsafe void Draw(IDictionary<byte, Puppet> puppets, Func<byte, string> nameOf, Func<byte, bool> isDown,
                                       Func<byte, byte> honorOf, Vector3 me, bool menusOpen)
        {
            if (puppets.Count == 0 || Hidden(menusOpen)) return;
            foreach (var kv in puppets)
            {
                var p = kv.Value;
                if (!p.Exists) continue;
                DrawOne(p.Handle, nameOf(kv.Key), isDown(kv.Key), honorOf != null ? honorOf(kv.Key) : (byte)0, me);
            }
        }

        // The bodyguard's own tag (src/Mod/Bodyguard.cs): a name with no honor line, and the revive icon when down.
        public static void DrawExtra(int handle, string name, Vector3 me, bool menusOpen, bool down)
        {
            if (Hidden(menusOpen)) return;
            DrawOne(handle, name, down, honor: 0, me);
        }

        static bool Hidden(bool menusOpen) =>
            menusOpen || HUD.IS_PAUSE_MENU_ACTIVE() || MissionProbe.InMissionScene
            || CAM.IS_SCREEN_FADED_OUT() || CAM.IS_SCREEN_FADING_OUT();

        // The tag's anchor per ped: held while it only sways, following once it really moves.
        static readonly Dictionary<int, NameTag.Anchor> Anchors = new Dictionary<int, NameTag.Anchor>();

        static unsafe void DrawOne(int handle, string rawName, bool down, byte honor, Vector3 me)
        {
            // Names only while the player holds the HUD reveal; the revive marker on a downed man always shows.
            if (!down && !HudShown) return;
            var spot = Peds.Position(handle) + new Vector3(0f, 0f, 1.1f);   // just over their head, on foot or riding
            float d = spot.DistanceTo(me);
            var level = NameTag.Level(d, down);
            if (level == TagLevel.Hidden || !ENTITY.IS_ENTITY_ON_SCREEN(handle)) return;
            if (!Anchors.TryGetValue(handle, out var anchor)) anchor = new NameTag.Anchor(new Vec3(spot.X, spot.Y, spot.Z));
            anchor.Step(new Vec3(spot.X, spot.Y, spot.Z), MISC.GET_FRAME_TIME());
            if (Anchors.Count > 64) Anchors.Clear();   // handles come and go: bounded, one frame's worth of snaps
            Anchors[handle] = anchor;
            var at = new Vector3(anchor.Shown.X, anchor.Shown.Y, anchor.Shown.Z);
            float x = 0f, y = 0f;
            if (!GRAPHICS.GET_SCREEN_COORD_FROM_WORLD_COORD(at, &x, &y)) return;
            string name = NameTag.Clean(rawName);
            float scale = NameTag.Scale(d);

            // Only the revive marker is drawn: no dot for a healthy man (the HUD reveals his name instead).
            // Square on screen at any window shape (it was 60x44 on the grid, a stretched dot).
            if (down)
            {
                float ih = 44f * scale, iw = ih * (16f / 9f) / Ui.Aspect(), px = x * 1280f, py = y * 720f;
                Ui.Sprite(Dict, ReviveIcon, px - iw / 2f, py - 100f * scale, iw, ih, Colour);
            }
            if (level < TagLevel.Full || name.Length == 0) return;
            float k = RevealAlpha;
            var colour = Faded(Colour, k);
            var shadow = Faded(Shadow, k);
            var traitColour = Faded(TraitColour, k);

            // Centred on them by the game's own alignment, sitting on that point (text hangs down from y).
            float ty = y - 0.07f * scale;
            // Never over the posse HUD's rows (upstream's check, kept with our markers), and never drawn
            // broken up near a screen edge: the dot alone reads better there.
            var label = NameTag.Bounds(x, y, name.Length, scale, Ui.Aspect());
            if (PosseHud.ScreenBounds is HudRect hud && hud.Intersects(label)) return;
            if (!NameTag.Fits(label)) return;
            Ui.Text(name, x + 1f / 1280f, ty + 1f / 720f, scale, shadow, Ui.TitleFont, TextSide.Centre);
            Ui.Text(name, x, ty, scale, colour, Ui.TitleFont, TextSide.Centre);

            string trait = HonorTag.Trait(honor);
            if (trait.Length == 0) return;
            float ts = Math.Max(0.20f, scale * 0.8f), tt = ty + 0.056f * scale;
            Ui.Text(trait, x + 1f / 1280f, tt + 1f / 720f, ts, shadow, Ui.TitleFont, TextSide.Centre);
            Ui.Text(trait, x, tt, ts, traitColour, Ui.TitleFont, TextSide.Centre);
        }
    }
}
