# Agent rules

## Worktrees

- Work in its own worktree, not the main checkout: the game loads one `RDR2Coop.dll` built from
  whichever folder deployed last, so two sessions editing and deploying in one checkout overwrite
  each other. Use a `feat/...` or `fix/...` branch off `main`. Skip this for trivial single-file
  edits.
- Only the integration worktree runs `python tools/ingame.py deploy`. Feature worktrees build and
  test, then merge into it.

## Versions

The fork has its own version line, separate from upstream (BigCheeseThe3st, Erekle). Never reuse an
upstream number: the installer keeps any installed build with a higher number
(`tools/WinSetup/RDR2CoopSetup.cs`, `UpdateCheck.Newer`), and upstream tags already exist in this clone.

- `VERSION` is the only place the mod version is set. `build/BuildInfo.cs` is generated from it; never
  edit it.
- Format: `0.<minor>.0-beta.<n>`, with `.<m>` added for a small change on top of `beta.<n>`
  (`0.10.0-beta.8.1`).
- The fork's line starts at `0.10.0-beta.1`.

### Every commit
- A change players can notice gets one line under `## Unreleased` in `CHANGELOG.md`, in the same
  commit. Don't touch `VERSION` yet.
- Credit an upstream merge or port in its line ("from Erekle's 0.9.0-beta.25: ...").

### Every merge into main
Each branch or pull request gets one new version, in its last commit before the merge, sized by its
biggest change:

| Biggest change | Bump | From `0.10.0-beta.8.2` |
| --- | --- | --- |
| Protocol | minor | `0.11.0-beta.1` |
| New feature | `n`, drop `.<m>` | `0.10.0-beta.9` |
| Fix, tweak, docs, tests, tooling | `m` | `0.10.0-beta.8.3` |

1. Bring the branch up to date with `main`, and count from the `VERSION` on `main`.
2. Write the new number to `VERSION`.
3. Rename `## Unreleased` to `## <version> (beta, <date>) - protocol <n>` and add an empty
   `## Unreleased` above it. Newest version stays on top. With nothing for players to notice, the
   entry is one line starting "No game changes:".
4. Update the version text in game: run `python tools/ingame.py deploy` with Story Mode loaded, and
   check that the F10 menu footer shows the new number. It is baked in from `VERSION` at build time,
   so never type a version into the code. If the game isn't running, say the check is still to do.
- If `main` took that number first, redo steps 1 to 4.
- A trivial change committed straight to `main` is bumped in that commit.
- Merge commits and unfinished branches get no number.

### Protocol
- If a change alters what goes over the network (`src/Net/Protocol.cs` message layout or meaning),
  raise `Protocol.Version` and `server/relay.py` `VERSION` together, in the same commit, and note it
  under `## Unreleased`. Ask before doing this: it splits players into groups that can't play together.

### Releasing
When asked to release, cut a release, or tag:
1. Release the number already in `VERSION`; don't bump again.
2. Follow `FORK.md` › Releasing for tests, the tag (`v<version>`) and packing.
3. `tools/pack-release.py` takes its notes from that version's entry only, so add the entries since
   the previous release to the draft.

### Leave alone
Old version numbers in `NOTICE`, `FORK.md`, `docs/`, the guides, `CHANGELOG.md` history and test data
are history, not the current version. Don't update them.
