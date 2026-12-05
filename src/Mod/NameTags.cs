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
        const string NormalIcon = "overhead_normal", ReviveIcon = "overhead_revive";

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

        // The bodyguard's own tag (src/Mod/Bodyguard.cs): a name, no honor line, the normal overhead icon.
        public static void DrawExtra(int handle, string name, Vector3 me, bool menusOpen)
        {
            if (Hidden(menusOpen)) return;
            DrawOne(handle, name, down: false, honor: 0, me);
        }

        static bool Hidden(bool menusOpen) =>
            menusOpen || HUD.IS_PAUSE_MENU_ACTIVE() || MissionProbe.InMissionScene
            || CAM.IS_SCREEN_FADED_OUT() || CAM.IS_SCREEN_FADING_OUT();

        // A still camera should give a still tag: the ped's own animation and a partner's interpolation move the
        // projected point a pixel or two every frame. Hold the last spot until it really moves.
        const float Steady = 0.0015f;
        static readonly Dictionary<int, (float x, float y)> Held = new Dictionary<int, (float x, float y)>();

        static unsafe void DrawOne(int handle, string rawName, bool down, byte honor, Vector3 me)
        {
            var at = Peds.Position(handle) + new Vector3(0f, 0f, 1.1f);   // just over their head, on foot or riding
            float d = at.DistanceTo(me);
            var level = NameTag.Level(d, down);
            if (level == TagLevel.Hidden || !ENTITY.IS_ENTITY_ON_SCREEN(handle)) return;
            float x = 0f, y = 0f;
            if (!GRAPHICS.GET_SCREEN_COORD_FROM_WORLD_COORD(at, &x, &y)) return;
            if (Held.TryGetValue(handle, out var held) && Math.Abs(x - held.x) < Steady && Math.Abs(y - held.y) < Steady)
                (x, y) = held;
            else
            {
                if (Held.Count > 64) Held.Clear();   // handles come and go: bounded, one frame's worth of snaps
                Held[handle] = (x, y);
            }
            string name = NameTag.Clean(rawName);
            float scale = NameTag.Scale(d);

            // The game's own overhead marker: the revive one on a partner who's down (also the icon-only level).
            // Square on screen at any window shape (it was 60x44 on the grid, a stretched dot).
            float ih = 44f * scale, iw = ih * (16f / 9f) / Ui.Aspect(), px = x * 1280f, py = y * 720f;
            Ui.Sprite(Dict, down ? ReviveIcon : NormalIcon, px - iw / 2f, py - 100f * scale, iw, ih, Colour);
            if (level < TagLevel.Full || name.Length == 0) return;

            // Centred on them by the game's own alignment, sitting on that point (text hangs down from y).
            float ty = y - 0.07f * scale;
            // Never over the posse HUD's rows (upstream's check, kept with our markers), and never drawn
            // broken up near a screen edge: the dot alone reads better there.
            var label = NameTag.Bounds(x, y, name.Length, scale, Ui.Aspect());
            if (PosseHud.ScreenBounds is HudRect hud && hud.Intersects(label)) return;
            if (!NameTag.Fits(label)) return;
            Ui.Text(name, x + 1f / 1280f, ty + 1f / 720f, scale, Shadow, Ui.TitleFont, TextSide.Centre);
            Ui.Text(name, x, ty, scale, Colour, Ui.TitleFont, TextSide.Centre);

            string trait = HonorTag.Trait(honor);
            if (trait.Length == 0) return;
            float ts = Math.Max(0.20f, scale * 0.8f), tt = ty + 0.056f * scale;
            Ui.Text(trait, x + 1f / 1280f, tt + 1f / 720f, ts, Shadow, Ui.TitleFont, TextSide.Centre);
            Ui.Text(trait, x, tt, ts, TraitColour, Ui.TitleFont, TextSide.Centre);
        }
    }
}
