// Masks in the law overhaul: whether the law can put a face to a crime, and how
// close a lawman has to get before a mask makes him suspicious. Pure .NET so it
// can be tested; the game side is Task 6 (bookings) and Task 7 (lawmen).
using System;

namespace RDR2Coop.Net
{
    public static class Disguise
    {
        public const float UnmaskRange = 50f;
        public const long UnmaskMs = 60000;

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

        // ambience is 0 in town; Task 7 passes a non-town ambience here so a
        // lawman out in the wild does not bother about a mask.
        public static bool ShouldStart(bool masked, bool wanted, float distToLawman, int ambience) =>
            masked && !wanted && distToLawman <= Range && ambience == 0;

        // True on the first tick in range and each time the stage changes;
        // leaving range is silent.
        public bool Step(long now, float distToLawman)
        {
            if (distToLawman > Range) { _stage = -1; return false; }
            if (_stage < 0) { _stage = 0; _since = now; return true; }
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
