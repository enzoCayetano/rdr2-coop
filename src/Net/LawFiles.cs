// A tag over the law-mod files both players run (switch [Gameplay] Law): the same
// files in any order or case give the same tag, so a partner running another set
// can be warned. Pure .NET; the game side appends the tag to ServerLink.Build.
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace RDR2Coop.Net
{
    public static class LawFiles
    {
        public const string None = "law:none";

        static readonly string[] Folders = { "crime_law", "rdr2coop_law" };
        static readonly Regex EnabledTrue = new Regex(@"<\s*Enabled\s*>\s*true\s*<\s*/\s*Enabled\s*>", RegexOptions.IgnoreCase);

        // The files of the law mods mods.xml has enabled, under '<folder>/<path>' keys, sorted.
        // Read as text: the game side has no System.Xml.
        public static List<KeyValuePair<string, byte[]>> Read(string lmlDir)
        {
            var files = new List<KeyValuePair<string, byte[]>>();
            if (lmlDir == null) return files;
            string modsXml;
            try { modsXml = File.Exists(Path.Combine(lmlDir, "mods.xml")) ? File.ReadAllText(Path.Combine(lmlDir, "mods.xml")) : null; }
            catch (IOException) { modsXml = null; }
            catch (UnauthorizedAccessException) { modsXml = null; }
            if (modsXml == null) return files;

            foreach (var folder in Folders)
            {
                if (!Enabled(modsXml, folder)) continue;
                string dir = Path.Combine(lmlDir, folder);
                if (Directory.Exists(dir)) Add(files, dir, folder, 0);
            }
            files.Sort((x, y) => string.CompareOrdinal(x.Key, y.Key));
            return files;
        }

        static bool Enabled(string modsXml, string folder)
        {
            int at = modsXml.IndexOf("<Mod folder=\"" + folder + "\"", StringComparison.OrdinalIgnoreCase);
            if (at < 0) return false;
            int end = modsXml.IndexOf("</Mod>", at, StringComparison.OrdinalIgnoreCase);
            return end >= 0 && EnabledTrue.IsMatch(modsXml.Substring(at, end - at));
        }

        static void Add(List<KeyValuePair<string, byte[]>> files, string dir, string key, int depth)
        {
            if (depth > 8) return;   // a deep tree (or a junction loop on older systems) must not stall the start

            string[] subs = null;
            try { subs = Directory.GetDirectories(dir); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            if (subs != null)
                foreach (string sub in subs)
                {
                    bool reparse;
                    try { reparse = (File.GetAttributes(sub) & FileAttributes.ReparsePoint) != 0; }
                    catch (IOException) { continue; }
                    catch (UnauthorizedAccessException) { continue; }
                    if (!reparse) Add(files, sub, key + "/" + Path.GetFileName(sub), depth + 1);   // junctions/symlinks: one visit only
                }

            string[] names = null;
            try { names = Directory.GetFiles(dir); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            if (names == null) return;
            foreach (string file in names)
                try { files.Add(new KeyValuePair<string, byte[]>(key + "/" + Path.GetFileName(file), File.ReadAllBytes(file))); }
                catch (IOException) { }   // a half-written or locked file: leave it out rather than fail the start
                catch (UnauthorizedAccessException) { }
        }

        public static string Tag(IEnumerable<KeyValuePair<string, byte[]>> files)
        {
            var sorted = new List<KeyValuePair<string, byte[]>>();
            if (files != null)
                foreach (var f in files)
                    sorted.Add(new KeyValuePair<string, byte[]>(f.Key.ToLowerInvariant(), f.Value ?? new byte[0]));
            if (sorted.Count == 0) return None;

            sorted.Sort((x, y) => string.CompareOrdinal(x.Key, y.Key));

            var bytes = new List<byte>();
            foreach (var f in sorted)
            {
                byte[] path = Encoding.UTF8.GetBytes(f.Key);
                bytes.AddRange(BitConverter.GetBytes(path.Length));
                bytes.AddRange(path);
                bytes.AddRange(BitConverter.GetBytes(f.Value.Length));
                bytes.AddRange(f.Value);
            }

            byte[] hash;
            using (var sha = SHA256.Create()) hash = sha.ComputeHash(bytes.ToArray());
            var hex = new StringBuilder(4);
            for (int i = 0; i < 2; i++) hex.Append(hash[i].ToString("X2"));
            return "law:" + hex;
        }

        // The first space-separated token of the roster build string that is a tag.
        public static string TagIn(string build)
        {
            if (build == null) return null;
            foreach (var token in build.Split(' '))
                if (token.StartsWith("law:", StringComparison.Ordinal)) return token;
            return null;
        }

        // Warn only when both sides run law files and they are not the same set.
        public static bool Differs(string ours, string theirs)
        {
            if (ours == null || theirs == null || ours == None || theirs == None) return false;
            return ours != theirs;
        }
    }
}
