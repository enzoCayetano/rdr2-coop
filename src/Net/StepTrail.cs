// From BigCheeseThe3st/rdr2-coop 0.9.1-beta.7. The last steps the mod's tick went through, always kept (a reference
// per step), so a crash that leaves no stack of ours (SEHException in the loader's native call) can still say where
// the tick was. Pure: the game side is Mod/CoopScript.cs (Trace and OnFirstChance).
namespace RDR2Coop.Net
{
    public sealed class StepTrail
    {
        readonly string[] _steps;
        int _next;   // total steps seen; the ring index is _next % length

        public StepTrail(int size) { _steps = new string[size]; }

        public void Add(string step) { _steps[_next % _steps.Length] = step; _next++; }

        /// <summary>Oldest to newest, the newest n (or fewer), "a > b > c"; repeats in a row shown once with xN.</summary>
        public string Last(int n)
        {
            int count = System.Math.Min(System.Math.Min(n, _steps.Length), _next);
            var sb = new System.Text.StringBuilder();
            string prev = null; int run = 0;
            for (int i = _next - count; i <= _next; i++)
            {
                string s = i < _next ? _steps[i % _steps.Length] : null;
                if (s == prev && s != null) { run++; continue; }
                if (prev != null) { if (sb.Length > 0) sb.Append(" > "); sb.Append(prev); if (run > 1) sb.Append(" x").Append(run); }
                prev = s; run = 1;
            }
            return sb.ToString();
        }
    }
}
