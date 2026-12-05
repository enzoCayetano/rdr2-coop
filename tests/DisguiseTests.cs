using System;
using RDR2Coop.Net;
using static RDR2Coop.Net.Disguise;

static class DisguiseTests
{
    public static void Run(Action<bool, string> check)
    {
        // Suspect descriptions: who the law is looking for.
        var seen = new Suspect { Outfit = 7, HorseModel = 9, HorseCoat = 3, Masked = true };
        var same = seen; var otherOutfit = seen; otherOutfit.Outfit = 8; var otherHorse = seen; otherHorse.HorseCoat = 4;
        check(Disguise.Matches(seen, same), "same look matches");
        check(!Disguise.Matches(seen, otherOutfit) && !Disguise.Matches(seen, otherHorse), "another outfit or horse coat does not match");
        var maskedNow = same; maskedNow.Masked = false;
        check(Disguise.Matches(seen, maskedNow) && Disguise.Matches(maskedNow, seen), "the mask alone never changes who you look like");
        var unmasked = new Suspect { Outfit = 7, HorseModel = 9, HorseCoat = 3 };
        check(Disguise.Matches(unmasked, seen), "same pieces with the mask down still match");

        // Taking the mask off where and while it matters gives you away.
        check(Disguise.GivesAway(49f, 30000, true) && Disguise.GivesAway(50f, 60000, true), "in sight, at the scene or within a minute, gives you away");
        check(!Disguise.GivesAway(51f, 30000, true) && !Disguise.GivesAway(50f, 61000, true), "further than 50 m or longer than a minute does not");
        check(!Disguise.GivesAway(0f, 0L, false), "unseen gives nothing away, even right there");

        // Lawmen who get suspicious of a masked face.
        var s = new MaskSuspicion();
        check(!s.Step(0, 20f), "walking away starts nothing");
        check(!s.Step(0, 10f) && s.Line == null, "a lawman within 15 m starts watching, silently");
        check(!s.Step(19999, 10f) && s.Line == null, "no line before 20 s");
        check(s.Step(20000, 10f) && s.Line != null, "a warning after 20 s in range");
        check(!s.Step(25000, 10f), "the same warning does not fire again");
        check(s.Step(40000, 10f) && s.Line.Contains("now"), "and a confrontation after 40 s");
        check(!s.Step(45000, 10f), "the same confrontation does not fire again");

        var reset = new MaskSuspicion();
        reset.Step(0, 10f); reset.Step(10000, 10f);
        check(!reset.Step(10500, 16f) && reset.Line == null, "walking off resets the timer and the line");
        check(!reset.Step(11000, 10f) && reset.Line == null && !reset.Step(30999, 10f) && reset.Step(31000, 10f), "back in range, the 20 s starts over");

        var edge = new MaskSuspicion();
        check(!edge.Step(0, 15.01f) && !edge.Step(19999, 15.01f) && edge.Line == null, "just past 15 m: no watch");
        check(!edge.Step(0, 15f) && !edge.Step(19999, 15f) && edge.Step(20000, 15f), "exactly 15 m counts as in range");

        var nan = new MaskSuspicion();
        check(!nan.Step(0, float.NaN) && nan.Line == null && !nan.Step(19999, float.NaN) && nan.Line == null, "a NaN distance is out of range");
        check(!nan.Step(30000, 10f) && nan.Step(50000, 10f), "in range afterwards, the clock starts fresh");

        check(MaskSuspicion.ShouldStart(true, false, 10f, 0) && MaskSuspicion.ShouldStart(true, false, 15f, 0), "masked, not wanted, a lawman close, in town");
        check(!MaskSuspicion.ShouldStart(false, false, 10f, 0), "no mask, no suspicion");
        check(!MaskSuspicion.ShouldStart(true, true, 10f, 0), "already wanted: the law has bigger worries");
        check(!MaskSuspicion.ShouldStart(true, false, 16f, 0), "no lawman within 15 m");
        check(!MaskSuspicion.ShouldStart(true, false, 10f, 1), "out of town, nobody cares");

        // A raised bandana is these RDR2 components; other clothing is not a mask.
        check(Disguise.IsMaskComponent(0x4A9DA893u) && Disguise.IsMaskComponent(0x733849E4u) && Disguise.IsMaskComponent(0x9C5D9C90u),
            "the bandana-up components count as a mask");
        check(!Disguise.IsMaskComponent(0xB8F8D0AEu) && !Disguise.IsMaskComponent(0x5FC29285u) && !Disguise.IsMaskComponent(0),
            "the bandana-down and neckwear components do not");
    }
}
