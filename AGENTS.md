# Agent rules

## Versions

The fork has its own version line, separate from upstream (BigCheeseThe3st, Erekle). Never reuse an
upstream number: the installer keeps any installed build with a higher number
(`tools/WinSetup/RDR2CoopSetup.cs`, `UpdateCheck.Newer`), and upstream tags already exist in this clone.

- `VERSION` is the only place the mod version is set. `build/BuildInfo.cs` is generated from it; never
  edit it.
- Format: `0.<minor>.0-beta.<n>`, with `.<m>` added for a hotfix to a published release
  (`0.10.0-beta.3.1`).
- The first fork release is `0.10.0-beta.1`.

### Every change
- A change players can notice gets one line under `## Unreleased` in `CHANGELOG.md`, in the same
  commit. Don't touch `VERSION`.
- An upstream merge or port doesn't touch `VERSION` either. Credit it under `## Unreleased`
  ("from Erekle's 0.9.0-beta.25: ...").

### Protocol
- If a change alters what goes over the network (`src/Net/Protocol.cs` message layout or meaning),
  raise `Protocol.Version` and `server/relay.py` `VERSION` together, in the same commit, and note it
  under `## Unreleased`. Ask before doing this: it splits players into groups that can't play together.
- The next release after a protocol change raises the minor number (`0.11.0-beta.1`).

### Releasing
When asked to release, cut a release, or tag:
1. Choose the number: `beta.<n+1>` normally, `beta.<n>.<m+1>` for a hotfix, the next minor if the
   protocol changed.
2. Write it to `VERSION`.
3. Rename `## Unreleased` to `## <version> (beta, <date>) - protocol <n>` and add an empty
   `## Unreleased` above it. Newest release stays on top.
4. Follow `FORK.md` › Releasing for tests, the tag (`v<version>`) and packing.

### Leave alone
Old version numbers in `NOTICE`, `FORK.md`, `docs/`, the guides, `CHANGELOG.md` history and test data
are history, not the current version. Don't update them.
