"""Checks the version rules in AGENTS.md: VERSION, CHANGELOG.md and the protocol numbers agree.

    python tools/check-version.py

Exit code 0 when they agree, 1 with one line per problem.
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
VERSION = re.compile(r"0\.\d+\.0-beta\.\d+(\.\d+)?")
HEADING = re.compile(r"## (0\.\d+\.0-beta\.\d+(?:\.\d+)?) \(beta, ([^)]+)\) - protocol (\d+)")
PROTOCOL = re.compile(r"public const int Version = (\d+)")
RELAY = re.compile(r"^VERSION = (\d+)$", re.M)


def read(path):
    return (ROOT / path).read_text(encoding="utf-8")


def main():
    problems = []
    version = read("VERSION").strip()
    if not VERSION.fullmatch(version):
        problems.append(f"VERSION is {version!r}, not 0.<minor>.0-beta.<n>[.<m>]")

    headings = [line for line in read("CHANGELOG.md").splitlines() if line.startswith("## ")]
    if not headings or headings[0] != "## Unreleased":
        problems.append("CHANGELOG.md must start with '## Unreleased' above the newest version")
    releases = [line for line in headings if line != "## Unreleased"]
    if not releases:
        problems.append("CHANGELOG.md has no '## <version> (beta, <date>) - protocol <n>' entry")
    else:
        m = HEADING.fullmatch(releases[0])
        if not m:
            problems.append(f"newest CHANGELOG entry does not follow the format: {releases[0]}")
        else:
            listed, heading_protocol = m.group(1), int(m.group(3))
            if listed != version:
                problems.append(f"VERSION is {version}, newest CHANGELOG entry is {listed}")
            code = PROTOCOL.search(read("src/Net/Protocol.cs"))
            relay = RELAY.search(read("server/relay.py"))
            if not code or not relay:
                problems.append("cannot read Protocol.Version or relay.py VERSION")
            elif not heading_protocol == int(code.group(1)) == int(relay.group(1)):
                problems.append("protocol mismatch: CHANGELOG {}, Protocol.cs {}, relay.py {}".format(
                    heading_protocol, code.group(1), relay.group(1)))

    for problem in problems:
        print("FAIL " + problem)
    if not problems:
        print(f"OK {version}")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
