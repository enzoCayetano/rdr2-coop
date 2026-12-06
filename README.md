# RDR2 Co-op (Enzo's fork)

Play Red Dead Redemption 2's story mode with up to 3 friends: ride, fight and revive each other.
Unofficial mod, early beta, built on ScriptHookRDR2DotNet V2, so it runs alongside other script
mods. Maintained by [enzoCayetano](https://github.com/enzoCayetano), a fork of
[Erekle's fork](https://github.com/Erekle2909/rdr2-coop) of
[BigCheeseThe3st/rdr2-coop](https://github.com/BigCheeseThe3st/rdr2-coop).

[![Licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-555)](LICENSE)

> **No packaged release yet.** Build it yourself ([BUILDING.md](BUILDING.md)) or install by hand
> ([INSTALL-GUIDE.md](INSTALL-GUIDE.md)). Releases, when made, come from this repository's Releases
> page.

![Two players at a camp: the host and a second player, with their name over them](art/screenshots/coop-partner.jpg)

## What you get

Everything from upstream, plus:

- **The F10 menu** in the game's style (ink, frame, tick boxes, fonts), with partners' names over
  their heads as the game's own markers.
- **Everyday settings in that menu**, and a **"Partners see me as"** pick-list.
- **Shared slow motion** (one player's Dead Eye slows every game; off by default).
- **A mission complete card** with the time, pay, kills and headshots.

[FEATURES.md](FEATURES.md) has all of it with screenshots, [CHANGELOG.md](CHANGELOG.md) every change,
and [FORK.md](FORK.md) how this fork differs from upstream and why.

![The F10 Settings tab: the chosen row in the game's selection frame, tick boxes beside each setting](art/screenshots/coop-menu.jpg)

## Quick start

You need ScriptHookRDR2 (https://www.dev-c.com/rdr2/scripthookrdr2/), nothing else: the mod brings
its own .NET and script host. Don't install ScriptHookRDR2DotNet (`ScriptHookRDRDotNet.asi`): it
runs enRage and the co-op link is off.

For the tuned law system, also install Lenny's Mod Loader and Crime and Law Rebalance first: the
links and where each folder goes are in [INSTALL-GUIDE.md](INSTALL-GUIDE.md#law-overhaul-requirements-optional-for-the-tuned-law-system).
Co-op works without them, but the game says the law overhaul is off.

1. Build the mod ([BUILDING.md](BUILDING.md)) or, once a release exists, download
   `RDR2Redux-<version>.zip` from this repository's Releases (not `Source code`).
2. Install it, following [INSTALL-GUIDE.md](INSTALL-GUIDE.md). Every player installs; the one whose
   story you play hosts.
3. Load a story save (past Chapter 1 to join someone). Friends join via the saved address, or press
   `F10` twice -> `F` and type the host's address.

Everyone loads their own save and shares the host's story. Joining does not advance a guest's own
campaign, but their cash and items may still be saved. A Chapter 1 save keeps you locked in the
snow, so guests should be past it; a Chapter 1 host is fine, since the mission party (F10 twice)
brings friends along.

Settings live in `scripts/RDR2Coop.ini`, logs in `scripts/`. Over the internet: Playit or Tailscale,
in [INSTALL-GUIDE.md](INSTALL-GUIDE.md). Always-on server:
[server/README-SERVER.md](server/README-SERVER.md).

Something wrong? [Open an issue](https://github.com/enzoCayetano/rdr2-redux/issues) with
`scripts/RDR2Coop.log` (plus `RDR2Coop.Host.log` and `RDR2Coop.Core.log` if the mod didn't start, and
`RDR2Coop.prev.log` for the game before this one, kept when the game closed by itself);
F10 > More > "Save logs to the Desktop" zips them for you.

## Known issues

- **A bodyguard comes back with different facial hair.** His name, model, clothes, guns and horse are
  saved and come back, but the game re-randomises the face on a fresh spawn, so the same man can return
  with a different beard. To fix later: save and restore the face pieces the same way his clothes are.
- **Partner animations are only partly there.** Eating, drinking, smoking and the journal show on a
  partner's stand-in. Looting a body, skinning an animal, and brushing or feeding a horse don't: the
  game's loot animations play nothing on a player character, and brushing and feeding report the same
  game action, so they can't be told apart. Checked in game with a bot guest; a two-player check of
  the item animations is still owed.
- **Insert (reload) with enRage: "Two copies of enRage".** Each reload can leave the old copy of the mod
  and enRage in memory, so enRage warns about "N other copies of the mod" and the count grows. It's
  the same single `scripts\NemesisMod.dll`, not extra files: don't delete anything. Restarting the
  game clears it. Reload less often in long sessions, as each leftover copy also uses memory.

## Is it safe?

- Everything is built from the source here (GPL-3.0), so there is nothing to trust beyond it.
- **No update check, no automatic install, no log upload**: they are off, and the mod does not
  contact a release or log server. `UpdateCheck` and `AutoUpdate` stay in the ini if you want the
  inherited updater back on.
- Besides the games you join or host, your router (UPnP) and any `ListServer=` you set, the mod talks
  to public STUN (`stun.l.google.com`, `stun.cloudflare.com`) and a hashed `ntfy.sh` topic for CGNAT
  hole punching (`HolePunch=No` turns both off). Logs stay on your PC unless you share them.

## Credits and licence

Based on [Erekle's fork](https://github.com/Erekle2909/rdr2-coop) at 0.9.0-beta.22, which is based
on [BigCheeseThe3st/rdr2-coop](https://github.com/BigCheeseThe3st/rdr2-coop) 0.9.0-beta.8.7. All
credit to the original authors; report this fork's problems here.

- **Huge shout-out to [@RAZORRZR0](https://github.com/RAZORRZR0)** ([PR #4](https://github.com/Erekle2909/rdr2-coop/pull/4))
  for direct CGNAT UDP hole punching (`src/Net/Punch.cs`), `:`-free addresses for in-game keyboards,
  password-box address guards and the 20-second no-answer check, which lets most CGNAT and
  double-NAT groups connect with no extra software.
- The menu's text alignment and selection frame are adapted from
  [RDR2-Native-Menu-Base](https://github.com/Halen84/RDR2-Native-Menu-Base) (MIT; licence in `NOTICE`).

GPL-3.0 (LICENSE; third-party notes in NOTICE). Build it yourself: [BUILDING.md](BUILDING.md).
