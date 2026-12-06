// The bodyguard crew's rules (src/Mod/BodyguardCrew.cs and src/Mod/Bodyguard.cs use them): going down,
// recovery, earned slots, fights, days and names. Pure: no game calls, so tests/NetTests.csproj runs them.
// The record itself is GuardRecord.cs; orders, kit and the alone rule stay in BodyguardRules.cs.
using System;
using System.Collections.Generic;

namespace RDR2Coop.Net
{
    public static class GuardRules
    {
        public const int MaxHealth = 250;
        public const int DownedHealth = 40;           // a hit to this or below puts him down instead of killing him
        public const int BleedOutMs = 60000;          // real milliseconds he can lie down, counted only while unpaused
        public const int LaidUpMinutes = 1440;        // one game day
        public const int FightQuietMs = 20000;        // no one in the fight for this long: it is over
        public const int BackAfterAloneMs = 30000;    // alone this long after a partner leaves: the men ride back
        public const int SaveEveryMs = 60000;
        public const int DayMinMinutes = 480;         // 8 game hours out
        public const float DayMinMeters = 500f;       // and half a kilometre covered
        public const int MaxMen = 3;
        public const float HorseMinAway = 6f;          // his horse never appears closer to the player than this

        /// <summary>Where his horse comes from, as an offset from the player in his own frame: behind and to one
        /// side, never within HorseMinAway. attempt 0 is the first choice, 1 the mirror side, 2 straight behind.</summary>
        public static (float x, float y) HorseSpot(int slot, int attempt)
        {
            float side = 4f + Math.Max(0, slot);
            switch (attempt)
            {
                case 1: return (-side, -12f - slot);
                case 2: return (0f, -20f - slot);
                default: return (side, -12f - slot);
            }
        }

        /// <summary>What one tick of his health means for his state. Outright deaths are intended: a hit that takes
        /// him from above DownedHealth straight to dead kills him for good.</summary>
        public static GuardState Hurt(GuardState state, int health, bool deadNow)
        {
            if (state == GuardState.Downed) return deadNow || health < DownedHealth ? GuardState.Dead : GuardState.Downed;
            if (state != GuardState.Active) return state;
            if (deadNow) return GuardState.Dead;
            return health <= DownedHealth ? GuardState.Downed : GuardState.Active;
        }

        /// <summary>The bleed-out clock only runs while the player could answer it; a load or a partner joining
        /// must never be what kills him.</summary>
        public static bool BleedPaused(bool loading, bool cutscene, bool tableGame, bool playerDown, bool alone) =>
            loading || cutscene || tableGame || playerDown || !alone;

        public static bool BledOut(int bledMs) => bledMs >= BleedOutMs;

        public static long LaidUpUntil(long nowMinutes) => nowMinutes + LaidUpMinutes;

        /// <summary>Loading an older story save can move the game clock backward; a man is never laid up for more
        /// than a day from now because of it.</summary>
        public static long ClampLaidUp(long until, long nowMinutes) => Math.Min(until, nowMinutes + LaidUpMinutes);

        public static GuardState Recover(GuardState state, long laidUpUntil, long nowMinutes) =>
            state == GuardState.LaidUp && nowMinutes >= laidUpUntil ? GuardState.OffDuty : state;

        /// <summary>What a revive does. The first time he goes down he gets back up and rejoins the fight; a second
        /// down within a game day puts him out to recover (asked for, 5 Dec). A clock that jumped back with an older
        /// save never costs him the second chance.</summary>
        public static ReviveFate Revive(long firstDownAt, long nowMinutes) =>
            firstDownAt == 0 || nowMinutes < firstDownAt || nowMinutes - firstDownAt >= LaidUpMinutes
                ? ReviveFate.BackUp : ReviveFate.LaidUp;

        /// <summary>A man down when the game closed or loaded counts as revived: laid up, never dead.</summary>
        public static GuardState OnLoad(GuardState state) => state == GuardState.Downed ? GuardState.LaidUp : state;

        /// <summary>The laid-up deadline after a load: a man who was down is laid up a day from now; anyone else is
        /// clamped so an older save's clock cannot lay him up past a day.</summary>
        public static long OnLoadUntil(GuardState state, long until, long nowMinutes) =>
            state == GuardState.Downed ? LaidUpUntil(nowMinutes) : until > 0 ? ClampLaidUp(until, nowMinutes) : 0;

        /// <summary>The bleed-out clock only moves by real time while it is not paused; a load's gap never counts.</summary>
        public static int BleedAdvance(int bledMs, long gapMs, bool paused) =>
            paused || gapMs <= 0 ? bledMs : bledMs + (int)Math.Min(int.MaxValue, gapMs);

        /// <summary>Game minutes since 1 Jan 1800, for a clock that can jump backward with an older save.</summary>
        public static long GameMinutes(int year, int month, int day, int hour, int minute) =>
            (long)(new DateTime(year, month, day, hour, minute, 0) - new DateTime(1800, 1, 1)).TotalMinutes;

        /// <summary>Every living man counts against the slots (off duty, laid up and downed included); a man's
        /// record only ever adds a slot.</summary>
        public static int SlotsFor(int unlocked, IEnumerable<GuardRecord> living)
        {
            int slots = Math.Max(1, Math.Min(MaxMen, unlocked));
            if (living == null) return slots;
            foreach (var m in living)
            {
                if (m == null) continue;
                if (m.FightsSurvived >= 25 && m.DaysRidden >= 7) slots = MaxMen;
                else if (m.FightsSurvived >= 10 && m.DaysRidden >= 3) slots = Math.Max(slots, 2);
            }
            return slots;
        }

        public static bool CanHire(int livingMen, int slots) => livingMen < slots;

        /// <summary>enRage's own camp companions ride with the player too, so they take room in the escort.</summary>
        public static int SpawnCap(int enrageCompanions) => Math.Max(0, MaxMen - Math.Max(0, enrageCompanions));

        public static bool CountsAsDay(int minutesOut, float metersTravelled) =>
            minutesOut >= DayMinMinutes && metersTravelled >= DayMinMeters;

        public static string KilledByText(bool byPlayer, string enrageName) =>
            byPlayer ? "you" : string.IsNullOrEmpty(enrageName) ? "a stranger" : enrageName;

        static readonly string[] Months =
        {
            "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec",
        };

        /// <summary>A fallen man's day (days since 1 Jan 1800) as the game's date, e.g. "28 Jan 1899".</summary>
        public static string DayText(int days)
        {
            try
            {
                var d = new DateTime(1800, 1, 1).AddDays(days);
                return $"{d.Day} {Months[d.Month - 1]} {d.Year}";
            }
            catch (ArgumentOutOfRangeException) { return "an unknown day"; }
        }
    }

    /// <summary>One bodyguard's fights: a fight ends after FightQuietMs with no one fighting; it counts as survived
    /// once, and only if he did not go down in it.</summary>
    public sealed class FightTracker
    {
        bool _inFight, _hurt;
        long _quietSince = -1;

        public bool Update(bool anyoneFighting, bool hurt, long now)
        {
            if (anyoneFighting)
            {
                _inFight = true;
                _quietSince = -1;
                if (hurt) _hurt = true;
                return false;
            }
            if (!_inFight) return false;
            if (_quietSince < 0) { _quietSince = now; return false; }
            if (now - _quietSince < GuardRules.FightQuietMs) return false;
            bool survived = !_hurt;
            _inFight = false; _hurt = false; _quietSince = -1;
            return survived;
        }
    }
}
