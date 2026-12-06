// Controller buttons to co-op commands, without the game: each test drives PadMap frame by frame.
using System;
using RDR2Coop.Net;

static class PadMapTests
{
    static string At(PadMap map, PadButton held, PadContext context, long nowMs)
    {
        return string.Join(",", map.Step(held, context, nowMs));
    }

    const PadContext Menu = PadContext.Menu, Play = PadContext.Play, Question = PadContext.Question, Typing = PadContext.Typing;

    public static void Run(Action<bool, string> check)
    {
        var m = new PadMap();
        check(At(m, PadButton.A, Menu, 0) == "Accept", "menu: A press gives Accept");
        check(At(m, PadButton.A, Menu, 16) == "", "menu: holding A gives nothing more");
        check(At(m, PadButton.A, Menu, 500) == "", "menu: a long hold still gives one Accept");

        // A pad drops a held button for a frame or two now and then; the menu's tick boxes flickered on that.
        m = new PadMap();
        check(At(m, PadButton.A, Menu, 0) == "Accept", "menu: A pressed once");
        check(At(m, PadButton.None, Menu, 32) == "", "menu: A dropped for a frame gives nothing");
        check(At(m, PadButton.A, Menu, 48) == "", "menu: A back after the drop is the same press");
        check(At(m, PadButton.None, Menu, 96) == "" && At(m, PadButton.None, Menu, 448) == "", "menu: a short release stays quiet");
        check(At(m, PadButton.None, Menu, 496) == "", "menu: the release is seen");
        check(At(m, PadButton.A, Menu, 512) == "Accept", "menu: a real release, then A, gives one more Accept");

        m = new PadMap();
        At(m, PadButton.None, Play, 0);
        check(At(m, PadButton.None, Menu, 16) == "", "menu: opening with nothing held gives nothing");
        check(At(m, PadButton.A, Menu, 32) == "Accept", "menu: the first press after opening works");

        m = new PadMap();
        check(At(m, PadButton.Down, Menu, 0) == "Down", "menu: D-pad Down moves on the press");
        check(At(m, PadButton.Down, Menu, 399) == "", "menu: D-pad Down waits 400 ms");
        check(At(m, PadButton.Down, Menu, 400) == "Down", "menu: D-pad Down repeats at 400 ms");
        check(At(m, PadButton.Down, Menu, 520) == "Down", "menu: D-pad Down repeats every 120 ms");
        check(At(m, PadButton.Down, Menu, 521) == "", "menu: no repeat between ticks");

        m = new PadMap();
        check(At(m, PadButton.Left, Menu, 0) == "Left", "menu: Left moves on the press");
        check(At(m, PadButton.Left, Menu, 1000) == "", "menu: Left does not repeat");

        m = new PadMap();
        check(At(m, PadButton.LB, Menu, 0) == "TabLeft", "menu: LB switches tab left");
        check(At(m, PadButton.RB, Menu, 16) == "TabRight", "menu: RB switches tab right");
        check(At(m, PadButton.X, Menu, 32) == "Search", "menu: X searches");
        check(At(m, PadButton.Y, Menu, 48) == "Refresh", "menu: Y refreshes");
        check(At(m, PadButton.B, Menu, 64) == "Back", "menu: B goes back");

        // D-pad Up whistles for the horse in the game, so the menu opens on a held two-button combo instead.
        const PadButton Combo = PadButton.RB | PadButton.Y;
        m = new PadMap();
        check(At(m, PadButton.RB, Play, 0) == "", "combo: RB alone does nothing");
        check(At(m, Combo, Play, 100) == "", "combo: both held, timer starts");
        check(At(m, Combo, Play, 599) == "", "combo: 499 ms is not enough");
        check(At(m, Combo, Play, 600) == "OpenMenu", "combo: 500 ms with both held opens the menu");
        check(At(m, Combo, Play, 2000) == "", "combo: once per hold");

        m = new PadMap();
        At(m, PadButton.Y, Play, 0);
        At(m, Combo, Play, 50);
        check(At(m, Combo, Play, 550) == "OpenMenu", "combo: Y first then RB works too");

        m = new PadMap();
        At(m, Combo, Play, 0);
        At(m, PadButton.RB, Play, 300);
        check(At(m, Combo, Play, 400) == "" && At(m, Combo, Play, 899) == "" && At(m, Combo, Play, 900) == "OpenMenu", "combo: letting go of one restarts the timer");

        m = new PadMap();
        check(At(m, PadButton.Up, Play, 0) == "" && At(m, PadButton.Up, Play, 5000) == "", "play: holding D-pad Up no longer opens the menu");

        m = new PadMap();
        check(At(m, Combo, Question, 0) == "" && At(m, Combo, Question, 500) == "OpenMenu", "question: the combo still opens the menu");

        m = new PadMap();
        check(At(m, Combo, Menu, 0) == "Refresh,TabRight", "menu: RB+Y are tab and look again, not the combo");
        check(At(m, Combo, Menu, 2000) == "", "menu: holding them does not reopen");

        m = new PadMap();
        At(m, Combo, Menu, 0);
        check(At(m, Combo, Play, 16) == "" && At(m, Combo, Play, 1000) == "", "combo held while the menu closes waits for a fresh press");

        bool ok;
        check(PadMap.ParseCombo("RB+Y", out ok) == Combo && ok, "parse: RB+Y");
        check(PadMap.ParseCombo(" lb + a ", out ok) == (PadButton.LB | PadButton.A) && ok, "parse: spaces and case");
        check(PadMap.ParseCombo("RB+Banana", out ok) == Combo && !ok, "parse: unknown name falls back");
        check(PadMap.ParseCombo("", out ok) == Combo && !ok, "parse: empty falls back");
        check(PadMap.ParseCombo("1", out ok) == Combo && !ok, "parse: a number is not a button");
        check(PadMap.ComboLabel("RB+Y", out ok) == "RB+Y" && ok, "label: the ini text, upper case");
        check(PadMap.ComboLabel(" y + rb ", out ok) == "Y+RB" && ok, "label: keeps the player's order");
        check(PadMap.ComboLabel("", out ok) == "RB+Y" && !ok, "label: the default for a bad combo");
        check(PadMap.ComboLabel("RB+Banana", out ok) == "RB+Y" && !ok, "label: the default for an unknown button");
        m = new PadMap(PadButton.LB | PadButton.A);
        check(At(m, PadButton.LB | PadButton.A, Play, 0) == "" && At(m, PadButton.LB | PadButton.A, Play, 500) == "OpenMenu", "combo: a custom combo works");

        m = new PadMap();
        foreach (var b in new[] { PadButton.A, PadButton.B, PadButton.X, PadButton.Y, PadButton.Down, PadButton.Left, PadButton.Right })
        {
            m = new PadMap();
            check(At(m, b, Play, 0) == "", "play: " + b + " does nothing in play");
            check(At(m, b, Play, 5000) == "", "play: a held " + b + " does nothing in play");
        }

        m = new PadMap();
        check(At(m, PadButton.Up, Question, 0) == "", "question: the press starts the hold");
        check(At(m, PadButton.Up, Question, 599) == "", "question: 599 ms is not an answer");
        check(At(m, PadButton.Up, Question, 600) == "Yes", "question: D-pad Up held 600 ms answers Yes");
        check(At(m, PadButton.Up, Question, 2000) == "", "question: holding Up answers once, no menu");

        m = new PadMap();
        check(At(m, PadButton.Down, Question, 0) == "", "question: the press starts the hold");
        check(At(m, PadButton.Down, Question, 500) == "", "question: a D-pad Down tap under 600 ms answers nothing");
        check(At(m, PadButton.None, Question, 516) == "", "question: letting go has no answer");

        m = new PadMap();
        check(At(m, PadButton.B, Menu, 0) == "Back", "context: B closes the menu");
        check(At(m, PadButton.B, Play, 16) == "", "context: the B that closed the menu fires nothing in play");
        check(At(m, PadButton.None, Play, 32) == "", "context: letting go");
        check(At(m, PadButton.A, Play, 48) == "", "context: a face button still does nothing in play");

        m = new PadMap();
        check(At(m, PadButton.Up, Question, 0) == "", "context: the question's hold starts");
        check(At(m, PadButton.Up, Menu, 500) == "", "context: Up still held into the menu waits for the release");
        check(At(m, PadButton.None, Menu, 516) == "", "context: the release");
        check(At(m, PadButton.Up, Menu, 532) == "Up", "context: a new press in the menu moves");

        m = new PadMap();
        check(At(m, PadButton.A, Typing, 0) == "", "typing: A gives nothing");
        check(At(m, PadButton.Down, Typing, 1000) == "", "typing: a held D-pad gives nothing");
        check(At(m, PadButton.Down, Menu, 1016) == "", "typing: a button held when typing ends waits for the release");
        check(At(m, PadButton.None, Menu, 1032) == "", "typing: the release");
        check(At(m, PadButton.Down, Menu, 1048) == "Down", "typing: a new press after typing works");
    }
}
