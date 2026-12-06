using System;
using System.Collections.Generic;
using RDR2Coop.Net;

static class BodyguardCrewTests
{
    public static void Run(Action<bool, string> check)
    {
        var crew = new CrewSave
        {
            Version = CrewSave.CurrentVersion,
            SlotsUnlocked = 2,
            Men = new List<GuardRecord>
            {
                new GuardRecord
                {
                    Id = "a1", Name = "Silas Crowe", State = GuardState.Active, Model = 0x11223344, Outfit = 0x55667788,
                    Sidearm = 0xAABBCCDD, LongGun = 0xEEFF0011, Horse = 0x22334455, HorseOutfit = 0x66778899,
                    HiredDay = 1000, DaysRidden = 4, LastRiddenDay = 1003, FightsSurvived = 7, Kills = 12,
                    NemesesKilled = 2, AmbushesBeaten = 1, Revives = 3, Bio = "A drifter from Armadillo.",
                    Look = new Appearance
                    {
                        Model = 0x11223344,
                        Tags = new List<MetaTag>
                        {
                            new MetaTag { Drawable = 0x1111, Albedo = 0x2222, Normal = 0x3333, Material = 0x4444, Palette = 0x5555, Tint0 = 1, Tint1 = 2, Tint2 = 3 },
                        },
                    },
                },
                new GuardRecord { Id = "a2", Name = "Amos Pike", State = GuardState.LaidUp, LaidUpUntil = 5555, BledMs = 1234 },
            },
            Fallen = new List<GuardRecord>
            {
                new GuardRecord { Id = "a0", Name = "Jeb Hale", State = GuardState.Dead, DiedDay = 1001, KilledBy = "Jim Bell" },
            },
        };
        CrewReadResult result = CrewFile.Read(CrewFile.Write(crew), out var back);
        check(result == CrewReadResult.Ok && Same(crew.Men[0], back.Men[0]) && Same(crew.Men[1], back.Men[1])
            && Same(crew.Fallen[0], back.Fallen[0]) && back.SlotsUnlocked == 2 && back.Version == CrewSave.CurrentVersion,
            "a crew and its fallen survive a save and a read");

        check(CrewFile.Read("", out var empty) == CrewReadResult.Empty && Fresh(empty), "an empty file is an empty crew");
        check(CrewFile.Read(null, out var none) == CrewReadResult.Empty && Fresh(none), "a missing file is an empty crew");
        check(CrewFile.Read("{not json", out var broken) == CrewReadResult.Corrupt && Fresh(broken), "a corrupt file is reported and gives a fresh crew");
        check(CrewFile.Read("{\"Version\":99,\"Men\":[],\"Fallen\":[]}", out var newer) == CrewReadResult.TooNew && Fresh(newer),
            "a save from a newer version is refused, not misread");
        check(CrewFile.Read("{\"Version\":1}", out var bare) == CrewReadResult.Ok && Fresh(bare) && bare.Version == 1,
            "a bare save gets its lists and slots filled in");
        check(CrewFile.Read("{\"Version\":1,\"Men\":[null],\"Fallen\":[null]}", out var nulls) == CrewReadResult.Ok
            && nulls.Men.Count == 0 && nulls.Fallen.Count == 0, "null entries are dropped instead of crashing the load");
    }

    static bool Fresh(CrewSave s) => s != null && s.SlotsUnlocked == 1 && s.Men != null && s.Fallen != null
        && s.Men.Count == 0 && s.Fallen.Count == 0;

    public static void RunRules(Action<bool, string> check)
    {
        check(GuardRules.Hurt(GuardState.Active, 41, false) == GuardState.Active
            && GuardRules.Hurt(GuardState.Active, 40, false) == GuardState.Downed
            && GuardRules.Hurt(GuardState.Active, 0, true) == GuardState.Dead
            && GuardRules.Hurt(GuardState.Downed, 39, false) == GuardState.Dead
            && GuardRules.Hurt(GuardState.Downed, 40, false) == GuardState.Downed,
            "a hit to 40 puts him down; a killing hit or a hit while down kills him for good");

        check(GuardRules.BleedPaused(true, false, false, false, true) && GuardRules.BleedPaused(false, true, false, false, true)
            && GuardRules.BleedPaused(false, false, true, false, true) && GuardRules.BleedPaused(false, false, false, true, true)
            && GuardRules.BleedPaused(false, false, false, false, false) && !GuardRules.BleedPaused(false, false, false, false, true),
            "the bleed-out pauses for loads, cutscenes, card games, a downed player and a partner");
        check(!GuardRules.BledOut(GuardRules.BleedOutMs - 1) && GuardRules.BledOut(GuardRules.BleedOutMs), "he bleeds out on the minute");

        long now = 5000;
        check(GuardRules.LaidUpUntil(now) == now + GuardRules.LaidUpMinutes, "a revive lays him up for a game day");
        check(GuardRules.ClampLaidUp(now + 5000, now) == now + GuardRules.LaidUpMinutes
            && GuardRules.ClampLaidUp(now + 100, now) == now + 100, "a clock that went backward never lays him up past a day");
        check(GuardRules.Recover(GuardState.LaidUp, 100, 99) == GuardState.LaidUp
            && GuardRules.Recover(GuardState.LaidUp, 100, 100) == GuardState.OffDuty, "he is fit once the laid-up minute passes");
        check(GuardRules.OnLoad(GuardState.Downed) == GuardState.LaidUp && GuardRules.OnLoad(GuardState.Active) == GuardState.Active
            && GuardRules.OnLoad(GuardState.Dead) == GuardState.Dead, "a man down when the game closed comes back laid up, never dead");
        check(GuardRules.OnLoadUntil(GuardState.Downed, 0, 5000) == 5000 + GuardRules.LaidUpMinutes
            && GuardRules.OnLoadUntil(GuardState.LaidUp, 7000, 5000) == 5000 + GuardRules.LaidUpMinutes
            && GuardRules.OnLoadUntil(GuardState.Active, 0, 5000) == 0,
            "a man down at close is laid up for a day from now; a clock that went backward still cannot lay him up past a day");
        check(GuardRules.BleedAdvance(0, 60000, true) == 0 && GuardRules.BleedAdvance(0, 60000, false) == 60000
            && GuardRules.BleedAdvance(1000, -50, false) == 1000,
            "the bleed-out only advances by real unpaused time");

        check(GuardRules.GameMinutes(1899, 1, 2, 0, 0) - GuardRules.GameMinutes(1899, 1, 1, 0, 0) == 1440
            && GuardRules.GameMinutes(1900, 3, 1, 0, 0) - GuardRules.GameMinutes(1900, 2, 1, 0, 0) == 28 * 1440
            && GuardRules.GameMinutes(1901, 1, 1, 0, 0) - GuardRules.GameMinutes(1900, 1, 1, 0, 0) == 365 * 1440,
            "game minutes climb across days, months and years");

        check(GuardRules.SlotsFor(1, new[] { Man(10, 2) }) == 1 && GuardRules.SlotsFor(1, new[] { Man(10, 3) }) == 2
            && GuardRules.SlotsFor(1, new[] { Man(25, 7) }) == 3 && GuardRules.SlotsFor(3, new GuardRecord[0]) == 3,
            "a surviving man unlocks slots and a slot never locks again");
        check(!GuardRules.CanHire(1, 1) && GuardRules.CanHire(1, 2) && GuardRules.CanHire(2, 3) && !GuardRules.CanHire(3, 3),
            "hiring needs a free slot, counting every living man");
        check(GuardRules.SpawnCap(0) == 3 && GuardRules.SpawnCap(3) == 0 && GuardRules.SpawnCap(5) == 0,
            "spawned men are capped at three, and enRage's companions take room");

        check(!GuardRules.CountsAsDay(GuardRules.DayMinMinutes - 1, 900) && !GuardRules.CountsAsDay(GuardRules.DayMinMinutes, 499)
            && GuardRules.CountsAsDay(GuardRules.DayMinMinutes, 500), "a day ridden needs time out and ground covered");

        check(GuardRules.KilledByText(true, "X") == "you" && GuardRules.KilledByText(false, null) == "a stranger"
            && GuardRules.KilledByText(false, "") == "a stranger" && GuardRules.KilledByText(false, "Jim Bell") == "Jim Bell",
            "the fallen reads the killer's name, or you, or a stranger");
        check(GuardRules.DayText(0) == "1 Jan 1800" && GuardRules.DayText(31) == "1 Feb 1800"
            && GuardRules.DayText(365) == "1 Jan 1801" && GuardRules.DayText(int.MaxValue) == "an unknown day",
            "a fallen day reads as the game's date");

        var f = new FightTracker();
        check(!f.Update(true, false, 0) && !f.Update(false, false, 1000) && !f.Update(false, false, 20999)
            && f.Update(false, false, 21000) && !f.Update(false, false, 22000),
            "a fight counts as survived once it has been quiet for 20 s, once");
        var h = new FightTracker();
        check(!h.Update(true, true, 0) && !h.Update(false, false, 1000) && !h.Update(false, false, 21000),
            "a fight he went down in does not count as survived");

        var taken = new List<string> { "Silas Crowe", "Amos Pike", "Jeb Hale", "Eli Shaw", "Roy Tate", "Boone Voss", "Zeke Cobb", "Levi Slade", "Otis Mercer", "Ezra Doyle" };
        var rng = new Random(7);
        bool clean = true;
        for (int i = 0; i < 200; i++)
        {
            string name = BodyguardRules.UniqueName(rng, taken);
            if (name == null || taken.Contains(name)) { clean = false; break; }
        }
        check(clean, "a new hire never takes the name of a living or fallen man");
    }

    static GuardRecord Man(int fights, int days) => new GuardRecord { FightsSurvived = fights, DaysRidden = days };

    // His face and clothes: every saved piece comes back, so the man looks the same next session.
    static bool SameLook(Appearance a, Appearance b)
    {
        if (a.Model != b.Model) return false;
        int an = a.Tags?.Count ?? 0, bn = b.Tags?.Count ?? 0;
        if (an != bn) return false;
        for (int i = 0; i < an; i++)
        {
            var x = a.Tags[i];
            var y = b.Tags[i];
            if (x.Drawable != y.Drawable || x.Albedo != y.Albedo || x.Normal != y.Normal || x.Material != y.Material
                || x.Palette != y.Palette || x.Tint0 != y.Tint0 || x.Tint1 != y.Tint1 || x.Tint2 != y.Tint2) return false;
        }
        return true;
    }

    static bool Same(GuardRecord a, GuardRecord b) =>        a.Id == b.Id && a.Name == b.Name && a.KilledBy == b.KilledBy && a.Bio == b.Bio
        && a.Model == b.Model && a.Outfit == b.Outfit && a.Sidearm == b.Sidearm && a.LongGun == b.LongGun
        && a.Horse == b.Horse && a.HorseOutfit == b.HorseOutfit
        && a.HiredDay == b.HiredDay && a.DaysRidden == b.DaysRidden && a.LastRiddenDay == b.LastRiddenDay
        && a.FightsSurvived == b.FightsSurvived && a.Kills == b.Kills && a.NemesesKilled == b.NemesesKilled
        && a.AmbushesBeaten == b.AmbushesBeaten && a.Revives == b.Revives && a.DiedDay == b.DiedDay
        && a.State == b.State && a.LaidUpUntil == b.LaidUpUntil && a.BledMs == b.BledMs
        && SameLook(a.Look, b.Look);
}
