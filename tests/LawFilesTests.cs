using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using RDR2Coop.Net;

static class LawFilesTests
{
    public static void Run(Action<bool, string> check)
    {
        var a = new List<KeyValuePair<string, byte[]>> { new KeyValuePair<string, byte[]>("B/x.meta", new byte[] { 1, 2 }) };
        var b = new List<KeyValuePair<string, byte[]>> { new KeyValuePair<string, byte[]>("b/X.meta", new byte[] { 1, 2 }) };
        var changed = new List<KeyValuePair<string, byte[]>> { new KeyValuePair<string, byte[]>("B/x.meta", new byte[] { 1, 3 }) };
        check(LawFiles.Tag(a) == LawFiles.Tag(b), "same law files in another order and case give the same tag");
        check(LawFiles.Tag(a) != LawFiles.Tag(changed), "one changed byte changes the tag");
        check(LawFiles.None == "law:none" && LawFiles.Tag(new List<KeyValuePair<string, byte[]>>()) == LawFiles.None, "no law files give law:none");
        string tag = LawFiles.Tag(a);
        check(LawFiles.TagIn("0.10.0-beta.3 net9 " + tag) == tag && LawFiles.TagIn("0.10.0-beta.3 net9") == null, "the tag is found in the build string");
        check(LawFiles.TagIn(null) == null, "no build string has no tag");
        check(!LawFiles.Differs(tag, null) && !LawFiles.Differs(tag, "law:none") && !LawFiles.Differs(tag, tag) && LawFiles.Differs(tag, "law:00000000"), "only two real, different tags warn");
        var known = new List<KeyValuePair<string, byte[]>> { new KeyValuePair<string, byte[]>("a/x.meta", new byte[] { 0x01, 0x02 }) };
        check(LawFiles.Tag(known) == "law:799DA2E9", "a fixed input gives the known tag, so two PCs agree");

        ReadTests(check);
        LawProblemTests(check);
    }

    static string Temp(string name)
    {
        string d = Path.Combine(Path.GetTempPath(), "lawfiles-" + name + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(d);
        return d;
    }

    static void Put(string dir, string rel, string text)
    {
        string p = Path.Combine(dir, rel.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(p));
        File.WriteAllText(p, text);
    }

    // <Mod folder="X"><Enabled>true</Enabled></Mod>, enabled only when mods.xml says so.
    static void ReadTests(Action<bool, string> check)
    {
        string lml = Temp("read");
        try
        {
            Put(lml, "mods.xml", "<ModsManager><Mods>" +
                "<Mod folder=\"crime_law\"><Name>Crime</Name><Enabled>true</Enabled></Mod>" +
                "<Mod folder=\"rdr2coop_law\"><Name>Ours</Name><Enabled> true </Enabled></Mod>" +
                "</Mods></ModsManager>");
            Put(lml, "crime_law/install.xml", "crime");
            Put(lml, "crime_law/law_rebalance/a.meta", "A");
            Put(lml, "rdr2coop_law/install.xml", "ours");
            Put(lml, "rdr2coop_law/b.meta", "B");

            var files = LawFiles.Read(lml);
            check(string.Join(",", files.Select(f => f.Key)) == "crime_law/install.xml,crime_law/law_rebalance/a.meta,rdr2coop_law/b.meta,rdr2coop_law/install.xml",
                  "Read hashes both enabled folders, '/'-separated keys sorted: " + string.Join(",", files.Select(f => f.Key)));
            check(files.Count == 4 && files[0].Value.SequenceEqual(System.Text.Encoding.UTF8.GetBytes("crime")),
                  "Read keeps the file bytes");

            Put(lml, "mods.xml", "<ModsManager><Mods>" +
                "<Mod folder=\"crime_law\"><Enabled>false</Enabled></Mod>" +
                "<Mod folder=\"rdr2coop_law\"><Enabled>true</Enabled></Mod>" +
                "</Mods></ModsManager>");
            check(string.Join(",", LawFiles.Read(lml).Select(f => f.Key)) == "rdr2coop_law/b.meta,rdr2coop_law/install.xml",
                  "a disabled mod is not hashed");

            Put(lml, "mods.xml", "<ModsManager><Mods>" +
                "<Mod folder=\"crime_law\"><Enabled>true</Enabled></Mod>" +
                "</Mods></ModsManager>");
            Directory.Delete(Path.Combine(lml, "crime_law"), true);
            check(LawFiles.Read(lml).Count == 0, "an enabled folder that is missing reads empty");

            Put(lml, "mods.xml", "<ModsManager><Mods><Mod folder=\"crime_law\"><Enabled>true</Enabled>");
            check(LawFiles.Read(lml).Count == 0, "a mods.xml entry with no </Mod> is not read");

            Put(lml, "mods.xml", "not xml at all");
            check(LawFiles.Read(lml).Count == 0, "junk mods.xml reads empty");

            File.Delete(Path.Combine(lml, "mods.xml"));
            check(LawFiles.Read(lml).Count == 0, "no mods.xml reads empty");

            string file = lml + ".file";
            File.WriteAllText(file, "not a folder");
            try { check(LawFiles.Read(file).Count == 0, "an lml path that is a regular file reads empty"); }
            finally { File.Delete(file); }
        }
        finally { Directory.Delete(lml, true); }

        ReadWalkTests(check);
    }

    static bool TryJunction(string link, string target)
    {
        try
        {
            var psi = new ProcessStartInfo("cmd.exe", "/c mklink /J \"" + link + "\" \"" + target + "\"")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            using (var p = Process.Start(psi))
            {
                var stdout = p.StandardOutput.ReadToEndAsync();   // both streams drained while it runs: a hung mklink cannot block us
                var stderr = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(10000)) return false;
                stdout.Wait();
                stderr.Wait();
                return p.ExitCode == 0 && Directory.Exists(link);
            }
        }
        catch { return false; }
    }

    // Reaches Add: two enabled mod folders with one file each, plus a junction back into crime_law when mklink allows it.
    static void ReadWalkTests(Action<bool, string> check)
    {
        string lml = Temp("walk");
        string loop = Path.Combine(lml, "crime_law", "loop");
        try
        {
            Put(lml, "mods.xml", "<ModsManager><Mods>" +
                "<Mod folder=\"crime_law\"><Enabled>true</Enabled></Mod>" +
                "<Mod folder=\"rdr2coop_law\"><Enabled>true</Enabled></Mod>" +
                "</Mods></ModsManager>");
            Put(lml, "crime_law/a.meta", "A");
            Put(lml, "rdr2coop_law/b.meta", "B");

            var keys = LawFiles.Read(lml).Select(f => f.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();
            check(keys.Count == 2 && keys[0] == "crime_law/a.meta" && keys[1] == "rdr2coop_law/b.meta",
                  "Read walks both mod folders: " + string.Join(",", keys));

            if (TryJunction(loop, Path.Combine(lml, "crime_law")))
            {
                var looped = LawFiles.Read(lml);
                check(looped.Count == 2 && looped.Any(f => f.Key == "crime_law/a.meta") && looped.Any(f => f.Key == "rdr2coop_law/b.meta"),
                      "a junction loop is skipped; both files still read: " + string.Join(",", looped.Select(f => f.Key)));
            }
            else Console.WriteLine("  skip  law files junction loop: mklink /J unavailable");
        }
        finally
        {
            if (Directory.Exists(loop))
                try { Directory.Delete(loop); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            Directory.Delete(lml, true);
        }
    }

    static string TempGameWithVfs()
    {
        string game = Temp("game");
        File.WriteAllText(Path.Combine(game, "vfs.asi"), "");
        return game;
    }

    static void AddCrimeLaw(string game)
    {
        Put(game, "lml/crime_law/install.xml", "<Mod/>");
        Put(game, "lml/rdr2coop_law/install.xml", "<Mod/>");
    }

    static void LawProblemTests(Action<bool, string> check)
    {
        const string off = "Co-op: law overhaul off. It needs Lenny's Mod Loader and Crime and Law Rebalance; see INSTALL-GUIDE.md, then run RDR2CoopSetup.exe again.";
        string game = TempGameWithVfs();
        try
        {
            check(InstallCheck.LawProblem(game) == off, "no crime_law: the notice says the law overhaul is off");
            AddCrimeLaw(game);
            check(InstallCheck.LawProblem(game) == null, "both mods present: no notice");

            File.Delete(Path.Combine(game, "lml", "rdr2coop_law", "install.xml"));
            check(InstallCheck.LawProblem(game) == off, "our tuning missing: the notice still shows");

            File.Delete(Path.Combine(game, "vfs.asi"));
            AddCrimeLaw(game);
            check(InstallCheck.LawProblem(game) == off, "no Lenny's Mod Loader: the notice shows");
            check(InstallCheck.LawProblem(null) == off, "no game folder known: the notice still shows");
        }
        finally { Directory.Delete(game, true); }
    }
}
