// Controller buttons to co-op commands, without the game: PadInput reads the pad, this decides what a press means.
using System;
using System.Collections.Generic;
using System.Linq;

namespace RDR2Coop.Net
{
    [Flags]
    public enum PadButton
    {
        None = 0, Up = 1, Down = 2, Left = 4, Right = 8, A = 16, B = 32, X = 64, Y = 128, LB = 256, RB = 512, LS = 1024, RS = 2048
    }

    public enum PadContext { Play, Question, Menu, Typing }

    public enum PadCommand { OpenMenu, Up, Down, Left, Right, Accept, Back, TabLeft, TabRight, Search, Refresh, Yes, No }

    public sealed class PadMap
    {
        // Play and Question: holding a combo opens the menu (D-pad Up whistles for the horse in the game). Question: Up and Down answer.
        public const PadButton DefaultMenu = PadButton.RB | PadButton.Y;
        public const string DefaultMenuName = "RB+Y";
        public const int MenuHoldMs = 500, HoldAnswerMs = 600, RepeatDelayMs = 400, RepeatEveryMs = 120, ReleaseMs = 400;

        static readonly PadButton[] Buttons = { PadButton.Up, PadButton.Down, PadButton.Left, PadButton.Right, PadButton.A, PadButton.B, PadButton.X, PadButton.Y, PadButton.LB, PadButton.RB, PadButton.LS, PadButton.RS };
        const PadButton Directional = PadButton.Up | PadButton.Down | PadButton.Left | PadButton.Right;

        readonly PadButton _menu;
        bool _comboHeld, _comboOpened;
        long _comboAt;

        public PadMap() : this(DefaultMenu) { }

        public PadMap(PadButton menuCombo) { _menu = menuCombo == PadButton.None ? DefaultMenu : menuCombo; }

        /// <summary>The buttons whose hold opens the menu.</summary>
        public PadButton Menu => _menu;

        /// <summary>"RB+Y" to the buttons. Empty, unknown or a number is not the player's combo: DefaultMenu, ok false.</summary>
        public static PadButton ParseCombo(string text, out bool ok)
        {
            ok = false;
            PadButton combo = PadButton.None;
            if (string.IsNullOrWhiteSpace(text)) return DefaultMenu;
            foreach (string part in text.Split('+'))
            {
                string name = part.Trim();
                if (name.Length == 0 || char.IsDigit(name[0])) return DefaultMenu;
                if (!Enum.TryParse(name, true, out PadButton b) || b == PadButton.None || !Enum.IsDefined(typeof(PadButton), b))
                    return DefaultMenu;
                combo |= b;
            }
            if (combo == PadButton.None) return DefaultMenu;
            ok = true;
            return combo;
        }

        /// <summary>The hint's text: the player's own order and names, or the default when the combo is not understood.</summary>
        public static string ComboLabel(string text, out bool ok)
        {
            ParseCombo(text, out ok);
            if (!ok) return DefaultMenuName;
            return string.Join("+", text.Split('+').Select(p => p.Trim().ToUpperInvariant()));
        }

        PadButton _held;
        PadContext _context = PadContext.Play;
        bool _started;
        PadButton _blocked;                 // held when the context changed: ignored until let go
        readonly long[] _downAt = new long[Buttons.Length];
        readonly bool[] _heldLong = new bool[Buttons.Length];
        readonly bool[] _answered = new bool[Buttons.Length];
        readonly bool[] _up = new bool[Buttons.Length];     // seen up since the menu opened
        readonly long[] _upAt = new long[Buttons.Length];   // when it went up
        PadButton _repeat;
        long _repeatAt;

        /// <summary>The commands this frame's buttons mean. Empty when nothing was pressed.</summary>
        public List<PadCommand> Step(PadButton held, PadContext context, long nowMs)
        {
            var output = new List<PadCommand>();
            bool enteredMenu = context == PadContext.Menu && (!_started || context != _context);
            if (!_started) { _started = true; _context = context; }
            else if (context != _context)
            {
                // The button that changed the context (B closing the menu) must not act in the new one.
                _blocked |= _held | held;
                _repeat = PadButton.None;
                _context = context;
            }
            // A button already up when the menu opened is not a press that just happened.
            if (enteredMenu)
                for (int i = 0; i < Buttons.Length; i++)
                    if ((held & Buttons[i]) == 0) { _up[i] = true; _upAt[i] = nowMs - ReleaseMs; }

            // A menu button stays held until it has been up for ReleaseMs: the pad drops one for a frame or two now
            // and then, which read as a fresh press (a tick box flickered while A was held).
            held = Steady(held, context, nowMs);
            PadButton pressed = held & ~_held;
            for (int i = 0; i < Buttons.Length; i++)
            {
                PadButton b = Buttons[i];
                if ((held & b) == 0) { _blocked &= ~b; _heldLong[i] = false; _answered[i] = false; }
                else if ((pressed & b) != 0) { _heldLong[i] = true; _downAt[i] = nowMs; _answered[i] = false; }
            }
            _held = held;

            PadButton fresh = pressed & ~_blocked;
            if (context == PadContext.Typing) return output;

            if (context == PadContext.Play || context == PadContext.Question)
            {
                HoldCombo(held, nowMs, output);
                if (context == PadContext.Play) return output;
                Hold(PadButton.Up, PadCommand.Yes, held, nowMs, output, HoldAnswerMs);
                Hold(PadButton.Down, PadCommand.No, held, nowMs, output, HoldAnswerMs);
                return output;
            }

            // Menu: Up and Down repeat while held, the rest act on the press.
            PadButton dir = (fresh & PadButton.Up) != 0 ? PadButton.Up : (fresh & PadButton.Down) != 0 ? PadButton.Down : PadButton.None;
            if (dir != PadButton.None)
            {
                output.Add(dir == PadButton.Up ? PadCommand.Up : PadCommand.Down);
                _repeat = dir;
                _repeatAt = nowMs + RepeatDelayMs;
            }
            else if (_repeat == PadButton.None || (held & _repeat) == 0) _repeat = PadButton.None;
            else if (nowMs >= _repeatAt)
            {
                output.Add(_repeat == PadButton.Up ? PadCommand.Up : PadCommand.Down);
                _repeatAt += RepeatEveryMs;
            }

            if ((fresh & PadButton.Left) != 0) output.Add(PadCommand.Left);
            if ((fresh & PadButton.Right) != 0) output.Add(PadCommand.Right);
            if ((fresh & PadButton.A) != 0) output.Add(PadCommand.Accept);
            if ((fresh & PadButton.B) != 0) output.Add(PadCommand.Back);
            if ((fresh & PadButton.X) != 0) output.Add(PadCommand.Search);
            if ((fresh & PadButton.Y) != 0) output.Add(PadCommand.Refresh);
            if ((fresh & PadButton.LB) != 0) output.Add(PadCommand.TabLeft);
            if ((fresh & PadButton.RB) != 0) output.Add(PadCommand.TabRight);
            return output;
        }

        // The D-pad keeps the plain read: its repeat counts real presses, and a dropped frame is the game's.
        PadButton Steady(PadButton held, PadContext context, long nowMs)
        {
            if (context != PadContext.Menu) return held;
            PadButton steady = held;
            for (int i = 0; i < Buttons.Length; i++)
            {
                PadButton b = Buttons[i];
                if ((b & Directional) != 0) continue;
                if ((held & b) != 0) { _up[i] = false; continue; }
                if (!_up[i]) { _up[i] = true; _upAt[i] = nowMs; }
                if (nowMs - _upAt[i] < ReleaseMs) steady |= b;
            }
            return steady;
        }

        // The menu combo: every button of it down together for MenuHoldMs, once per hold. Letting go of one starts over.
        void HoldCombo(PadButton held, long nowMs, List<PadCommand> output)
        {
            if ((held & _menu) != _menu || (_blocked & _menu) != 0) { _comboHeld = false; return; }
            if (!_comboHeld) { _comboHeld = true; _comboOpened = false; _comboAt = nowMs; return; }
            if (_comboOpened || nowMs - _comboAt < MenuHoldMs) return;
            _comboOpened = true;
            output.Add(PadCommand.OpenMenu);
        }

        // A hold long enough, once per press: the menu in play, a Y/N answer to a question.
        void Hold(PadButton button, PadCommand command, PadButton held, long nowMs, List<PadCommand> output, int ms)
        {
            if ((held & button) == 0 || (_blocked & button) != 0) return;
            int i = Array.IndexOf(Buttons, button);
            if (_answered[i] || !_heldLong[i] || nowMs - _downAt[i] < ms) return;
            _answered[i] = true;
            output.Add(command);
        }
    }
}
