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
    }

    static bool Fresh(CrewSave s) => s != null && s.SlotsUnlocked == 1 && s.Men != null && s.Fallen != null
        && s.Men.Count == 0 && s.Fallen.Count == 0;

    static bool Same(GuardRecord a, GuardRecord b) =>
        a.Id == b.Id && a.Name == b.Name && a.KilledBy == b.KilledBy && a.Bio == b.Bio
        && a.Model == b.Model && a.Outfit == b.Outfit && a.Sidearm == b.Sidearm && a.LongGun == b.LongGun
        && a.Horse == b.Horse && a.HorseOutfit == b.HorseOutfit
        && a.HiredDay == b.HiredDay && a.DaysRidden == b.DaysRidden && a.LastRiddenDay == b.LastRiddenDay
        && a.FightsSurvived == b.FightsSurvived && a.Kills == b.Kills && a.NemesesKilled == b.NemesesKilled
        && a.AmbushesBeaten == b.AmbushesBeaten && a.Revives == b.Revives && a.DiedDay == b.DiedDay
        && a.State == b.State && a.LaidUpUntil == b.LaidUpUntil && a.BledMs == b.BledMs;
}
