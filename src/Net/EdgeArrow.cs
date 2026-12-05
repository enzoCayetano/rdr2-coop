// Off-screen partner arrows ([Visuals] PartnerArrows): where an arrow for a partner out of view goes, and when it
// shows. Pure, so the tests run it without the game; src/Mod/PartnerArrows.cs draws it.
using System;
using System.Collections.Generic;

namespace RDR2Coop.Net
{
    public static class EdgeArrow
    {
        public const float MinDistance = 3f;   // beside us: the name tag over their head covers it
        const float Margin = 0.04f;            // in view this close to the edge: the arrow stays until they really are in

        /// <summary>Degrees clockwise from where the camera looks to the target, in -180..180. heading: the gameplay
        /// camera's Z rotation (the game's degrees; 0 looks north). The same spot, or straight above: 0.</summary>
        public static float Angle(Vec3 camera, float heading, Vec3 target)
        {
            float dx = target.X - camera.X, dy = target.Y - camera.Y;
            if (Math.Abs(dx) < 0.01f && Math.Abs(dy) < 0.01f) return 0f;
            float a = (float)(Math.Atan2(dx, dy) * 180 / Math.PI) + heading;
            while (a > 180f) a -= 360f;
            while (a < -180f) a += 360f;
            return a;
        }

        /// <summary>The arrow's centre on the 1280x720 grid: an ellipse round the middle of the screen, clear of the
        /// minimap at the bottom left and inside the screen's edges.</summary>
        public static (float x, float y) Place(float angle)
        {
            double r = angle * Math.PI / 180;
            return (640f + 460f * (float)Math.Sin(r), 360f - 225f * (float)Math.Cos(r));
        }

        /// <summary>Whether to draw this arrow: not beside us, and not while the partner is on screen. With a margin
        /// once it showed, so an arrow at the edge does not flicker. was: it showed last frame; x, y: where their
        /// head landed on screen (0-1).</summary>
        public static bool Show(bool was, bool projected, float x, float y, float distance)
        {
            if (distance < MinDistance) return false;
            if (!projected) return true;
            float m = was ? Margin : 0f;
            return x < m || x > 1f - m || y < m || y > 1f - m;
        }

        /// <summary>The label box moved clear of what is already on screen: down when it sits in the top half, up in
        /// the bottom. taken: the panels and the boxes placed so far this frame.</summary>
        public static HudRect Clear(HudRect box, IEnumerable<HudRect> taken)
        {
            bool down = box.Top + box.Height / 2f < 0.5f;
            var r = box;
            for (int i = 0; i < 8; i++)
            {
                HudRect? hit = null;
                foreach (var t in taken) if (r.Intersects(t)) { hit = t; break; }
                if (!hit.HasValue) break;
                var h = hit.Value;
                r = down ? new HudRect(r.Left, h.Top + h.Height + 0.005f, r.Width, r.Height)
                         : new HudRect(r.Left, h.Top - r.Height - 0.005f, r.Width, r.Height);
            }
            return r;
        }
    }
}
