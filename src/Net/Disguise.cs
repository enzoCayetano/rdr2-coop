// Masks in the law overhaul: whether the law can put a face to a crime, and how
// close a lawman has to get before a mask makes him suspicious. Pure .NET so it
// can be tested without the game.
namespace RDR2Coop.Net
{
    public static class Disguise
    {
        public const float UnmaskRange = 50f;
        public const long UnmaskMs = 60000;

        // RDR2 has no BANDANA component category. A raised bandana is reported as
        // these components instead (probed in game, 0.10.0-beta.9).
        public static readonly uint[] MaskComponents = { 0x4A9DA893u, 0x733849E4u, 0x9C5D9C90u };

        public static bool IsMaskComponent(uint component)
        {
            for (int i = 0; i < MaskComponents.Length; i++)
                if (MaskComponents[i] == component) return true;
            return false;
        }

        public struct Suspect
        {
            public uint Outfit;
            public uint HorseModel;
            public uint HorseCoat;
            public bool Masked;
        }

        // Who you look like: clothes and horse. The mask itself never enters the
        // description, so putting it on or taking it off cannot change a match.
        public static bool Matches(Suspect seen, Suspect now) =>
            seen.Outfit == now.Outfit && seen.HorseModel == now.HorseModel && seen.HorseCoat == now.HorseCoat;

        // Taking the mask off in sight, near the scene and soon after the crime
        // lets a witness describe you.
        public static bool GivesAway(float distToScene, long msSinceCrime, bool seen) =>
            seen && distToScene <= UnmaskRange && msSinceCrime <= UnmaskMs;
    }

    // A lawman near a masked player who is not wanted yet: a warning after
    // WarnMs in range, a confrontation after ConfrontMs. Step is called every
    // tick; leaving Range resets the clock and the line.
    public sealed class MaskSuspicion
    {
        public const int WarnMs = 20000;
        public const int ConfrontMs = 40000;
        public const float Range = 15f;

        int _stage = -1;   // -1 out of range, 0 in range, 1 warned, 2 confronted
        long _since;

        // Reserved: only the town ambience (0) starts suspicion today; a non-town value would need its own rule.
        public static bool ShouldStart(bool masked, bool wanted, float distToLawman, int ambience) =>
            masked && !wanted && distToLawman <= Range && ambience == 0;

        // True only when Line changes: the first tick in range is silent (Line is
        // still null), and leaving range is silent too while it resets the clock.
        // NaN counts as out of range.
        public bool Step(long now, float distToLawman)
        {
            if (!(distToLawman <= Range)) { _stage = -1; return false; }
            if (_stage < 0) { _stage = 0; _since = now; return false; }
            long inRange = now - _since;
            int next = inRange >= ConfrontMs ? 2 : inRange >= WarnMs ? 1 : 0;
            if (next == _stage) return false;
            _stage = next;
            return true;
        }

        public string Line =>
            _stage == 2 ? "Last warning: take it off now." :
            _stage == 1 ? "Take that mask off, mister." : null;
    }
}
