// The downed panel (what it says: src/Net/DownedPanel.cs): a box low in the middle of the 16:9 area with the time
// left, who can help, and the revive's progress. Clear of the story's subtitles and the co-op notes on the right.
using System.Drawing;
using RDR2Coop.Net;

namespace RDR2Coop.Mod
{
    static class DownedScreen
    {
        const float Left = 480f, Top = 506f, Width = 320f, Height = 104f;
        static readonly Color Paper = Color.FromArgb(255, 240, 232, 213), Muted = Color.FromArgb(235, 201, 196, 181),
                              Red = Color.FromArgb(255, 237, 122, 103), Gold = Color.FromArgb(255, 224, 195, 131),
                              Ink = Color.FromArgb(184, 19, 17, 15), Track = Color.FromArgb(200, 94, 88, 77);

        public static void Draw(DownedPanel p)
        {
            Ui.Centered(true);
            try
            {
                Ui.Box(Left, Top, Width, Height, Ink);
                Ui.TextAt("DOWNED", Left + Width / 2f, Top + 6f, 0.5f, Red, Ui.TitleFont, TextSide.Centre);
                const float barX = 496f, barY = 546f, barW = 236f;
                Ui.Box(barX, barY, barW, 5, Track);
                if (p.Fill > 0) Ui.Box(barX, barY, barW * p.Fill, 5, p.Reviving ? Gold : p.Urgent ? Red : Paper);
                if (p.Clock.Length > 0) Ui.TextAt(p.Clock, Left + Width - 16f, Top + 32f, 0.32f, p.Urgent ? Red : Paper, Ui.BodyFont, TextSide.Right);
                Ui.TextAt(p.Status, Left + Width / 2f, Top + 52f, 0.34f, Paper, Ui.BodyFont, TextSide.Centre);
                if (p.Hint.Length > 0) Ui.TextAt(p.Hint, Left + Width / 2f, Top + 76f, 0.28f, Muted, Ui.BodyFont, TextSide.Centre);
            }
            finally { Ui.Centered(false); }
        }
    }
}
