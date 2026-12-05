// Every cheat, in one place, for the F10 Cheats tab and the dev bridge (Testing > DevBridge). The menu holds cheats
// to the host's game (CheatRules.Allowed); the bridge is already gated by the ini. God mode is the player's own
// invincibility flag, re-asserted every tick so a respawn, a load or the game's own script can't leave damage on;
// off, it hands back to the mod's down state, as a party move does.
using System;
using System.Collections.Generic;
using System.Linq;
using RDR2;
using RDR2.Math;
using RDR2.Native;
using RDR2Coop.Net;

namespace RDR2Coop.Mod
{
    static class Cheats
    {
        static readonly List<int> _peds = new List<int>(), _vehicles = new List<int>();
        static uint _group;
        static bool _god;

        public static bool God => _god;

        /// <summary>On: invincible from now on (each tick re-asserts it). Off: back to whatever the mod's own
        /// down state wants, the same handoff a party move makes (HostMove).</summary>
        public static void SetGod(bool on)
        {
            _god = on;
            PLAYER.SET_PLAYER_INVINCIBLE(PLAYER.PLAYER_ID(), on || DownState.MeDown);
            CoopScript.Log($"cheats: god mode {(on ? "on" : "off")}");
        }

        public static void Tick()
        {
            if (_god) PLAYER.SET_PLAYER_INVINCIBLE(PLAYER.PLAYER_ID(), true);
        }

        public static void Heal()
        {
            var me = Game.Player.Character;
            if (me == null || !me.Exists()) return;
            int ped = me.Handle;
            int player = PLAYER.PLAYER_ID();
            ENTITY.SET_ENTITY_HEALTH(ped, Math.Max(1, me.MaxHealth), 0);
            ATTRIBUTE._SET_ATTRIBUTE_CORE_VALUE(ped, 0, 100);   // Health core
            ATTRIBUTE._SET_ATTRIBUTE_CORE_VALUE(ped, 1, 100);   // Stamina core
            ATTRIBUTE._SET_ATTRIBUTE_CORE_VALUE(ped, 2, 100);   // Dead Eye core
            PLAYER.RESTORE_PLAYER_STAMINA(player, 100f);
            PLAYER._SPECIAL_ABILITY_RESTORE_OUTER_RING(player, 100f);
            CoopScript.Log("cheats: healed player");
        }

        public static void ClearWanted()
        {
            int pl = PLAYER.PLAYER_ID();
            LAW.CLEAR_WANTED_SCORE(pl); LAW.CLEAR_BOUNTY(pl); LAW.CLEAR_PLAYER_PAST_CRIMES(pl);
            CoopScript.Log("cheats: wanted level and bounty cleared");
        }

        public static void SetHour(int hour) => CLOCK.SET_CLOCK_TIME(Math.Max(0, Math.Min(hour, 23)), 0, 0);

        /// <summary>One of CheatRules.Items: a tonic into the satchel, or rounds for the revolver.</summary>
        public static void GiveItem(string key)
        {
            if (key == "TONIC") SupportInventory.GiveTonic();
            else if (key == "AMMO") SupportInventory.GiveRounds(200);
        }

        public static void SetWeather(string weather) => MISC.SET_WEATHER_TYPE(HashOf(weather), true, true, false, 0f, false);

        public static void ClearArea(float radius)
        {
            radius = Math.Min(radius, 200f);
            MISC.CLEAR_AREA(Peds.Position(PLAYER.PLAYER_PED_ID()), radius, 0);
            CoopScript.Log($"cheats: cleared {radius:0} m around the player");
        }

        /// <summary>The ped or vehicle handles the menu and the bridge made; Stop and RemoveSpawned take them away.</summary>
        public static int Spawned => _peds.Count + _vehicles.Count;

        /// <summary>Live hostile spawns (the bridge's fire loop and its "hostile" target).</summary>
        public static IEnumerable<int> Hostiles =>
            _group == 0 ? Enumerable.Empty<int>() : _peds.Where(p => Peds.Exists(p) && !ENTITY.IS_ENTITY_DEAD(p) && PED.GET_PED_RELATIONSHIP_GROUP_HASH(p) == _group);

        /// <summary>Makes count things of a kind around centre: vehicles, or people of the model. The handles are
        /// added to made; returns how many were made. The caller has checked the cap and that the model is one.</summary>
        public static unsafe int Spawn(string kind, int count, Vector3 centre, float heading, string model, string weapon,
            int health, int accuracy, bool? hostile, bool attack, List<int> made, bool? vehicle = null)
        {
            var preset = CheatRules.Spawn(kind);
            uint hash = HashOf(model ?? preset?.Model);
            if (hash == 0) return 0;
            int n = 0;
            if (vehicle ?? (preset != null && preset.Vehicle))
            {
                if (!Peds.Gate.Open || !Peds.Load(hash) || !STREAMING.IS_MODEL_A_VEHICLE(hash)) return 0;
                for (int i = 0; i < count; i++)
                {
                    var at = Ground(centre + RightVector() * (i * 6f - (count - 1) * 3f));
                    int v = VEHICLE.CREATE_VEHICLE(hash, at, heading, false, false, false, false);
                    if (v == 0) continue;
                    _vehicles.Add(v); made?.Add(v); n++;
                }
                STREAMING.SET_MODEL_AS_NO_LONGER_NEEDED(hash);
                return n;
            }
            bool angry = hostile ?? preset?.Hostile ?? false;
            uint gun = HashOf(weapon ?? preset?.Weapon);
            if (angry && _group == 0)
            {
                uint g = 0;
                PED.ADD_RELATIONSHIP_GROUP("COOP_DEVTEST", &g);
                uint player = MISC.GET_HASH_KEY("PLAYER");
                PED.SET_RELATIONSHIP_BETWEEN_GROUPS(5, g, player);   // hate, both ways
                PED.SET_RELATIONSHIP_BETWEEN_GROUPS(5, player, g);
                _group = g;
            }
            int made_ = 0;
            for (int i = 0; i < count; i++)
            {
                var at = Ground(centre + RightVector() * (i * 2.5f - (count - 1) * 1.25f));
                int ped = Peds.Spawn(hash, at, heading);
                if (ped == 0) continue;
                made_++;
                _peds.Add(ped); made?.Add(ped);
                PED.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(ped, false);   // they react like anyone else
                if (health > 0) { ENTITY.SET_ENTITY_MAX_HEALTH(ped, health); ENTITY.SET_ENTITY_HEALTH(ped, health, 0); }
                if (gun != 0 && WEAPON.IS_WEAPON_VALID(gun))
                    WEAPON.GIVE_WEAPON_TO_PED(ped, gun, 200, true, false, 0, false, 0.5f, 1f, 0, true, 0f, false);
                if (angry)
                {
                    PED.SET_PED_RELATIONSHIP_GROUP_HASH(ped, _group);
                    PED.SET_PED_ACCURACY(ped, Math.Max(0, Math.Min(accuracy, 100)));
                    if (attack) TASK.TASK_COMBAT_PED(ped, PLAYER.PLAYER_PED_ID(), 0, 16);
                }
            }
            return made_;
        }

        /// <summary>The spawns gone, god mode off: what leaving the bridge or the end of a test session asks.</summary>
        public static void Stop()
        {
            RemoveSpawned();
            if (_god) SetGod(false);
        }

        public static int RemoveSpawned()
        {
            int n = Spawned;
            foreach (int h in _peds) Peds.Delete(h);
            foreach (int h in _vehicles) if (ENTITY.DOES_ENTITY_EXIST(h)) Entity.FromHandle(h)?.Delete();
            _peds.Clear(); _vehicles.Clear();
            if (n > 0) CoopScript.Log($"cheats: removed {n} spawned entities");
            return n;
        }

        /// <summary>A name or a hex hash, as the dev bridge takes it.</summary>
        public static uint HashOf(string nameOrHex)
        {
            if (string.IsNullOrWhiteSpace(nameOrHex)) return 0;
            string s = nameOrHex.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                && uint.TryParse(s.Substring(2), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out uint h)) return h;
            return MISC.GET_HASH_KEY(s);
        }

        static Vector3 RightVector() => Entity.FromHandle(PLAYER.PLAYER_PED_ID())?.RightVector ?? Vector3.Zero;

        static unsafe Vector3 Ground(Vector3 at)
        {
            float z = 0f;
            return MISC.GET_GROUND_Z_FOR_3D_COORD(at.X, at.Y, at.Z + 5f, &z, false) ? new Vector3(at.X, at.Y, z + 0.2f) : at;
        }
    }
}
