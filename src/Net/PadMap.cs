// Controller buttons to co-op commands, without the game: PadInput reads the pad, this decides what a press means.
using System;
using System.Collections.Generic;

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
        public const int ComboMs = 250, HoldAnswerMs = 600, RepeatDelayMs = 400, RepeatEveryMs = 120;

        static readonly PadButton[] Buttons = { PadButton.Up, PadButton.Down, PadButton.Left, PadButton.Right, PadButton.A, PadButton.B, PadButton.X, PadButton.Y, PadButton.LB, PadButton.RB, PadButton.LS, PadButton.RS };

        PadButton _held;
        PadContext _context = PadContext.Play;
        bool _started;
        PadButton _blocked;                 // held when the context changed: ignored until let go
        readonly long[] _downAt = new long[Buttons.Length];
        readonly bool[] _heldLong = new bool[Buttons.Length];
        readonly bool[] _answered = new bool[Buttons.Length];
        PadButton _repeat;
        long _repeatAt;
        PadButton _stick;
        long _stickAt;
        bool _comboDone;

        /// <summary>The commands this frame's buttons mean. Empty when nothing was pressed.</summary>
        public List<PadCommand> Step(PadButton held, PadContext context, long nowMs)
        {
            var output = new List<PadCommand>();
            if (!_started) { _started = true; _context = context; }
            else if (context != _context)
            {
                // The button that changed the context (B closing the menu) must not act in the new one.
                _blocked |= _held | held;
                _repeat = PadButton.None;
                _stick = PadButton.None;
                _comboDone = false;
                _context = context;
            }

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
                Sticks(held, fresh, nowMs, output);
                if (context == PadContext.Question)
                {
                    Hold(PadButton.Up, PadCommand.Yes, held, nowMs, output);
                    Hold(PadButton.Down, PadCommand.No, held, nowMs, output);
                }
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

        // Both sticks pressed one after the other, within the window: the co-op menu. One alone is a gameplay press.
        void Sticks(PadButton held, PadButton fresh, long nowMs, List<PadCommand> output)
        {
            bool ls = (held & PadButton.LS) != 0, rs = (held & PadButton.RS) != 0;
            if (!ls && !rs) { _stick = PadButton.None; _comboDone = false; return; }
            if (ls && rs)
            {
                if (!_comboDone && _stick != PadButton.None && (fresh & (PadButton.LS | PadButton.RS)) != 0 && nowMs - _stickAt <= ComboMs)
                {
                    output.Add(PadCommand.OpenMenu);
                    _comboDone = true;
                }
                return;
            }
            PadButton one = ls ? PadButton.LS : PadButton.RS;
            if ((fresh & one) != 0) { _stick = one; _stickAt = nowMs; }
        }

        // A Y/N question: the direction held long enough, once per press.
        void Hold(PadButton button, PadCommand answer, PadButton held, long nowMs, List<PadCommand> output)
        {
            if ((held & button) == 0 || (_blocked & button) != 0) return;
            int i = Array.IndexOf(Buttons, button);
            if (_answered[i] || !_heldLong[i] || nowMs - _downAt[i] < HoldAnswerMs) return;
            _answered[i] = true;
            output.Add(answer);
        }
    }
}
