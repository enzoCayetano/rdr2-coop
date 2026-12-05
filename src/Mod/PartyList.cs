// The party list (0.8.0, [Convenience] PartyList): everyone in the session with
// their health, who's down, how far away (src/Net/PartyLines.cs words it). It
// shows for a few seconds with the status key (F10) and when someone joins,
// leaves or goes down; [Keys] PartyList= sets a key that keeps it on (and off
// again). Never over a story cutscene, the pause menu or map, or a black screen.
// It creates nothing in the world: it only draws.
// The F10 view is the co-op menu's own panel, in the game's materials and fonts
// (SidePanel.Backdrop/HeaderBar): the top right, x 852, 400 wide, from y 40 down
// (22 px a row, at most four; at most five lines are left for the host's join
// addresses under a rule). Where the arrows (src/Mod/PartnerArrows.cs) point the
// way, a row gives the distance only; with them off it adds the compass point.
// The co-op menu and the enRage nemeses list are top left and subtitles bottom
// centre, so the top right stays ours: chat goes elsewhere.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using RDR2;
using RDR2.Native;
using RDR2Coop.Net;

namespace RDR2Coop.Mod
{
    sealed class PartyList
    {
        const int ShowMs = 6000, RefreshMs = 250;
        const float X = 852f, Y = 40f, W = 400f, HeaderH = 40f, RowH = 22f, Pad = 24f;
        const int JoinChars = 56;

        public Keys Key;                  // [Keys] PartyList: keeps it on, or off again
        public static HudRect? ScreenBounds { get; private set; }
        public static void BeginFrame() => ScreenBounds = null;

        bool _on;
        long _until, _explicitUntil, _refreshedMs = -RefreshMs, _healthMs = -RefreshMs;
        byte _health;
        string _join;                     // the host's join addresses, for the explicit F10 view
        HashSet<byte> _down = new HashSet<byte>();
        List<(string who, string state, bool alert)> _rows = new List<(string, string, bool)>();

        // For a few seconds: the status key, someone joining or leaving.
        public void Show(long now) => _until = now + ShowMs;
        public void ShowDetails(long now, string join) { Show(now); _explicitUntil = _until; _join = join; }
        public bool ShowingDetails(long now) => Extras.PartyList && (_on || now < _explicitUntil);

        public bool OnKey(Keys key)
        {
            if (!Extras.PartyList || Key == Keys.None || key != Key) return false;
            _on = !_on;
            _explicitUntil = 0;
            _until = 0;   // off means off now, not after the few seconds
            return true;
        }

        // Partners can display our health even when both of our own local roster displays are hidden.
        public byte Health(int ped, long now)
        {
            if (now - _healthMs >= RefreshMs)
            {
                _healthMs = now;
                _health = PartyLines.HealthByte(ENTITY.GET_ENTITY_HEALTH(ped), PED.GET_PED_MAX_HEALTH(ped));
            }
            return _health;
        }

        // Every tick while connected: the rows are made every 250 ms (also to notice
        // someone going down while it's hidden), drawn every frame while it shows.
        public void Tick(ServerLink link, Func<byte, PlayerState?> stateOf, Ped me, bool meDown, long now)
        {
            if (!Extras.PartyList) return;
            if (now - _refreshedMs >= RefreshMs) { _refreshedMs = now; Refresh(link, stateOf, me, meDown, now); }
            if (!_on && now >= _until) return;
            if (MissionProbe.InMissionScene || HUD.IS_PAUSE_MENU_ACTIVE() || CAM.IS_SCREEN_FADED_OUT() || CAM.IS_SCREEN_FADING_OUT()) return;
            using (Ui.Motion("party", SlideFrom.Right)) Draw(now);
        }

        void Draw(long now)
        {
            bool join = now < _explicitUntil;
            var joinText = join && !string.IsNullOrEmpty(_join)
                ? Ui.Wrap(_join, Visuals.GameFont ? JoinChars : 44).Take(PartyLines.JoinLines(_rows.Count)).ToList()
                : null;
            int joinLines = joinText == null ? 0 : joinText.Count;
            float h = PartyLines.PanelHeight(_rows.Count, joinLines);
            Ui.Centered(true);
            try
            {
                ScreenBounds = Ui.Bounds(X, Y, W, h);
                SidePanel.Backdrop(X, Y, W, h);
                SidePanel.HeaderBar("CO-OP PARTY", X, Y, W, HeaderH, 0.42f, 9f);
                float y = Y + HeaderH + 6f;
                foreach (var row in _rows)
                {
                    var c = row.alert ? SidePanel.Red : SidePanel.Text;
                    Ui.TextAt(MenuLayout.Fit(row.who, 22), X + Pad, y, 0.30f, c, Ui.BodyFont);
                    if (row.state.Length > 0) Ui.TextAt(row.state, X + W - Pad, y, 0.28f, c, Ui.BodyFont, TextSide.Right);
                    y += RowH;
                }
                if (joinLines > 0)
                {
                    y += 2f;
                    Ui.Box(X + Pad, y, W - 2f * Pad, 1f, SidePanel.RuleC);
                    y += 6f;
                    foreach (var line in joinText)
                    {
                        Ui.TextAt(line, X + Pad, y, 0.26f, SidePanel.Dim, Ui.BodyFont);
                        y += 16f;
                    }
                }
            }
            finally { Ui.Centered(false); }
        }

        void Refresh(ServerLink link, Func<byte, PlayerState?> stateOf, Ped me, bool meDown, long now)
        {
            var at = CoopScript.ToNet(me.Position);
            var mine = new PlayerState { Position = at, Health = Health(me.Handle, now),
                                         Flags = me.IsDead ? StateFlags.Dead : meDown ? StateFlags.Downed : StateFlags.None };
            var rows = new List<(string who, string state, bool alert)>();
            var down = new HashSet<byte>();
            foreach (var e in link.Roster.OrderBy(e => e.Id != link.MyId))   // us first
            {
                bool you = e.Id == link.MyId;
                var s = you ? mine : stateOf(e.Id);
                var flags = s?.Flags ?? StateFlags.None;
                if ((flags & StateFlags.Downed) != 0) down.Add(e.Id);
                var (who, state) = PartyLines.Row(e.Name, e.Role == PlayerRole.Host, you, s, at, !Visuals.PartnerArrows);
                rows.Add((who, state, (flags & (StateFlags.Downed | StateFlags.Dead)) != 0));
            }
            if (down.Except(_down).Any()) Show(now);   // someone just went down
            _down = down;
            _rows = rows;
        }
    }
}
