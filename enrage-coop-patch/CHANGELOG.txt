# Unofficial enRage co-op patch - changelog

For enRage 0.9.7.1 (Nexus mod 10967). Needs RDR2 Co-op; host only. For enRage 0.9.6, use patch 0.5.0;
for 0.9.5.2, patch 0.4.3; for 0.9.5.1, patch 0.4.1.

## 0.7.7 (5 Dec 2026) - for enRage 0.9.7.1; needs RDR2 Co-op 0.10.0-beta.19.5 or newer
- A bodyguard's record now counts the nemeses he helped kill and the ambushes he came through, told to the co-op mod as he earns them.

## 0.7.6 (5 Dec 2026) - for enRage 0.9.7.1; needs RDR2 Co-op 0.10.0-beta.19.4 or newer
- A bodyguard's page says he rides with you, instead of drifting with no captain.

## 0.7.5 (5 Dec 2026) - for enRage 0.9.7.1; needs RDR2 Co-op 0.10.0-beta.19.3 or newer
- Fixed: a bodyguard in the Van der Linde roster carries no gang hate and shows his nature and past on his page instead of reading as a nemesis who hunts you.

## 0.7.4 (5 Dec 2026) - for enRage 0.9.7.1; needs RDR2 Co-op 0.10.0-beta.19.2 or newer
- Fixed: the Van der Linde page lists the co-op bodyguards as well as the story cast, so a hired man has his own entry and page.

## 0.7.3 (5 Dec 2026) - for enRage 0.9.7.1; needs RDR2 Co-op 0.10.0-beta.19.1 or newer
- Fixed: the bodyguard's card subtitle now shows (hired gun - days rode - kills), and his Van der Linde page is made on every session, not only for a man with no saved past.

## 0.7.2 (5 Dec 2026) - for enRage 0.9.7.1; needs RDR2 Co-op 0.10.0-beta.19 or newer
- Your bodyguards have their own page in the Van der Linde gang: their name, past, rank and whether they are alive or dead, kept between sessions.
- Their name card gets a line under the name: hired gun, days rode with you and kills.

## 0.7.1 (5 Dec 2026) - for enRage 0.9.7.1; needs RDR2 Co-op 0.10.0-beta.18 or newer
- enRage's name cards can stay on all the time: the co-op mod's new Name tags always on setting turns the HUD reveal off for them too.

## 0.7.0 (5 Dec 2026) - for enRage 0.9.7.1; needs RDR2 Co-op 0.10.0-beta.17 or newer
- Works with the co-op mod's bodyguards: enRage shows each man's real name on its name cards,
  writes his past from the same life stories as everyone else, and counts his kills and damage as
  yours (grudges, news and nemeses follow your man's work).
- When a bodyguard dies, enRage says so and its name cards show the killer's name.
- enRage's own name cards now appear only while you hold the HUD reveal (Alt / D-pad down), the same
  way the game's honor and money do, and disappear a few seconds after a tap.
- Everything patch 0.6.0 did is carried over.

## 0.6.0 (5 Dec 2026) - for enRage 0.9.7.1; needs RDR2 Co-op 0.10.0-beta.12 or newer
- Works with enRage 0.9.7.1 (Background file saving, PDOR support, Brazilian Portuguese, the
  combat and town fixes). Everything patch 0.5.0 did for 0.9.6 is carried over: your partners'
  kills and damage count as yours, grudges are per player, news and grudge notices reach the
  right player, ambushes plan for a far partner, and partners and the copies of the host's
  people are never named or turned into nemeses.
- enRage 0.9.7.1 writes its files in the background: pressing Insert still ends that writer
  cleanly once its queue is empty, so no thread is left behind.
- enRage's built-in English text stays in (the upstream 0.9.6 patch lost it when it was rebuilt;
  this one keeps every embedded resource byte-for-byte).

## 0.5.0 (30 Oct 2026) - for enRage 0.9.6; needs RDR2 Co-op 0.7.66-rc.2 or 0.9.0-beta.8.4.3 or newer
- Works with enRage 0.9.6 (life stories, townsfolk you can talk to,
  families, newspapers, translations). Everything the co-op patch did for
  0.9.5.2 is carried over: your partners' kills and damage count as yours,
  grudges are per player (a nemesis hunts the partner he hates most), news
  and grudge notices reach the right player, ambushes plan for a far partner,
  and partners and the copies of the host's people are never named or turned
  into nemeses.
- The new 0.9.6 parts follow the same rule: a townsperson killed by your
  partner counts as killed by you (their family hears), and your partners'
  characters don't get names, life stories or families of their own.

## 0.4.3 (27 Oct 2026) - for enRage 0.9.5.2; needs RDR2 Co-op 0.7.62 or 0.9.0-beta.8.4 or newer for the full fix
- Pressing Insert (reload) no longer leaves the old enRage running in the
  background with the mod's own loader: enRage's file-saving thread now ends
  when enRage stops (anything still being saved is finished first).
- No more "two copies of enRage" warning after Insert with the mod's own loader:
  the copy check no longer counts the copy left behind by the reload (on modern
  .NET it can stay in memory, because .NET's shared array pool keeps a hook to
  enRage's own types). A real second copy in scripts\ is still reported.

## 0.4.2 (24 Oct 2026) - for enRage 0.9.5.2; needs RDR2 Co-op 0.4.0 or newer (tested with 0.7.2)
- Works with enRage 0.9.5.2, the current version on Nexus (0.4.1 needs 0.9.5.1).
- The same co-op changes as 0.4.1, applied to 0.9.5.2: partners' kills and wounds
  count as yours, per-player grudges, ambushes on far-away partners, nemesis names
  and F11 lists for partners.

## 0.4.1 (23 Oct 2026) - needs RDR2 Co-op 0.4.0 or newer (tested with 0.6.0)
- No change to the patch itself (the patched enRage is byte-identical to 0.4.0).
- Tested with RDR2 Co-op 0.6.0 (server built into the host's game, server browser).
- The readme covers both installers: the Windows RDR2CoopSetup.exe and the Linux
  setup.py (both in the GitHub downloads), since the patch has to be applied to
  your own enRage file.

## 0.4.0 (23 Oct 2026) - needs RDR2 Co-op 0.4.0
- A partner's non-fatal hits (shots, punches, knives) start grudges like
  yours: the co-op mod now says which weapon each relayed hit came from.
- Names of nemeses and people you've met show over them on partners' screens.

## 0.3.0 (23 Oct 2026) - needs RDR2 Co-op 0.3.0
- Far-away partners get ambushed too: a nemesis who hates a partner most comes
  for them when they're over 300 m from the host (enRage's own ambush interval
  and chance), staged in the partner's game. Killing him there counts with
  enRage's rules: he can cheat death and carry their scar. Experimental.
- When enRage's men regroup or rejoin a fight, they go after the player their
  nemesis hates most, not always the host.

## 0.2.0 (23 Oct 2026) - needs RDR2 Co-op 0.2.0
- Per-player grudges: each nemesis remembers which co-op player earned his
  hate (saved with enRage's own files and rolled back with its save points).
- An ambushing nemesis and his crew go after the player he hates most, when
  that player is within 250 m of the host.
- Grudge notices go to the player who caused them (shown on the host's screen
  with their name); death and world news go to every partner.
- Partners can list their nemeses (F11 in RDR2 Co-op).

## 0.1.0 (23 Oct 2026) - needs RDR2 Co-op 0.1.0
First release.
- Partners' kills, wounds and knockouts count as the player's own.
- Co-op characters and copied NPCs are never named, scanned or made into nemeses.
