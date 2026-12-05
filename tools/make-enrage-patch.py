"""Builds the unofficial enRage co-op patch that ships in this repo.

    python tools/make-enrage-patch.py <official NemesisMod.dll> <co-op NemesisMod.dll> enrage-coop-patch

Writes NemesisMod.coop.patch (RDCOPAT1: bsdiff's control/diff/extra blocks, each
raw-deflate compressed, which api/Core/EnragePatch.cs and setup.py read with the
standard library only), patch.txt, NOTICE.txt and CHANGELOG.txt. Refuses a DLL
pair that is not the official enRage the patch is for, or a co-op build that
carries a local path. Applies the patch it wrote back to the official DLL and
checks it matches the co-op build.

Needs bsdiff4 (pip install bsdiff4). The co-op DLL is built from the decompiled
enRage outside this repo; see the plan in .plans/. Only the patch is shipped,
never enRage's own files (LICENSE.txt in the enRage zip allows that).
"""
import argparse
import bz2
import hashlib
import os
import re
import struct
import sys
import zlib

ENRAGE_VERSION = "0.9.7.1"
BASE_SHA = "2379c0d7f61b4857295e592b1c1df553b358f33551d4b279bf4eabd6f25e11c1"
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(HERE)
NOTICE = """Unofficial co-op patch for enRage (Nexus mod 10967,
https://www.nexusmods.com/reddeadredemption2/mods/10967), all credit for enRage
to its author. Not made or supported by the enRage author. Free.
The patch only works on your own copy of the official enRage download; it
contains no enRage files. The co-op mod applies it in memory each time the
game starts, leaving your enRage file as it is (the installers, for the
ScriptHookRDR2DotNet version of co-op, apply it to the file and keep your
official copy as scripts/NemesisMod.dll.official).
"""


def sha(b):
    return hashlib.sha256(b).hexdigest()


def off(b):
    v = struct.unpack("<Q", b)[0]
    return -(v & 0x7FFFFFFFFFFFFFFF) if v & 0x8000000000000000 else v


def rdco(old, new):
    """bsdiff diff in the RDCOPAT1 container both readers use."""
    import bsdiff4
    d = bsdiff4.diff(old, new)
    lc, ld, n = (off(d[8 + 8 * i:16 + 8 * i]) for i in range(3))
    blocks = [bz2.decompress(d[32:32 + lc]), bz2.decompress(d[32 + lc:32 + lc + ld]),
              bz2.decompress(d[32 + lc + ld:])]

    def deflate(b):
        c = zlib.compressobj(9, zlib.DEFLATED, -15)
        return c.compress(b) + c.flush()

    packed = [deflate(b) for b in blocks]
    return b"RDCOPAT1" + struct.pack("<qqqq", n, *map(len, packed)) + b"".join(packed)


def apply(old_dll, patch):
    if patch[:8] != b"RDCOPAT1":
        raise ValueError("not an RDCOPAT1 patch")
    newsize, lc, ld, le = struct.unpack("<qqqq", patch[8:40])
    ctrl = zlib.decompress(patch[40:40 + lc], -15)
    diff = zlib.decompress(patch[40 + lc:40 + lc + ld], -15)
    extra = zlib.decompress(patch[40 + lc + ld:40 + lc + ld + le], -15)
    out = bytearray(newsize)
    oldpos = newpos = cp = dp = ep = 0
    while newpos < newsize:
        x, y, z = (off(ctrl[cp:cp + 8]), off(ctrl[cp + 8:cp + 16]), off(ctrl[cp + 16:cp + 24]))
        cp += 24
        for i in range(x):
            o = oldpos + i
            out[newpos + i] = (diff[dp + i] + (old_dll[o] if 0 <= o < len(old_dll) else 0)) & 0xFF
        dp += x
        newpos += x
        oldpos += x
        out[newpos:newpos + y] = extra[ep:ep + y]
        ep += y
        newpos += y
        oldpos += z
    return bytes(out)


def read(path):
    return open(os.path.join(REPO, path), encoding="utf-8").read().strip()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("official", help="the official NemesisMod.dll from the enRage zip")
    ap.add_argument("coop", help="the co-op NemesisMod.dll built from it")
    ap.add_argument("out", nargs="?", default=os.path.join(REPO, "enrage-coop-patch"))
    ap.add_argument("--base-sha", default=BASE_SHA, help="SHA-256 of the official DLL this patch is for")
    ap.add_argument("--enrage-version", default=ENRAGE_VERSION)
    a = ap.parse_args()

    old, new = open(a.official, "rb").read(), open(a.coop, "rb").read()
    if sha(old) != a.base_sha:
        sys.exit(f"not the official enRage {a.enrage_version} this patch is for: {a.official} has {sha(old)}")
    home = os.path.basename(os.path.expanduser("~")).lower()
    for enc in ("ascii", "utf-16-le"):
        if home and home.encode(enc) in new.lower():
            sys.exit(f"privacy: the co-op build contains the build machine's folder name ({enc}); rebuild it there first")
    patch = rdco(old, new)
    if apply(old, patch) != new:
        sys.exit("the patch does not rebuild the co-op DLL")
    os.makedirs(a.out, exist_ok=True)
    open(os.path.join(a.out, "NemesisMod.coop.patch"), "wb").write(patch)
    open(os.path.join(a.out, "patch.txt"), "w", encoding="utf-8", newline="\n").write(
        f"patch_version={read('ENRAGE_PATCH_VERSION')}\n"
        f"needs_coop={read('VERSION')}\n"
        f"enrage_version={a.enrage_version}\n"
        f"base_sha256={sha(old)}\n"
        f"patched_sha256={sha(new)}\n")
    open(os.path.join(a.out, "NOTICE.txt"), "w", encoding="utf-8", newline="\n").write(NOTICE)
    open(os.path.join(a.out, "CHANGELOG.txt"), "w", encoding="utf-8", newline="\n").write(
        open(os.path.join(REPO, "CHANGELOG-ENRAGE-PATCH.md"), encoding="utf-8").read())
    print(f"wrote {a.out}: {len(patch)} bytes, {sha(new)}")


if __name__ == "__main__":
    main()
