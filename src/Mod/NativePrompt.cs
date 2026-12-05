// The game's own button prompts (bottom right), for a pad: a hold shows the button and a filling ring.
using System;
using System.Collections.Generic;
using RDR2;
using RDR2.Native;

namespace RDR2Coop.Mod
{
    sealed class NativePrompt
    {
        // UIPROMPT_*: named in the API already, but the text is passed as a string that must outlive the frame.
        const ulong RegisterBegin = 0x04F97DE45A519419, SetControlAction = 0xB5352B7494A08258,
            SetText = 0x5DD02A8318420DD7, SetHoldMode = 0x94073D5CA3F16B7B, RegisterEnd = 0xF7AA2696A22AD8B9,
            SetEnabled = 0x8A0FB4D03A630D21, SetVisible = 0x71215ACCFDE075EE, HoldCompleted = 0xE0F65F0640EF0617,
            Delete = 0x00EDE88D4D13CF59;

        static readonly HashSet<int> All = new HashSet<int>();

        /// <summary>The game refused a prompt, or a call threw: the callers keep their text hints.</summary>
        public static bool Broken { get; private set; }

        readonly uint _control;
        readonly int _holdMs;
        int _prompt;
        string _text;

        public NativePrompt(uint control, int holdMs) { _control = control; _holdMs = holdMs; }

        /// <summary>Show it this frame; true once per completed hold.</summary>
        public bool Show(string text)
        {
            if (Broken) return false;
            try
            {
                if (_prompt == 0)
                {
                    int p = Function.Call<int>(RegisterBegin);
                    if (p == 0) { Broken = true; CoopScript.Log("prompts: the game refused one; text hints stay"); return false; }
                    Function.Call(SetControlAction, p, _control);
                    Function.Call(SetHoldMode, p, _holdMs);
                    Function.Call(SetText, p, new InputArgument(Ui.GameString(text)));
                    Function.Call(RegisterEnd, p);
                    All.Add(p);
                    _prompt = p;
                    _text = text;
                }
                else if (text != _text)
                {
                    Function.Call(SetText, _prompt, new InputArgument(Ui.GameString(text)));
                    _text = text;
                }
                Function.Call(SetEnabled, _prompt, true);
                Function.Call(SetVisible, _prompt, true);
                if (!Function.Call<bool>(HoldCompleted, _prompt)) return false;
                // A completed hold stays completed: register a fresh prompt for the next press.
                Remove();
                return true;
            }
            catch (Exception e)
            {
                Broken = true;
                CoopScript.Log("prompts: " + e.GetType().Name + "; text hints stay");
                return false;
            }
        }

        /// <summary>Off screen, still registered (cheap to call every frame).</summary>
        public void Hide()
        {
            if (_prompt == 0) return;
            Function.Call(SetEnabled, _prompt, false);
            Function.Call(SetVisible, _prompt, false);
        }

        public static void DeleteAll()
        {
            foreach (int p in All)
                try { Function.Call(Delete, p); } catch { }
            All.Clear();
        }

        void Remove()
        {
            if (_prompt == 0) return;
            try { Function.Call(Delete, _prompt); } catch { }
            All.Remove(_prompt);
            _prompt = 0;
            _text = null;
        }
    }
}
