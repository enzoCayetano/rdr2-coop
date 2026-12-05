// A tag over the law-mod files both players run (switch [Gameplay] Law): the same
// files in any order or case give the same tag, so a partner running another set
// can be warned. Pure .NET; the game side appends the tag to ServerLink.Build.
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace RDR2Coop.Net
{
    public static class LawFiles
    {
        public const string None = "law:none";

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
            var hex = new StringBuilder(8);
            for (int i = 0; i < 4; i++) hex.Append(hash[i].ToString("X2"));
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
