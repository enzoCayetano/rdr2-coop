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

        m = new PadMap();
        check(At(m, PadButton.LS, Play, 0) == "", "play: LS alone never opens the menu");
        check(At(m, PadButton.LS, Play, 1000) == "", "play: a held LS never opens the menu");
        m = new PadMap();
        check(At(m, PadButton.RS, Play, 0) == "", "play: RS alone never opens the menu");
        check(At(m, PadButton.RS, Play, 1000) == "", "play: a held RS never opens the menu");

        m = new PadMap();
        check(At(m, PadButton.LS, Play, 0) == "", "play: the first stick only starts the window");
        check(At(m, PadButton.LS | PadButton.RS, Play, 200) == "OpenMenu", "play: LS then RS within 250 ms opens the menu");
        check(At(m, PadButton.LS | PadButton.RS, Play, 2016) == "", "play: both sticks held open the menu once");

        m = new PadMap();
        check(At(m, PadButton.LS, Play, 0) == "", "play: the first stick only starts the window");
        check(At(m, PadButton.LS | PadButton.RS, Play, 300) == "", "play: LS then RS after 250 ms does not open");

        m = new PadMap();
        foreach (var b in new[] { PadButton.A, PadButton.B, PadButton.X, PadButton.Y, PadButton.Up, PadButton.Down, PadButton.Left, PadButton.Right })
        {
            m = new PadMap();
            check(At(m, b, Play, 0) == "", "play: " + b + " does nothing in play");
            check(At(m, b, Play, 5000) == "", "play: a held " + b + " does nothing in play");
        }

        m = new PadMap();
        check(At(m, PadButton.Up, Question, 0) == "", "question: the press starts the hold");
        check(At(m, PadButton.Up, Question, 599) == "", "question: 599 ms is not an answer");
        check(At(m, PadButton.Up, Question, 600) == "Yes", "question: D-pad Up held 600 ms answers Yes");
        check(At(m, PadButton.Up, Question, 2000) == "", "question: holding Up answers once");

        m = new PadMap();
        check(At(m, PadButton.Down, Question, 0) == "", "question: the press starts the hold");
        check(At(m, PadButton.Down, Question, 500) == "", "question: a D-pad Down tap under 600 ms answers nothing");
        check(At(m, PadButton.None, Question, 516) == "", "question: letting go has no answer");

        m = new PadMap();
        check(At(m, PadButton.LS, Question, 0) == "", "question: the first stick only starts the window");
        check(At(m, PadButton.LS | PadButton.RS, Question, 100) == "OpenMenu", "question: both sticks still open the menu");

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
