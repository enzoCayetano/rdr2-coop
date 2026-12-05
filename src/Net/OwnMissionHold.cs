// Moves to the host wait until a guest's own story mission has ended: a save in chapter 1 (one long mission)
// or mid-mission keeps running under the host's, and the guest was moved while it ran, so it failed them
// ("die when teleporting to them", 5 Dec). The mod ends it (CoopScript.OwnMissionWarning); this waits for that,
// and ClearMs longer in case the game starts it again (MissionProbe reads once a second). Pure.
namespace RDR2Coop.Net
{
    public sealed class OwnMissionHold
    {
        public const int ClearMs = 3000;
        long _clearAt = -1;
        bool _running;

        public bool Held => _running || _clearAt >= 0;

        /// <summary>Once a tick, with whether a story mission of ours runs.</summary>
        public void Update(bool running, long now)
        {
            if (running) { _running = true; _clearAt = -1; return; }
            if (_running) { _running = false; _clearAt = now; return; }   // it just stopped
            if (_clearAt >= 0 && now - _clearAt >= ClearMs) _clearAt = -1;
        }

        public void Reset() { _running = false; _clearAt = -1; }
    }
}
