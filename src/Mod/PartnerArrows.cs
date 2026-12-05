// Off-screen partner arrows ([Visuals] PartnerArrows): for a partner who is out of view, an arrow on an oval round
// the middle of the screen pointing their way, with their name and distance under it (src/Net/EdgeArrow.cs places
// it). It waits out cutscenes, the pause menu, black screens and our own menus (the caller checks); it only draws.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using RDR2.Math;
using RDR2.Native;
using RDR2Coop.Net;

namespace RDR2Coop.Mod
{
    sealed class PartnerArrows
    {
        const string Dict = "menu_textures", Arrow = "scroller_arrow_top";
        const float Rotate = 1f;   // the texture points up; the game turns a sprite clockwise
        const float BoxW = 140f, BoxH = 56f;   // the label box round a placed arrow, on the 1280x720 grid
        readonly Dictionary<byte, bool> _was = new Dictionary<byte, bool>();
        readonly Dictionary<byte, (Reveal fade, GlideAngle angle)> _motion = new Dictionary<byte, (Reveal, GlideAngle)>();

        public unsafe void Draw(ServerLink link, Func<byte, PlayerState?> stateOf, Vec3 here)
        {
            var cam = CoopScript.ToNet(CAM.GET_GAMEPLAY_CAM_COORD());
            float heading = CAM.GET_GAMEPLAY_CAM_ROT(2).Z;
            float k = HudRect.CenteredScale(Ui.Aspect());
            var taken = new List<HudRect>();
            if (PosseHud.ScreenBounds is HudRect ph) taken.Add(ph);
            if (PartyList.ScreenBounds is HudRect pl) taken.Add(pl);
            var seen = new HashSet<byte>();
            Ui.Centered(true);
            try
            {
                foreach (var e in link.Roster)
                {
                    if (e.Id == link.MyId) continue;
                    seen.Add(e.Id);
                    var state = stateOf(e.Id);
                    if (!state.HasValue) { _was.Remove(e.Id); _motion.Remove(e.Id); continue; }
                    var s = state.Value;
                    float distance = Vec3.Distance(here, s.Position);
                    float angle = EdgeArrow.Angle(cam, heading, s.Position);
                    var (x, y) = EdgeArrow.Place(angle);

                    // Just over their head, as the posse HUD projects it; false: behind the camera.
                    var head = CoopScript.ToGame(s.Position) + new Vector3(0f, 0f, 0.8f);
                    float sx = 0f, sy = 0f;
                    bool projected = GRAPHICS.GET_SCREEN_COORD_FROM_WORLD_COORD(head.X, head.Y, head.Z, &sx, &sy);
                    bool was = _was.TryGetValue(e.Id, out bool w) && w;
                    long now = Ui.Now;
                    bool show = EdgeArrow.Show(was, projected, sx, sy, distance);
                    _was[e.Id] = show;
                    if (!_motion.TryGetValue(e.Id, out var m)) { m = (new Reveal(), new GlideAngle(60f)); _motion[e.Id] = m; }
                    float fade = m.fade.Update(show, now, Visuals.Animations);
                    if (!m.fade.Visible) continue;
                    angle = m.angle.Update(angle, now, Visuals.Animations);   // the arrow turns rather than jumping

                    var box = EdgeArrow.Clear(Ui.Bounds(x - BoxW / 2f, y - 12f, BoxW, BoxH), taken);
                    taken.Add(box);
                    float cx = ((box.Left + box.Width / 2f - 0.5f) / k + 0.5f) * 1280f;   // back to the grid
                    float top = box.Top * 720f;
                    bool alert = s.Dead || (s.Flags & StateFlags.Downed) != 0;
                    var c = alert ? SidePanel.Red : SidePanel.Cream;

                    bool ink = Ui.Sprite(Dict, Arrow, cx - 12f, top, 24f, 19f, Ui.Fade(c, fade), angle * Rotate);
                    string dist = PartyLines.Distance(distance);
                    if (!ink) dist += "  " + PartyLines.Direction(here, s.Position);   // the texture hasn't loaded: the words say it
                    Ui.TextAt(MenuLayout.Fit(NameTag.Clean(e.Name), 20), cx, top + 19f, 0.28f, Ui.Fade(c, fade), Ui.BodyFont, TextSide.Centre);
                    Ui.TextAt(dist, cx, top + 35f, 0.26f, Ui.Fade(alert ? SidePanel.Red : SidePanel.Dim, fade), Ui.BodyFont, TextSide.Centre);
                }
            }
            finally { Ui.Centered(false); }
            foreach (var id in _was.Keys.Where(id => !seen.Contains(id)).ToList()) { _was.Remove(id); _motion.Remove(id); }   // they left
        }
    }
}
