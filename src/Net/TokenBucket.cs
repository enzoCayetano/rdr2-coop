using System;

namespace RDR2Coop.Net
{
    /// <summary>How many packets a player may send: a rate per second with a burst, refilled from the clock so
    /// no thread is needed per player. A player over the limit has the excess dropped by the relay.</summary>
    public sealed class TokenBucket
    {
        readonly double _rate, _burst;
        double _tokens = -1, _at;

        public TokenBucket(double ratePerSecond, double burst)
        {
            _rate = ratePerSecond;
            _burst = burst;
        }

        public bool Take(double now)
        {
            if (_tokens < 0 || now < _at) { _tokens = _burst; _at = now; }   // first use, or a clock that went back
            _tokens = Math.Min(_burst, _tokens + (now - _at) * _rate);
            _at = now;
            if (_tokens < 1) return false;
            _tokens -= 1;
            return true;
        }
    }
}
