// The mission leash (src/Mod/MissionLeash.cs uses it): how far from the host a guest in a story mission
// may go, and how much of their movement away from the host is cut. Pure: no game calls. The zones are the
// author's numbers: a warning from 150 m, movement away slowed from 180 m, stopped at 200 m; past 300 m the
// leash lets go and MissionParty's own "going to the host" prompt takes over. It arms only once we have been
// within 200 m: a guest who joined far away is walked in by that prompt first, never dragged.
using System;

namespace RDR2Coop.Net
{
    public enum LeashZone { Free, Warn, Slow, Stop }

    public sealed class Leash
    {
        public const float WarnAt = 150f, SlowAt = 180f, StopAt = 200f, LetGoAt = Authority.LeaveRadius;
        public const float SlowFrom = 12f;   // m/s allowed outward at SlowAt, falling evenly to 0 at StopAt

        public bool Armed { get; private set; }

        /// <summary>Each tick: the zone for this distance from the host. on: the host has the leash on.</summary>
        public LeashZone Tick(bool on, float distance)
        {
            if (!on || distance > LetGoAt) { Armed = false; return LeashZone.Free; }
            if (distance <= StopAt) Armed = true;
            if (!Armed) return LeashZone.Free;
            if (distance >= StopAt) return LeashZone.Stop;
            if (distance >= SlowAt) return LeashZone.Slow;
            if (distance >= WarnAt) return LeashZone.Warn;
            return LeashZone.Free;
        }

        /// <summary>The velocity to use instead: only the part moving away from the host is cut, never the
        /// sideways or downward part, and never movement back to the host.</summary>
        public static Vec3 Hold(Vec3 me, Vec3 host, Vec3 velocity)
        {
            float dx = me.X - host.X, dy = me.Y - host.Y, distance = (float)Math.Sqrt(dx * dx + dy * dy);
            if (distance < 0.1f) return velocity;
            float outX = dx / distance, outY = dy / distance;
            float outward = velocity.X * outX + velocity.Y * outY;
            if (outward <= 0f) return velocity;
            float allowed = distance <= SlowAt ? float.MaxValue
                          : distance >= StopAt ? 0f
                          : SlowFrom * (StopAt - distance) / (StopAt - SlowAt);
            if (outward <= allowed) return velocity;
            float cut = outward - allowed;
            return new Vec3(velocity.X - cut * outX, velocity.Y - cut * outY, velocity.Z);
        }
    }
}
