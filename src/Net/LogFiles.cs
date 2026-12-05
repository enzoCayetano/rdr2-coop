// One log per game start, and a marker that says whether the last session stopped cleanly (tests: LogFilesTests).
// A crash leaves the marker behind, so the next start can say so and point at the previous log; a reload writes the
// marker again instead of moving the log, so a session split by F10 Insert keeps one log. Pure: the game side is
// Mod/CoopScript.cs. Only ever called for a script unload, never for a log write.
using System;
using System.IO;

namespace RDR2Coop.Net
{
    public static class LogFiles
    {
        public const string Mod = "RDR2Coop.log";
        public const string Prev = "RDR2Coop.prev.log";
        public const string Marker = "RDR2Coop.running";

        /// <summary>
        /// Game start: true when the last session left its marker (it stopped without a clean stop). Moves Mod to Prev
        /// (replacing an older Prev), then writes the marker. Never throws.
        /// </summary>
        public static bool BeginGameSession(string scriptsDir, DateTime now)
        {
            bool crashed = false;
            try { crashed = File.Exists(Path.Combine(scriptsDir, Marker)); } catch (Exception) { }
            try
            {
                string mod = Path.Combine(scriptsDir, Mod), prev = Path.Combine(scriptsDir, Prev);
                if (File.Exists(mod))
                {
                    // Replace, not delete-then-move: a failed move must not lose the last session's log.
                    if (File.Exists(prev)) File.Replace(mod, prev, null);
                    else File.Move(mod, prev);
                }
            }
            catch (Exception) { }   // a log we can't move: keep logging to it, just don't rotate
            Running(scriptsDir, now);
            return crashed;
        }

        /// <summary>A mod reload inside the same game: writes the marker again (the clean stop removed it). Never throws.</summary>
        public static void Running(string scriptsDir, DateTime now)
        {
            try { File.WriteAllText(Path.Combine(scriptsDir, Marker), now.ToString("o")); } catch (Exception) { }
        }

        /// <summary>A clean stop (reload or quit): deletes the marker. Never throws.</summary>
        public static void CleanStop(string scriptsDir)
        {
            try { File.Delete(Path.Combine(scriptsDir, Marker)); } catch (Exception) { }
        }

        /// <summary>
        /// Whether a log's tail looks like a crash: the game quits normally without raising the script's Aborted event,
        /// so the marker alone can't tell a quit from a crash. A crash leaves one of these just before it dies.
        /// </summary>
        public static bool CrashInTail(string tail)
        {
            if (string.IsNullOrEmpty(tail)) return false;
            return tail.Contains("native fault") || tail.Contains("Caught fatal unhandled exception");
        }

        /// <summary>The last maxBytes of a log, or "" when it can't be read. Never throws.</summary>
        public static string ReadTail(string path, int maxBytes)
        {
            try
            {
                using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long from = Math.Max(0, f.Length - maxBytes);
                    f.Seek(from, SeekOrigin.Begin);
                    var buf = new byte[f.Length - from];
                    int got = 0, n;
                    while (got < buf.Length && (n = f.Read(buf, got, buf.Length - got)) > 0) got += n;
                    return System.Text.Encoding.UTF8.GetString(buf, 0, got);
                }
            }
            catch (Exception) { return ""; }
        }
    }
}
