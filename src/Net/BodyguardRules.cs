// The bodyguard's rules (src/Mod/Bodyguard.cs uses them): who may hire one, when it leaves, what it may shoot,
// whether it may start a fight in a story mission, and what name and kit each hire gets. Pure: no game calls.
using System;
using System.Collections.Generic;

namespace RDR2Coop.Net
{
    // What the bodyguard has been told to do. Attack carries no target: the game code asks the player's aim.
    public enum BodyguardOrder : byte { Follow, Hold, Attack, Close, Mount }

    public static class BodyguardRules
    {
        public const int WalkAwayMs = 15000;         // deleted after this even if still nearby
        public const float GoneDistance = 60f;       // deleted once this far from the player and off screen

        // Alone: nobody else is in our game, and we are not a guest in someone else's. No link at all (solo or a
        // failed connection) counts, and so does hosting with an empty roster. The bodyguard exists for this only.
        public static bool Alone(bool linked, bool connected, bool host, int rosterCount) =>
            !linked || !connected || host && rosterCount <= 1;

        // The mission map decides when it knows the ped; the friendly guess (OwnedWorld.MissionAlly) decides otherwise.
        public static bool MayTarget(MissionRole mapped, bool fallbackAlly) =>
            mapped == MissionRole.Enemy || (mapped == MissionRole.None && !fallbackAlly);

        // Names a hire could have: Western, not the game's own characters, so nobody mistakes him for Arthur or Dutch.
        public static readonly string[] FirstNames =
        {
            "Silas", "Jebediah", "Amos", "Eli", "Clayton", "Wyatt", "Virgil", "Abner", "Ezra", "Cyrus",
            "Hollis", "Jesse", "Boone", "Otis", "Luther", "Josiah", "Rufus", "Calvin", "Ward", "Thaddeus",
            "Gideon", "Levi", "Nathaniel", "Emmett", "Harlan", "Tobias", "Zeke", "Augustus", "Wesley", "Roy",
        };
        public static readonly string[] LastNames =
        {
            "Crowe", "McCready", "Hale", "Barlow", "Whitlock", "Granger", "Pike", "Colter", "Shaw", "Hatcher",
            "Doyle", "Kincaid", "Ransom", "Tolliver", "Briggs", "Cutler", "Garrity", "Holloway", "Pruitt", "Slade",
            "Tate", "Voss", "Wheeler", "Yates", "Bannon", "Cobb", "Dunmore", "Fenton", "Gault", "Mercer",
        };

        // What a hire may carry. The long guns are all strong and him holding one is what the kit is for; the sidearm
        // is the fallback while riding, where the game puts a small gun in his hand.
        public static readonly string[] Sidearms =
        {
            "WEAPON_REVOLVER_CATTLEMAN", "WEAPON_REVOLVER_SCHOFIELD", "WEAPON_REVOLVER_DOUBLEACTION",
            "WEAPON_PISTOL_VOLCANIC", "WEAPON_PISTOL_MAUSER",
        };
        public static readonly string[] LongGuns =
        {
            "WEAPON_REPEATER_CARBINE", "WEAPON_REPEATER_WINCHESTER", "WEAPON_REPEATER_HENRY",
            "WEAPON_RIFLE_SPRINGFIELD", "WEAPON_SHOTGUN_PUMP",
        };
        public const string Knife = "WEAPON_MELEE_KNIFE";

        // What he may carry, one setting for the whole crew ([Gameplay] BodyguardWeapons): All, Sidearm (no long
        // gun), Fists (no guns). Holstered when nothing is happening.
        public enum GuardWeapons : byte { All, Sidearm, Fists }
        public enum HeldWeapon : byte { Unarmed, Sidearm, LongGun }
        public const int HolsterAfterMs = 5000;   // this long out of the fight and the gun goes away

        /// <summary>BodyguardWeapons: "Sidearm..." and "Fists..." are matched loosely; anything else is All.</summary>
        public static GuardWeapons ParseWeapons(string text)
        {
            string s = text == null ? "" : text.Trim();
            if (s.StartsWith("side", StringComparison.OrdinalIgnoreCase)) return GuardWeapons.Sidearm;
            if (s.StartsWith("fist", StringComparison.OrdinalIgnoreCase)) return GuardWeapons.Fists;
            return GuardWeapons.All;
        }

        /// <summary>The gun in his hands: none while nothing is happening, the long gun on foot in a fight, the
        /// sidearm while mounted, and never a gun in Fists mode.</summary>
        public static HeldWeapon WantedWeapon(GuardWeapons mode, bool fighting, bool mounted, long idleMs)
        {
            if (mode == GuardWeapons.Fists) return HeldWeapon.Unarmed;
            if (!fighting && idleMs >= HolsterAfterMs) return HeldWeapon.Unarmed;
            return mounted || mode == GuardWeapons.Sidearm ? HeldWeapon.Sidearm : HeldWeapon.LongGun;
        }

        public static string PickName(Random r) =>
            FirstNames[r.Next(FirstNames.Length)] + " " + LastNames[r.Next(LastNames.Length)];

        // A name no living or fallen man already has; null after 50 draws (900 possible names, so only a full
        // roster of the same kinds of names could do it).
        public static string UniqueName(Random r, ICollection<string> taken)
        {
            for (int i = 0; i < 50; i++)
            {
                string name = PickName(r);
                if (taken == null || !taken.Contains(name)) return name;
            }
            return null;
        }

        public static (string sidearm, string longGun) PickLoadout(Random r) =>
            (Sidearms[r.Next(Sidearms.Length)], LongGuns[r.Next(LongGuns.Length)]);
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
