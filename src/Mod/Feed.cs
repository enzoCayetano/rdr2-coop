// The co-op notes box (0.9.0-beta.20, [Visuals] Feed; the rules are src/Net/FeedLines.cs): every co-op message that
// used the game's subtitle line (Screen.DisplaySubtitle) comes here instead, so the bottom line is the story's
// dialogue again. A question or a countdown stays in this small box on the right, between the contests panel (top
// right, to about y 350) and the game's own prompts (bottom right), until it is answered. A one-off note (a join, a
// gift) goes by as the game's own right-side notification ([Visuals] NativeUi). [Visuals] Feed=No: explicit lines use
// the subtitle line as before; routine posse updates still use the box while the posse HUD is on, since the HUD is
// where they show. Long lines wrap and the newest few show (6 rows at most); on a wider screen the text area shrinks
// so the box keeps its place. Also the companion badge: "Playing as Charles" stays on top of the box while the host's
// mission has us play him.
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using RDR2.Native;
using RDR2Coop.Net;

namespace RDR2Coop.Mod
{
    static class Feed
    {
        public static bool On = true;

        const float Right = 1264f, Top = 392f, Line = 22f;
        const int MaxRows = 6, MaxTextWidth = 480;
        static readonly Color Text = Color.FromArgb(255, 235, 228, 215), Badge = Color.FromArgb(255, 230, 190, 90);
        static readonly FeedLines _lines = new FeedLines();
        static readonly FeedQueue _queue = new FeedQueue();   // one-off notes, waiting for the game's notification
        static string _badge;
        internal static string RoleBadge => _badge;
        static int _revision = -1, _textWidth;
        static string _visibleBadge;
        static readonly List<(string text, Color color, long until, long seq)> _rows = new List<(string, Color, long, long)>();
        static readonly StackShift _shift = new StackShift(50f);   // the rows ease up when the top note goes
        static readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();

        /// <summary>A co-op note: the game's own notification, or the box. standing: a question or a countdown that
        /// must stay on screen until answered (a notification goes by on its own).</summary>
        public static void Say(string text, bool standing = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (!On) { RDR2.UI.Screen.DisplaySubtitle(text); return; }
            if (!standing && Visuals.NativeUi) { if (_queue.Post(text, _clock.ElapsedMilliseconds)) CoopScript.Log("note: " + FeedLines.Clean(text)); return; }
            Post(text, standing);
        }

        /// <summary>A routine co-op update: the game's notification too while the notes are on, else the box while the
        /// posse HUD shows it. With both off it only goes to the log.</summary>
        public static void Note(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (On && Visuals.NativeUi) { if (_queue.Post(text, _clock.ElapsedMilliseconds)) CoopScript.Log("note: " + FeedLines.Clean(text)); return; }
            if (!On && !PosseHudSettings.On) { CoopScript.Log("note: " + FeedLines.Clean(text)); return; }
            Post(text, false);
        }

        static void Post(string text, bool prompt)
        {
            if (_lines.Post(text, _clock.ElapsedMilliseconds, prompt)) CoopScript.Log("note: " + FeedLines.Clean(text));
        }

        /// <summary>"Playing as &lt;name&gt;" over the notes; null takes it away.</summary>
        public static void SetBadge(string name)
        {
            _badge = string.IsNullOrEmpty(name) ? null : FeedLines.Clean("Playing as " + name);
        }

        public static void Clear() { _lines.Clear(); _queue.Clear(); _badge = null; }

        /// <summary>One note a frame as the game's own notification, while it may show.</summary>
        static unsafe void ShowGameNote(bool visible)
        {
            string note = _queue.Take(visible);
            if (note == null) return;
            ulong* config = stackalloc ulong[7];   // the layout native 0xB2920B9760F0F36B reads: duration first, then sound
            for (int i = 0; i < 7; i++) config[i] = 0;
            *(int*)config = FeedLines.ShowMs(note);
            ulong* data = stackalloc ulong[3];
            data[0] = 0; data[1] = Ui.GameString(note); data[2] = 0;
            UIFEED._UI_FEED_POST_FEED_TICKER(config, data, true);
        }

        /// <summary>Every frame, connected or not (notes about joining come before the link is up).</summary>
        public static void Tick()
        {
            long now = _clock.ElapsedMilliseconds;
            if (!On && !PosseHudSettings.On) { _lines.Clear(); return; }
            bool visible = !MissionProbe.InMissionScene && !Cutscenes.Playing && !HUD.IS_PAUSE_MENU_ACTIVE()
                           && !CAM.IS_SCREEN_FADED_OUT() && !CAM.IS_SCREEN_FADING_OUT();
            if (On && Visuals.NativeUi) ShowGameNote(visible);
            _lines.Tick(now, visible);
            if (!visible) return;
            string badge = On && !PosseHud.Showing ? _badge : null;
            float horizontal = System.Math.Min(1f, Ui.Aspect() / (16f / 9f));
            int textWidth = System.Math.Max(1, (int)(MaxTextWidth * horizontal));
            if (_revision != _lines.Revision || badge != _visibleBadge || textWidth != _textWidth)
            {
                _revision = _lines.Revision; _visibleBadge = badge; _textWidth = textWidth;
                _rows.Clear();
                if (badge != null) foreach (string s in FeedLines.Wrap(badge, textWidth).Take(2)) _rows.Add((s, Badge, long.MaxValue, long.MaxValue));
                foreach (var r in _lines.VisibleLines(textWidth, MaxRows - _rows.Count)) _rows.Add((r.text, Text, r.until, r.seq));
            }
            if (_rows.Count == 0) return;
            float width = 28f + _rows.Max(r => FeedLines.Width(r.text)) / horizontal;
            float x = Right - width + 12f;   // the text's left edge: the box starts 12 px further left
            float h = Line * _rows.Count + 14f;
            float shift = _shift.Update(_rows[0].seq, Line, now, Visuals.Animations);
            using (Ui.Motion("feed", SlideFrom.Right))
            {
                Ui.Rect((x - 12f + width / 2f) / 1280f, (Top - 7f + h / 2f) / 720f, width / 1280f, h / 720f, Color.FromArgb(160, 0, 0, 0));
                for (int i = 0; i < _rows.Count; i++)
                    Ui.Text(_rows[i].text, x / 1280f, (Top + i * Line + shift) / 720f, 0.34f,
                            Ui.Fade(_rows[i].color, Motion.LineAlpha(_rows[i].until, now, Visuals.Animations)));
            }
        }
    }
}
