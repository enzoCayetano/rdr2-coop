// Controller buttons for the co-op menu, its lists and the Y/N questions: PadMap decides what a press means,
// this reads the pad and hands the commands to the keyboard handler the mod already has.
using System;
using RDR2;
using RDR2.Native;
using RDR2Coop.Net;
using Keys = System.Windows.Forms.Keys;

namespace RDR2Coop.Mod
{
    sealed class PadInput
    {
        public static bool Enabled = true;   // [Convenience] Controller
        public static bool InUse { get; private set; }   // set once per tick: the pad is the hand on the controls
        public static string MenuCombo { get; private set; } = PadMap.DefaultMenuName;   // the selected combo, for the hints

        PadMap _map = new PadMap();

        /// <summary>[Convenience] ControllerMenu: the buttons held together to open the menu.</summary>
        public void SetMenuCombo(string iniText)
        {
            PadButton combo = PadMap.ParseCombo(iniText, out bool ok);
            MenuCombo = PadMap.ComboLabel(iniText, out _);
            _map = new PadMap(combo);
            if (!ok) CoopScript.Log($"controller: menu combo '{iniText}' not understood, using {MenuCombo}");
        }

        /// <summary>Once a tick. key: the key this press would have been; openMenu: the menu's own toggle.</summary>
        public void Tick(PadContext context, long nowMs, Action<Keys> key, Action openMenu)
        {
            InUse = Enabled && !PAD.IS_USING_KEYBOARD_AND_MOUSE(0);
            if (!InUse) { _map.Step(PadButton.None, context, nowMs); return; }   // a pad put down mid-press never fires later
            PadButton held = Held();
            // The menu's combo is ours from its first button: Y is Enter (mount) and RB is cover, so the game must
            // not act on either while the hold is forming.
            if (context == PadContext.Play || context == PadContext.Question) QuietCombo(held);
            // The D-pad moves our menu, it doesn't whistle for the horse underneath.
            if (context == PadContext.Menu) { Quiet(eInputType.Whistle); Quiet(eInputType.WhistleHorseback); }
            foreach (PadCommand command in _map.Step(held, context, nowMs))
            {
                switch (command)
                {
                    case PadCommand.OpenMenu: openMenu(); break;
                    case PadCommand.Up: key(Keys.Up); break;
                    case PadCommand.Down: key(Keys.Down); break;
                    case PadCommand.Left: key(Keys.Left); break;
                    case PadCommand.Right: key(Keys.Right); break;
                    case PadCommand.Accept: key(Keys.Enter); break;
                    case PadCommand.Back: key(Keys.Escape); break;
                    case PadCommand.TabLeft: key(Keys.Q); break;
                    case PadCommand.TabRight: key(Keys.E); break;
                    case PadCommand.Search: key(Keys.F); break;
                    case PadCommand.Refresh: key(Keys.R); break;
                    case PadCommand.Yes: key(Keys.Y); break;
                    case PadCommand.No: key(Keys.N); break;
                }
            }
        }

        /// <summary>What the hints say: the pad's button name when a pad is in use, the key otherwise.</summary>
        public static string Label(string keyboard, string pad) => InUse ? pad : keyboard;

        // What the game does with a button. A custom combo button is added here once its game action is known.
        // RB is left out on purpose: stopping cover on the way to RB+Y also stopped it on its own.
        static readonly (PadButton Button, eInputType Game)[] GameOf =
        {
            (PadButton.A, eInputType.Enter), (PadButton.Y, eInputType.Enter),
        };

        // Every game action of a menu-combo button is quiet while any of them is held (no mounting from Y on the
        // way to RB+Y).
        void QuietCombo(PadButton held)
        {
            if ((held & _map.Menu) == 0) return;
            foreach (var (button, game) in GameOf)
                if ((button & _map.Menu) != 0) Quiet(game);
        }

        static PadButton Held()
        {
            PadButton b = PadButton.None;
            if (Down(eInputType.FrontendUp)) b |= PadButton.Up;
            if (Down(eInputType.FrontendDown)) b |= PadButton.Down;
            if (Down(eInputType.FrontendLeft)) b |= PadButton.Left;
            if (Down(eInputType.FrontendRight)) b |= PadButton.Right;
            if (Down(eInputType.FrontendAccept)) b |= PadButton.A;
            if (Down(eInputType.FrontendCancel)) b |= PadButton.B;
            if (Down(eInputType.FrontendX)) b |= PadButton.X;
            if (Down(eInputType.FrontendY)) b |= PadButton.Y;
            if (Down(eInputType.FrontendLB)) b |= PadButton.LB;
            if (Down(eInputType.FrontendRB)) b |= PadButton.RB;
            if (Down(eInputType.FrontendLS)) b |= PadButton.LS;
            if (Down(eInputType.FrontendRS)) b |= PadButton.RS;
            return b;
        }

        // As the mod reads the game's own buttons: pressing a player's control still works while we're minding the pad.
        // Both readings, because a block applied after this frame's read leaves one of them saying "let go".
        public static bool Down(eInputType input) => PAD.IS_DISABLED_CONTROL_PRESSED(0, (uint)input) || PAD.IS_CONTROL_PRESSED(0, (uint)input);

        // A disabled control still reports its button to us, so this only stops the game acting on it.
        public static void Quiet(eInputType input) => PAD.DISABLE_CONTROL_ACTION(0, (uint)input, false);

        /// <summary>Genuine stick or keyboard movement, not the buttons a prompt holds.</summary>
        public static bool Moving() => Down(eInputType.MoveUpOnly) || Down(eInputType.MoveDownOnly)
                                    || Down(eInputType.MoveLeftOnly) || Down(eInputType.MoveRightOnly);
    }
}
