// The bodyguard's rules (src/Mod/Bodyguard.cs uses them): who may hire one, when it leaves, what it may shoot,
// and whether it may start a fight in a story mission. Pure: no game calls.
using System;

namespace RDR2Coop.Net
{
    // What the bodyguard has been told to do. Attack carries no target: the game code asks the player's aim.
    public enum BodyguardOrder : byte { Follow, Hold, Attack, Close, Mount }

    public static class BodyguardRules
    {
        public const int RehireCooldownMs = 60000;   // after it dies: no instant replacement in the middle of a fight
        public const int WalkAwayMs = 15000;         // deleted after this even if still nearby
        public const float GoneDistance = 60f;       // deleted once this far from the player and off screen
        public const int MissionCheckMs = 500;       // how often a target is checked against the mission map

        // Alone: nobody else is in our game. No link at all (solo or a failed connection) counts, and so does
        // hosting with an empty roster. The bodyguard exists for this case only.
        public static bool Alone(bool linked, bool connected, int rosterCount) =>
            !linked || !connected || rosterCount <= 1;

        public static bool CanHire(bool enabled, bool alone, bool exists, bool playerDown, long now, long cooldownUntil) =>
            enabled && alone && !exists && !playerDown && now >= cooldownUntil;

        // A partner joining takes over the guarding, so the bodyguard leaves regardless of what it is doing.
        public static bool ShouldLeave(bool alone) => !alone;

        // The mission map decides when it knows the ped; the friendly guess (OwnedWorld.MissionAlly) decides otherwise.
        public static bool MayTarget(MissionRole mapped, bool fallbackAlly) =>
            mapped == MissionRole.Enemy || (mapped == MissionRole.None && !fallbackAlly);
    }

    // In a story mission the bodyguard never starts a fight: it fights once the player has fired or been hurt in
    // this mission, and stays let loose until the mission ends. Outside a mission it engages on its own.
    public sealed class HoldFire
    {
        bool _inMission, _letLoose;

        public bool MayEngage => !_inMission || _letLoose;

        public void Update(bool inMission, bool playerShotOrHurt)
        {
            if (inMission && !_inMission) _letLoose = false;   // a new mission starts quiet
            if (inMission && playerShotOrHurt) _letLoose = true;
            _inMission = inMission;
        }
    }
}
