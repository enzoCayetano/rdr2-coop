// A partner's reload, on the other screen. Their state says the gun in the hand is being
// reloaded; the stand-in plays the reload once per reload, and never for longer than this
// even if their flag sticks (a gun put away mid-reload, a dropped packet). A gap in their
// packets is not a new reload: they were reloading before it and still are. Pure logic.
namespace RDR2Coop.Net
{
    public sealed class ReloadCue
    {
        public const int PlayMs = 2500;    // the longest a reload holds the stand-in...
        public const int BreakMs = 1000;   // ...and no packet for longer than this is a break, not a rising edge

        bool _playing, _was;
        long _startMs;
        long _lastMs = long.MinValue / 2;

        public bool Playing => _playing;

        // reloading: their flag on this state; ready: their gun is in the stand-in's hand; now: ms.
        // True on the one update that should start the animation.
        public bool Update(bool reloading, bool ready, long now)
        {
            if (now - _lastMs > BreakMs) { _was = false; _playing = false; }   // a reload first seen after a gap still plays
            _lastMs = now;
            if (!reloading) { _was = false; _playing = false; return false; }
            if (_playing)
            {
                if (now - _startMs < PlayMs) return false;
                _playing = false;
            }
            if (_was || !ready) return false;
            _was = true;
            _playing = true;
            _startMs = now;
            return true;
        }
    }
}
