using System;
using System.Collections.Generic;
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
        check(LawFiles.Tag(new List<KeyValuePair<string, byte[]>>()) == "law:none", "no law files give law:none");
        string tag = LawFiles.Tag(a);
        check(LawFiles.TagIn("0.10.0-beta.3 net9 " + tag) == tag && LawFiles.TagIn("0.10.0-beta.3 net9") == null, "the tag is found in the build string");
        check(!LawFiles.Differs(tag, null) && !LawFiles.Differs(tag, "law:none") && !LawFiles.Differs(tag, tag) && LawFiles.Differs(tag, "law:00000000"), "only two real, different tags warn");
        var known = new List<KeyValuePair<string, byte[]>> { new KeyValuePair<string, byte[]>("a/x.meta", new byte[] { 0x01, 0x02 }) };
        check(LawFiles.Tag(known) == "law:799DA2E9", "a fixed input gives the known tag, so two PCs agree");
    }
}
