// The installed Crime and Law Rebalance's .meta files, tuned into a small LML mod of
// our own that loads after it, plus its mods.xml entry. Pure managed XML so the
// installer can run it; nothing here touches the game or the source mod.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace RDR2Coop.Net
{
    public static class LawTuning
    {
        const string MetaFolder = "law_rebalance";
        const string ModFolder = "rdr2coop_law";
        const string ModName = "Co-op Law Overhaul";
        const double RelativeStep = 0.15;
        const double RelativeCap = 0.8;

        // file, xpath, value. Each row is playtest-tuned; a '+' value is relative to
        // the sibling CallOut, so a known witness stays a fixed step above an unknown one.
        static readonly string[][] Rows =
        {
            // Low and Medium crimes (trespass, loitering) give the player four seconds
            // before the law is told, enough to walk away without a chase.
            new[] { "crimeinformation.meta", "//CrimeInformation[Severity='Low' or Severity='Medium']/MinTimeBeforeNotifyLawEnforcement", "4.000000" },
            // A High crime (murder, armed robbery) is reported in two seconds, not one:
            // fast, but still a head start.
            new[] { "crimeinformation.meta", "//CrimeInformation[Severity='High']/MinTimeBeforeNotifyLawEnforcement", "2.000000" },
            // Witnesses investigate from 60 m instead of 45, so a partner across the
            // street is seen without the whole town reacting.
            new[] { "witnessinformation.meta", "//Investigation", "60.000000" },
            // A witness who knows you calls out 0.15 more often, capped at 0.8 so a
            // known face is not a guaranteed alarm.
            new[] { "witnessinformation.meta", "//CallOutKnown", "+0.15" },
        };

        public static int Apply(string crimeLawDir, string outDir)
        {
            string root = FindRoot(crimeLawDir);
            string metaDir = Directory.Exists(Path.Combine(root, MetaFolder)) ? Path.Combine(root, MetaFolder) : root;
            foreach (var row in Rows)
                if (!File.Exists(Path.Combine(metaDir, row[0])))
                    throw new InvalidOperationException("Law overhaul: " + row[0] + " is missing from " + metaDir +
                        ". Install Crime and Law Rebalance from Nexus 569 first.");

            var install = Load(Path.Combine(root, "install.xml"));
            Directory.CreateDirectory(outDir);

            var written = new List<string>();
            foreach (var row in Rows)
                if (!written.Contains(row[0])) written.Add(row[0]);
            foreach (string file in written)
            {
                var doc = Load(Path.Combine(metaDir, file));
                foreach (var row in Rows)
                    if (row[0] == file) Tune(doc, row[1], row[2]);
                Save(doc, Path.Combine(outDir, file));
            }
            Save(OutputInstall(install, written), Path.Combine(outDir, "install.xml"));
            return written.Count;
        }

        static string FindRoot(string crimeLawDir)
        {
            if (!string.IsNullOrEmpty(crimeLawDir) && File.Exists(Path.Combine(crimeLawDir, "install.xml")))
                return crimeLawDir;
            // Task 3 hands us law_rebalance; accept either it or its parent.
            string parent = string.IsNullOrEmpty(crimeLawDir) ? null
                : Path.GetDirectoryName(crimeLawDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (!string.IsNullOrEmpty(parent) && File.Exists(Path.Combine(parent, "install.xml"))) return parent;
            throw new InvalidOperationException("Law overhaul: install.xml is missing from " + crimeLawDir +
                ". Install Crime and Law Rebalance from Nexus 569 first.");
        }

        static void Tune(XmlDocument doc, string xpath, string value)
        {
            foreach (XmlElement e in doc.SelectNodes(xpath))
            {
                if (value[0] != '+') { e.SetAttribute("value", value); continue; }
                var callOut = e.ParentNode.SelectSingleNode("CallOut") as XmlElement;
                double baseValue;
                if (callOut == null) continue;
                if (!double.TryParse(callOut.GetAttribute("value"), NumberStyles.Float, CultureInfo.InvariantCulture, out baseValue)) continue;
                double tuned = Math.Min(RelativeCap, baseValue + RelativeStep);
                e.SetAttribute("value", tuned.ToString("0.000000", CultureInfo.InvariantCulture));
            }
        }

        // Keep only the FileReplacement pairs of the files we write, with their game
        // paths copied from the installed mod so they can never drift.
        static XmlDocument OutputInstall(XmlDocument source, List<string> files)
        {
            var doc = (XmlDocument)source.CloneNode(true);
            var found = new bool[files.Count];
            foreach (XmlElement pair in doc.SelectNodes("//FileReplacement"))
            {
                var path = pair.SelectSingleNode("FilePath") as XmlElement;
                int at = path == null ? -1 : files.FindIndex(f => f == Path.GetFileName(path.InnerText.Trim()));
                if (at < 0) { pair.ParentNode.RemoveChild(pair); continue; }
                found[at] = true;
                path.InnerText = files[at];
            }
            for (int i = 0; i < found.Length; i++)
                if (!found[i])
                    throw new InvalidOperationException("Law overhaul: the installed mod's install.xml has no GamePath for " + files[i] + ".");
            var name = doc.SelectSingleNode("//EasyInstall/Name") as XmlElement;
            if (name != null) name.InnerText = ModName;
            return doc;
        }

        public static void RegisterInModsXml(string modsXmlPath)
        {
            XmlDocument doc;
            if (File.Exists(modsXmlPath))
            {
                if (!File.Exists(modsXmlPath + ".bak")) File.Copy(modsXmlPath, modsXmlPath + ".bak");
                doc = Load(modsXmlPath);
            }
            else
            {
                doc = new XmlDocument();
                doc.AppendChild(doc.CreateElement("ModsManager"));
            }

            var root = doc.DocumentElement;
            var mods = root.SelectSingleNode("Mods") as XmlElement ?? Add(doc, root, "Mods");
            var order = root.SelectSingleNode("LoadOrder") as XmlElement ?? Add(doc, root, "LoadOrder");

            if (mods.SelectSingleNode("Mod[@folder='" + ModFolder + "']") == null)
            {
                var mod = doc.CreateElement("Mod");
                mod.SetAttribute("folder", ModFolder);
                Child(doc, mod, "Name", ModName);
                Child(doc, mod, "Enabled", "true");
                Child(doc, mod, "Overwrite", "false");
                mod.AppendChild(doc.CreateElement("DisabledGroups"));
                mods.AppendChild(mod);
            }

            if (order.SelectSingleNode("Mod[normalize-space()='" + ModFolder + "']") == null)
            {
                var entry = doc.CreateElement("Mod");
                entry.InnerText = ModFolder;
                var crime = order.SelectSingleNode("Mod[normalize-space()='crime_law']");
                if (crime != null) order.InsertAfter(entry, crime);
                else order.InsertBefore(entry, order.FirstChild);
            }

            Save(doc, modsXmlPath);
        }

        public static void UnregisterFromModsXml(string modsXmlPath)
        {
            if (!File.Exists(modsXmlPath)) return;
            var doc = Load(modsXmlPath);
            var mod = doc.SelectSingleNode("//Mods/Mod[@folder='" + ModFolder + "']");
            if (mod != null) mod.ParentNode.RemoveChild(mod);
            var entry = doc.SelectSingleNode("//LoadOrder/Mod[normalize-space()='" + ModFolder + "']");
            if (entry != null) entry.ParentNode.RemoveChild(entry);
            Save(doc, modsXmlPath);
        }

        static XmlElement Add(XmlDocument doc, XmlElement parent, string name)
        {
            var child = doc.CreateElement(name);
            parent.AppendChild(child);
            return child;
        }

        static void Child(XmlDocument doc, XmlElement parent, string name, string text)
        {
            var child = doc.CreateElement(name);
            child.InnerText = text;
            parent.AppendChild(child);
        }

        static XmlDocument Load(string path)
        {
            var doc = new XmlDocument();
            doc.Load(path);
            return doc;
        }

        static void Save(XmlDocument doc, string path)
        {
            var settings = new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) };
            using (var writer = XmlWriter.Create(path, settings)) doc.Save(writer);
        }
    }
}
