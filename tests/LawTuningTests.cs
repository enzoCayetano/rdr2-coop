using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using RDR2Coop.Net;

static class LawTuningTests
{
    public static void Run(Action<bool, string> check)
    {
        string root = Path.Combine(Path.GetTempPath(), "lawtuning-" + Guid.NewGuid().ToString("N"));
        string src = Path.Combine(root, "crime_law");
        string metas = Path.Combine(src, "law_rebalance");
        string outDir = Path.Combine(root, "rdr2coop_law");
        try
        {
            Directory.CreateDirectory(metas);
            File.WriteAllText(Path.Combine(metas, "crimeinformation.meta"), CrimeSample, Encoding.UTF8);
            File.WriteAllText(Path.Combine(metas, "witnessinformation.meta"), WitnessSample(), Encoding.UTF8);
            File.WriteAllText(Path.Combine(src, "install.xml"), InstallSample, Encoding.UTF8);
            byte[] crimeBefore = File.ReadAllBytes(Path.Combine(metas, "crimeinformation.meta"));
            byte[] witnessBefore = File.ReadAllBytes(Path.Combine(metas, "witnessinformation.meta"));
            byte[] installBefore = File.ReadAllBytes(Path.Combine(src, "install.xml"));

            check(LawTuning.Apply(src, outDir) == 2, "only the two changed files are written");
            check(string.Join(",", Directory.GetFiles(outDir, "*.meta").Select(f => Path.GetFileName(f)).OrderBy(n => n)) == "crimeinformation.meta,witnessinformation.meta",
                  "exactly crimeinformation.meta and witnessinformation.meta");
            check(File.Exists(Path.Combine(outDir, "install.xml")), "an install.xml goes with them");

            check(Value(outDir, "crimeinformation.meta", "//CrimeInformation[Severity='Low']/MinTimeBeforeNotifyLawEnforcement") == "4.000000",
                  "low crimes wait 4 s before the law hears");
            check(Count(outDir, "crimeinformation.meta", "//CrimeInformation[Severity='High']/MinTimeBeforeNotifyLawEnforcement[@value='2.000000']") == 2,
                  "high crimes wait 2 s, SP and MP both");
            check(Count(outDir, "crimeinformation.meta", "//CrimeInformation[Severity='Low']/MinTimeBeforeNotifyLawEnforcement[@value='4.000000']") == 1,
                  "one row per crime block still edits only that block");

            check(Count(outDir, "witnessinformation.meta", "//Investigation") == 33, "every witness investigation distance is edited");
            check(AllValue(outDir, "witnessinformation.meta", "//Investigation") == "60.000000", "every witness investigation distance is 60");
            check(CallOutKnownOf(outDir, "OnFoot") == "0.550000", "a known witness calls out more than an unknown one (0.40 + 0.15)");
            check(CallOutKnownOf(outDir, "OnMount") == "0.450000", "on a mount (0.30 + 0.15)");
            check(CallOutKnownOf(outDir, "InVehicle") == "0.800000", "in a vehicle, capped at 0.8");

            var install = X(outDir, "install.xml");
            var pairs = install.SelectNodes("//FileReplacement");
            check(pairs.Count == 2, "the output lists only the two files we write");
            check(install.SelectSingleNode("//FileReplacement[FilePath='law_rebalance/crimeinformation.meta']") == null,
                  "the output's FilePath is its own root, not the other mod's folder");
            check(install.SelectSingleNode("//FileReplacement[FilePath='crimeinformation.meta']/GamePath")?.InnerText == "update:/common/data/ai/crimeinformation.meta"
                  && install.SelectSingleNode("//FileReplacement[FilePath='witnessinformation.meta']/GamePath")?.InnerText == "common:/data/ai/witnessinformation.meta",
                  "the game paths are copied from the installed mod");

            byte[] crime1 = File.ReadAllBytes(Path.Combine(outDir, "crimeinformation.meta"));
            byte[] witness1 = File.ReadAllBytes(Path.Combine(outDir, "witnessinformation.meta"));
            byte[] install1 = File.ReadAllBytes(Path.Combine(outDir, "install.xml"));
            check(LawTuning.Apply(src, outDir) == 2, "a second run writes the same two files");
            check(crime1.SequenceEqual(File.ReadAllBytes(Path.Combine(outDir, "crimeinformation.meta")))
                  && witness1.SequenceEqual(File.ReadAllBytes(Path.Combine(outDir, "witnessinformation.meta")))
                  && install1.SequenceEqual(File.ReadAllBytes(Path.Combine(outDir, "install.xml"))),
                  "running Apply twice gives identical bytes");

            check(crimeBefore.SequenceEqual(File.ReadAllBytes(Path.Combine(metas, "crimeinformation.meta")))
                  && witnessBefore.SequenceEqual(File.ReadAllBytes(Path.Combine(metas, "witnessinformation.meta")))
                  && installBefore.SequenceEqual(File.ReadAllBytes(Path.Combine(src, "install.xml"))),
                  "the installed mod's files are not touched");

            string noInstall = Path.Combine(root, "noinstall");
            Directory.CreateDirectory(noInstall);
            check(Throws(() => LawTuning.Apply(noInstall, Path.Combine(root, "never"))), "a missing install.xml is a readable error");
            string missing = Path.Combine(root, "crimesrc");
            Directory.CreateDirectory(missing);
            File.Copy(Path.Combine(src, "install.xml"), Path.Combine(missing, "install.xml"));
            check(Throws(() => LawTuning.Apply(missing, Path.Combine(root, "never"))), "a missing source .meta is a readable error");

            ModsXml(check, Path.Combine(root, "mods.xml"));
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    static void ModsXml(Action<bool, string> check, string path)
    {
        string other = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<ModsManager>\n  <Mods>\n" +
            "    <Mod folder=\"crime_law\"><Name>Crime and Law Rebalance</Name><Enabled>true</Enabled><Overwrite>false</Overwrite><DisabledGroups /></Mod>\n" +
            "    <Mod folder=\"other\"><Name>Other</Name><Enabled>true</Enabled><Overwrite>false</Overwrite><DisabledGroups /></Mod>\n" +
            "  </Mods>\n  <LoadOrder>\n    <Mod>crime_law</Mod>\n    <Mod>other</Mod>\n  </LoadOrder>\n</ModsManager>\n";
        File.WriteAllText(path, other, new UTF8Encoding(false));

        LawTuning.RegisterInModsXml(path);
        LawTuning.RegisterInModsXml(path);

        var doc = new XmlDocument();
        doc.Load(path);
        var mods = doc.SelectNodes("//Mods/Mod");
        var order = doc.SelectNodes("//LoadOrder/Mod");
        check(mods.Count == 3 && mods.Cast<XmlElement>().Count(m => m.GetAttribute("folder") == "rdr2coop_law") == 1,
              "one rdr2coop_law entry in Mods after two registrations");
        check(order.Count == 3 && order.Cast<XmlElement>().Count(m => m.InnerText == "rdr2coop_law") == 1,
              "one rdr2coop_law entry in LoadOrder after two registrations");
        int crimeAt = IndexOf(order, "crime_law"), oursAt = IndexOf(order, "rdr2coop_law");
        check(crimeAt >= 0 && oursAt == crimeAt + 1, "rdr2coop_law loads right after crime_law");
        check(IndexOf(order, "other") >= 0 && mods.Cast<XmlElement>().Any(m => m.GetAttribute("folder") == "other"),
              "every other entry is left alone");
        var mine = doc.SelectSingleNode("//Mods/Mod[@folder='rdr2coop_law']");
        check(mine.SelectSingleNode("Enabled").InnerText == "true", "the new mod is enabled");
        check(File.Exists(path + ".bak"), "the old mods.xml is backed up once");

        LawTuning.UnregisterFromModsXml(path);
        doc = new XmlDocument();
        doc.Load(path);
        check(doc.SelectSingleNode("//Mods/Mod[@folder='rdr2coop_law']") == null, "uninstall removes the Mods entry");
        check(doc.SelectNodes("//LoadOrder/Mod").Cast<XmlElement>().All(m => m.InnerText != "rdr2coop_law"),
              "uninstall removes the LoadOrder entry");
        check(doc.SelectNodes("//Mods/Mod").Count == 2 && doc.SelectNodes("//LoadOrder/Mod").Count == 2,
              "uninstall leaves the other entries");
    }

    static int IndexOf(XmlNodeList nodes, string text)
    {
        for (int i = 0; i < nodes.Count; i++)
            if (nodes[i].InnerText == text) return i;
        return -1;
    }

    static bool Throws(Action action)
    {
        try { action(); return false; }
        catch (InvalidOperationException e) { return !string.IsNullOrEmpty(e.Message); }
    }

    static XmlDocument X(string dir, string file)
    {
        var doc = new XmlDocument();
        doc.Load(Path.Combine(dir, file));
        return doc;
    }

    static string Value(string dir, string file, string xpath)
    {
        var node = X(dir, file).SelectSingleNode(xpath);
        return node == null ? null : node.Attributes["value"].Value;
    }

    static int Count(string dir, string file, string xpath) { return X(dir, file).SelectNodes(xpath).Count; }

    static string AllValue(string dir, string file, string xpath)
    {
        var values = X(dir, file).SelectNodes(xpath).Cast<XmlElement>().Select(e => e.GetAttribute("value")).Distinct().ToList();
        return values.Count == 1 ? values[0] : string.Join(",", values);
    }

    static string CallOutKnownOf(string dir, string mount)
    {
        return Value(dir, "witnessinformation.meta", "//DataSet/" + mount + "/Chances/CallOutKnown");
    }

    static string WitnessSample()
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<CWitnessInformations>\n  <Personalities>\n");
        for (int i = 0; i < 11; i++)
        {
            sb.Append("    <Item key=\"P").Append(i).Append("\">\n      <DataSet>\n");
            AppendMount(sb, "OnFoot", "0.400000");
            AppendMount(sb, "OnMount", "0.300000");
            AppendMount(sb, "InVehicle", "0.700000");
            sb.Append("      </DataSet>\n    </Item>\n");
        }
        sb.Append("  </Personalities>\n</CWitnessInformations>\n");
        return sb.ToString();
    }

    static void AppendMount(StringBuilder sb, string mount, string callOut)
    {
        sb.Append("        <").Append(mount).Append(">\n")
          .Append("          <Distances>\n            <Investigation value=\"45.000000\" />\n          </Distances>\n")
          .Append("          <Chances>\n            <CallOut value=\"").Append(callOut).Append("\" />\n")
          .Append("            <CallOutKnown value=\"").Append(callOut).Append("\" />\n          </Chances>\n")
          .Append("        </").Append(mount).Append(">\n");
    }

    // The same Crime twice, as the real file repeats SP and MP blocks.
    const string CrimeSample = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<CCrimeInformations>
  <CrimeInformations>
    <Item key=""CRIME_ASSAULT"">
      <IgnoreBasedOnHistory>
        <Item><Crime>CRIME_ASSAULT</Crime></Item>
        <Item><Crime>CRIME_ASSAULT</Crime></Item>
      </IgnoreBasedOnHistory>
      <Variations>
        <Item>
          <FilterFlags>SP</FilterFlags>
          <CrimeInformation>
            <MinTimeBeforeNotifyLawEnforcement value=""1.000000"" />
            <Severity>High</Severity>
          </CrimeInformation>
        </Item>
        <Item>
          <FilterFlags>MP</FilterFlags>
          <CrimeInformation>
            <MinTimeBeforeNotifyLawEnforcement value=""1.000000"" />
            <Severity>High</Severity>
          </CrimeInformation>
        </Item>
        <Item>
          <FilterFlags>SP</FilterFlags>
          <CrimeInformation>
            <MinTimeBeforeNotifyLawEnforcement value=""1.000000"" />
            <Severity>Low</Severity>
          </CrimeInformation>
        </Item>
      </Variations>
    </Item>
  </CrimeInformations>
</CCrimeInformations>
";

    const string InstallSample = @"<EasyInstall>
  <Name>Crime and Law Rebalance</Name>
  <Resources>
    <Resource>
      <FileReplacement>
        <GamePath>update:/common/data/ai/crimeinformation.meta</GamePath>
        <FilePath>law_rebalance/crimeinformation.meta</FilePath>
      </FileReplacement>
      <FileReplacement>
        <GamePath>common:/data/ai/witnessinformation.meta</GamePath>
        <FilePath>law_rebalance/witnessinformation.meta</FilePath>
      </FileReplacement>
      <FileReplacement>
        <GamePath>common:/data/ai/combatbehaviour.meta</GamePath>
        <FilePath>law_rebalance/combatbehaviour.meta</FilePath>
      </FileReplacement>
    </Resource>
  </Resources>
</EasyInstall>
";
}
