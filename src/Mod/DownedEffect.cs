// The picture fading while we're down (strength: src/Net/DownedPanel.cs): one of the game's screen effects held for
// as long as we're down, stronger as the bleed-out nears. Only this effect is stopped, so a colour effect another
// part of the game started is left alone.
using RDR2.Native;

namespace RDR2Coop.Mod
{
    sealed class DownedEffect
    {
        const string Effect = "MP_Downed";
        bool _on;
        float _strength;
        long _checked;

        public void Tick(bool show, float strength, long now)
        {
            if (!show) { Stop(); return; }
            if (now - _checked < 250) return;
            _checked = now;
            if (!_on || !GRAPHICS.ANIMPOSTFX_IS_RUNNING(Effect))
            {
                // Started, or something stopped it (BringBack stops every effect): start it again.
                if (!_on) CoopScript.Log("down: the picture fades as we bleed out (" + Effect + ")");
                _on = true;
                _strength = strength;
                GRAPHICS.ANIMPOSTFX_PLAY(Effect);
                GRAPHICS._ANIMPOSTFX_SET_STRENGTH(Effect, strength);
            }
            else if (strength != _strength)
            {
                _strength = strength;
                GRAPHICS._ANIMPOSTFX_SET_STRENGTH(Effect, strength);
            }
        }

        /// <summary>Back to a normal picture. Safe to call any time.</summary>
        public void Stop()
        {
            if (!_on) return;
            _on = false;
            _strength = 0f;
            _checked = 0;
            GRAPHICS.ANIMPOSTFX_STOP(Effect);
            CoopScript.Log("down: the picture is back to normal");
        }
    }
}
