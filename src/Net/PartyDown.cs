// Party down (the author, 26 Oct: a death in co-op should wait "until all party members are dead"): a downed
// player's game lets its own death happen only once every other player in the session is down or dead too.
using System.Collections.Generic;
using System.Linq;

namespace RDR2Coop.Net
{
    public static class PartyDown
    {
        /// <summary>Whether every other player is down (true for each who is); false with nobody else in the session.</summary>
        public static bool AllDown(IEnumerable<bool> othersDown)
        {
            var l = othersDown.ToList();
            return l.Count > 0 && l.All(d => d);
        }

        /// <summary>Down in our own area (following: false, the host or a player on their own) while our own story mission
        /// plays one of its cutscenes: a partner finished the fight and the mission has taken the player for its scene. We
        /// get up at once, leaving the player's control and tasks to the scene. Before, the ragdoll was put back every
        /// half second under the scene until 10 s of calm had passed, and a mission that waits for the player to be off
        /// the ground before its scene waited that long too. A guest in the host's area isn't ours to decide here: the
        /// host's cutscene covers them and the mission party brings them back.</summary>
        public static bool UpForOwnScene(bool down, bool following, bool storyMission, bool inMissionScene) =>
            down && !following && storyMission && inMissionScene;
    }

    /// <summary>DownState's game-death timer: the death goes ahead only after every other player has been down or
    /// dead for GraceMs in a row (a partner still being brought back from their game's death reads as down for up to
    /// 5 s; before, the party's death went through on the first tick of everyone down).</summary>
    public sealed class EveryoneDown
    {
        public const int GraceMs = 8000;

        long _since = -1;

        /// <summary>Each tick while we're down: true once every other player has been down for GraceMs without a break.</summary>
        public bool Tick(bool allOthersDown, long now)
        {
            if (!allOthersDown) { _since = -1; return false; }
            if (_since < 0) _since = now;
            return now - _since >= GraceMs;
        }

        /// <summary>Seconds until the game's death because everyone is down; -1 while someone is up.</summary>
        public int SecondsLeft(long now) => _since < 0 ? -1 : (int)System.Math.Max(0, (GraceMs - (now - _since) + 999) / 1000);

        public void Reset() => _since = -1;
    }
}
