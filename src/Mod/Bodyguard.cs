// A hired gun for a player with nobody else in their game (the rules: src/Net/BodyguardRules.cs; the spec:
// .plans/2026-12-04-bodyguard-spec.md). The game's own gang-member AI follows, shoots and takes cover; this file
// hires, gives the orders, and gets out of the way when a partner joins. No inventory (trading is its own feature),
// no network messages and no bodyguard for guests: with nobody else there, there is nobody to send it to.
using System;
using System.Collections.Generic;
using RDR2.Math;
using RDR2.Native;
using RDR2Coop.Net;
using Keys = System.Windows.Forms.Keys;

namespace RDR2Coop.Mod
{
    sealed class Bodyguard
    {
        public Keys Key;   // [Keys] Bodyguard: opens the commands (empty = the co-op menu's row only)

        const int HireRetryMs = 5000, TaskEveryMs = 500, SeatCheckMs = 1000, DeathCleanupMs = 10000;
        static readonly string[] Models =
        {
            // Armed male travellers: the game's own gunslingers, not a model made for this.
            "A_M_M_GriFancyTravellers_01", "A_M_M_ByNFancyTravellers_01", "A_M_M_HtlFancyTravellers_01", "A_M_M_RkrFancyTravellers_01",
        };
        const string HorseModel = "A_C_Horse_KentuckySaddle_Black";

        int _ped, _horse, _blip, _target;
        uint _model, _sidearm, _longGun;
        string _name;
        static readonly Random _rng = new Random();   // a new name and kit per hire
        bool _hiring, _leaving, _dead, _combatOn = true;
        long _hireAt = -1, _leftAt, _diedAt, _lastTask, _lastGuard, _lastSeat, _lastFight, _lastHealth = -1;
        long _engagedUntil, _loggedFightAt = -10000, _mountingUntil, _dismountUntil, _lastMount = -1000, _lastWeapon;
        bool _wasMounted;
        int _loggedFightTarget;
        long _cooldownUntil, _now, _lastAimMs = -1;
        int _lastAim, _myTarget;
        BodyguardOrder _order = BodyguardOrder.Follow;
        HoldFire _hold = new HoldFire();

        public bool Exists => Peds.Exists(_ped);

        public static bool AloneNow(ServerLink link) =>
            BodyguardRules.Alone(link != null, link != null && link.State == LinkState.Connected, link != null && link.IAmHost, link != null ? link.Roster.Count : 0);

        public string MenuLabel(bool alone, bool playerDown) =>
            !Sync.Bodyguard || !alone ? null : playerDown ? null
                : _hiring ? "Bodyguard: hiring..."
                : _leaving ? $"Bodyguard: {_name} walking off"   // the row reads "Bodyguard" for the 15 s he takes to leave
                : Exists ? $"Bodyguard: {_name}" : "Hire a bodyguard";

        public void MenuAct(bool alone, bool playerDown, long now)
        {
            if (MenuLabel(alone, playerDown) == null) return;   // not offered here
            if (_leaving) { CoopScript.Say($"{_name} is walking off. Hire another once he's gone."); return; }
            if (_hiring) { CoopScript.Say("Your bodyguard is on his way."); return; }
            if (Exists) { Open(); return; }
            if (!BodyguardRules.CanHire(Sync.Bodyguard, alone, Exists || _hiring, playerDown, now, _cooldownUntil))
            {
                if (now < _cooldownUntil) CoopScript.Say("Your last bodyguard is still dead.");
                return;
            }
            Hire(now);
        }

        public bool OnKey(Keys key, bool alone, bool playerDown, long now)
        {
            if (Key == Keys.None || key != Key || !Sync.Bodyguard || !alone || playerDown) return false;
            MenuAct(alone, playerDown, now);   // the menu row and the key say the same thing, including "walking off"
            return true;
        }

        /// <summary>Every frame, connected or not (being alone is the point); only spawns while the world gate is open.</summary>
        public void Tick(bool alone, bool gateOpen, long now)
        {
            _now = now;
            if (!Sync.Bodyguard) { if (Exists || _hiring || _leaving) Clear(); return; }
            if (_hiring) { TryHire(now); return; }
            if (!Exists) { Clear(); return; }
            if (!gateOpen) return;
            if (PLAYER.PLAYER_PED_ID() == 0) return;   // no character yet: loading or respawning

            if (PED.IS_PED_DEAD_OR_DYING(_ped, true) || ENTITY.IS_ENTITY_DEAD(_ped)) { TickDead(now); return; }
            if (BodyguardRules.ShouldLeave(alone) && !_leaving) Leave("a partner is in the game");
            if (_leaving) { TickLeaving(now); return; }

            int aimed = AimedAt();
            if (aimed != 0) { _lastAim = aimed; _lastAimMs = now; }
            if (!Peds.Exists(_horse)) TryHorse();
            TickRide(PLAYER.PLAYER_PED_ID(), now);
            TickSeats(now);
            TickMission(now);
            TickOrder(now);
        }

        public void Clear()
        {
            if (Peds.Exists(_ped)) Peds.Delete(_ped);
            DeleteHorse();
            Blips.Remove(ref _blip);
            _ped = 0; _hiring = false; _leaving = false; _dead = false; _target = 0; _myTarget = 0;
            _name = null; _sidearm = _longGun = 0;
            _order = BodyguardOrder.Follow; _lastHealth = -1; _combatOn = true; _hold = new HoldFire(); _wasMounted = false;
            _mountingUntil = _dismountUntil = 0;
        }

        void Hire(long now)
        {
            _hiring = true; _hireAt = now;
            _model = MISC.GET_HASH_KEY(Models[(int)(now / 1000 % Models.Length)]);
            _order = BodyguardOrder.Follow; _target = 0;
            _name = BodyguardRules.PickName(_rng);
            CoopScript.Say("You look around for a hired gun...");
        }

        void TryHire(long now)
        {
            if (now - _hireAt > HireRetryMs)
            {
                _hiring = false;
                CoopScript.Say("The bodyguard couldn't be found.");
                CoopScript.Log("bodyguard: hire gave up: model never streamed");
                return;
            }
            if (!Peds.Gate.Open) return;
            int myPed = PLAYER.PLAYER_PED_ID();
            Vector3 at = ENTITY.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS(myPed, 0f, -3f, 0f);
            int ped = Peds.TrySpawn(_model, at, ENTITY.GET_ENTITY_HEADING(myPed));
            if (ped == 0) return;

            _ped = ped; _hiring = false;
            var kit = BodyguardRules.PickLoadout(_rng);
            SetUp(ped, kit);
            _blip = MAP.BLIP_ADD_FOR_ENTITY(MISC.GET_HASH_KEY("BLIP_STYLE_FRIENDLY"), ped);
            if (_blip != 0) { MAP._SET_BLIP_NAME(_blip, $"{_name} (bodyguard)"); Blips.Note(_blip); }
            TryHorse();
            _lastTask = _lastGuard = _lastSeat = _lastFight = 0; _lastHealth = -1; _combatOn = true;
            CoopScript.Say($"{_name} signs on: he'll follow and fight for you.");
            CoopScript.Log($"bodyguard: hired {_model:X8} ({ped}) '{_name}' {kit.longGun}/{kit.sidearm}");
        }

        void SetUp(int ped, (string sidearm, string longGun) kit)
        {
            int group = PLAYER.GET_PLAYER_GROUP(PLAYER.PLAYER_ID());
            PED.SET_PED_RELATIONSHIP_GROUP_HASH(ped, MISC.GET_HASH_KEY("PLAYER"));
            PED.SET_PED_AS_GROUP_MEMBER(ped, group);
            PED.SET_PED_CAN_BE_KNOCKED_OFF_VEHICLE(ped, 1);
            PED.SET_PED_CONFIG_FLAG(ped, 53, true);   // PCF_DontEnterVehiclesInPlayersGroup: no wagon, boat or train seat
            PED.SET_PED_ACCURACY(ped, 35);
            PED.SET_PED_COMBAT_ATTRIBUTES(ped, 5, true);   // CA_CAN_FIGHT_ARMED_PEDS_WHEN_NOT_ARMED
            PED.SET_PED_COMBAT_ATTRIBUTES(ped, 46, true);  // CA_ALWAYS_FIGHT
            PED.SET_PED_KEEP_TASK(ped, true);
            ENTITY.SET_ENTITY_MAX_HEALTH(ped, 250);   // the player's own 250: a hired gun shouldn't fold to two shots
            ENTITY.SET_ENTITY_HEALTH(ped, 250, 0);
            WEAPON.SET_PED_DROPS_WEAPONS_WHEN_DEAD(ped, false);
            // A random kit per hire (asked for, 5 Dec): knife, one sidearm, one strong long gun. The long gun is the
            // one in his hands: he was reaching for the revolver too often (the author, 4 Dec).
            _sidearm = MISC.GET_HASH_KEY(kit.sidearm);
            _longGun = MISC.GET_HASH_KEY(kit.longGun);
            Give(ped, MISC.GET_HASH_KEY(BodyguardRules.Knife));
            Give(ped, _sidearm);
            Give(ped, _longGun);
            WEAPON.SET_CURRENT_PED_WEAPON(ped, _longGun, true, 0, false, false);
        }

        // The game hands him the sidearm when he mounts and he may reach for it in a fight; back to the long gun on
        // foot, checked every couple of seconds so a deliberate switch is not fought every frame.
        void KeepLongGun(long now)
        {
            if (_longGun == 0 || PED.IS_PED_ON_MOUNT(_ped) || now - _lastWeapon < 2000) return;
            if (Peds.CurrentWeapon(_ped) != _sidearm) return;
            _lastWeapon = now;
            WEAPON.SET_CURRENT_PED_WEAPON(_ped, _longGun, true, 0, false, false);
        }

        static void Give(int ped, uint weapon)
        {
            WEAPON.GIVE_WEAPON_TO_PED(ped, weapon, 100, true, false, 0, false, 0.5f, 1f, 0, true, 0f, false);
            WEAPON.SET_PED_INFINITE_AMMO(ped, true, weapon);
        }

        void TryHorse()
        {
            int myPed = PLAYER.PLAYER_PED_ID();
            Vector3 at = ENTITY.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS(myPed, 2.5f, -2.5f, 0f);
            int horse = Peds.TrySpawn(MISC.GET_HASH_KEY(HorseModel), at, ENTITY.GET_ENTITY_HEADING(myPed));
            if (horse == 0) return;
            _horse = horse;
            // Tack is a shop item, not an outfit: dress the horse directly. The player's saddle pointers stay untouched.
            // Hashes are single-player items from rdr3_discoveries clothes/cloth_hash_names.lua (saddle, blanket,
            // stirrups, saddlebag, bedroll).
            uint[] tack = { 0x20359E53, 0x508B80B9, 0x67AF7302, 0xF0C30271, 0x12F0DF9F };
            foreach (uint item in tack) PED._APPLY_SHOP_ITEM_TO_PED(horse, item, true, false, false);
            PED._UPDATE_PED_VARIATION(horse, true, true, true, true, true);
            CoopScript.Log($"bodyguard: horse {horse}: tack applied");
        }

        void DeleteHorse()
        {
            if (Peds.Exists(_horse)) Peds.Delete(_horse);
            _horse = 0;
        }

        void TickDead(long now)
        {
            if (!_dead)
            {
                _dead = true; _diedAt = now;
                CoopScript.Say($"{_name} is dead.");
                CoopScript.Log("bodyguard: died");
            }
            if (now - _diedAt < DeathCleanupMs) return;
            _cooldownUntil = now + BodyguardRules.RehireCooldownMs;
            Clear();
        }

        void Leave(string why)
        {
            _leaving = true; _leftAt = -1;   // the game clock's now, set on the next tick
            PED.REMOVE_PED_FROM_GROUP(_ped);
            TASK.CLEAR_PED_TASKS_IMMEDIATELY(_ped, true, true);
            TASK.TASK_WANDER_STANDARD(_ped, 0f, 0);
            Blips.Remove(ref _blip);
            DeleteHorse();
            CoopScript.Say($"{_name} heads off.");
            CoopScript.Log("bodyguard: leaving: " + why);
        }

        void TickLeaving(long now)
        {
            if (!Peds.Exists(_ped)) { _ped = 0; _leaving = false; return; }
            if (_leftAt < 0) _leftAt = now;
            float far = Peds.Position(_ped).DistanceTo(Peds.Position(PLAYER.PLAYER_PED_ID()));
            if (far > BodyguardRules.GoneDistance && !ENTITY.IS_ENTITY_ON_SCREEN(_ped)
                || now - _leftAt > BodyguardRules.WalkAwayMs)
            {
                CoopScript.Log("bodyguard: gone");
                Clear();
            }
        }

        void TickOrder(long now)
        {
            int group = PLAYER.GET_PLAYER_GROUP(PLAYER.PLAYER_ID());
            if (_order != BodyguardOrder.Hold && !PED.IS_PED_ON_MOUNT(_ped)
                && !PED.IS_PED_GROUP_MEMBER(_ped, group, false))
                PED.SET_PED_AS_GROUP_MEMBER(_ped, group);   // the game's follow and combat data live in the group

            bool fighting = TickAttackMine(now) || TickFight(now);
            KeepLongGun(now);
            switch (_order)
            {
                case BodyguardOrder.Mount:
                    if (!Peds.Exists(_horse)) { CoopScript.Say("Your bodyguard has no horse."); Order(BodyguardOrder.Follow); return; }
                    if (!PED.IS_PED_ON_MOUNT(_ped) && now - _lastMount > 1500)
                    {
                        _lastMount = now;
                        TASK.TASK_MOUNT_ANIMAL(_ped, _horse, -1, -1, 2f, 0, 0, 0);
                    }
                    if (!fighting) Follow(3f, now);
                    break;
                case BodyguardOrder.Hold:
                    if (!fighting && !PED.IS_PED_IN_COMBAT(_ped, 0) && now - _lastGuard > 5000)
                    {
                        _lastGuard = now;
                        TASK.TASK_GUARD_CURRENT_POSITION(_ped, 4f, 8f, false);
                    }
                    break;
                case BodyguardOrder.Attack:
                    if (!Peds.Exists(_target) || ENTITY.IS_ENTITY_DEAD(_target)) { Order(BodyguardOrder.Follow); return; }
                    if (now >= _dismountUntil && !PED.IS_PED_IN_COMBAT(_ped, _target)) TASK.TASK_COMBAT_PED(_ped, _target, 0, 16);
                    break;
                default:
                    if (!fighting) Follow(_order == BodyguardOrder.Close ? 2f : 3.5f, now);
                    break;
            }
        }

        // He rides when we ride, and steps down when we do (asked for by the author, 4 Dec). A task walks him onto
        // the horse, so he doesn't blink into the saddle; the horse is brought to him first if it wandered.
        // Getting off takes a window: a fight order issued in the same tick replaces the dismount task and leaves him
        // in the saddle, so the dismount is re-asked until he is down (the author, 5 Dec).
        void TickRide(int myPed, long now)
        {
            bool meOn = PED.IS_PED_ON_MOUNT(myPed);
            bool himOn = PED.IS_PED_ON_MOUNT(_ped);
            if (himOn) _mountingUntil = 0; else _dismountUntil = 0;
            if (meOn) _dismountUntil = 0;   // back in the saddle: the mount path owns him again
            if (meOn != _wasMounted)
            {
                _wasMounted = meOn;
                if (meOn)
                {
                    if (!Peds.Exists(_horse) || _order == BodyguardOrder.Hold) return;
                    if (Peds.Position(_horse).DistanceTo(Peds.Position(_ped)) > 6f)
                        ENTITY.SET_ENTITY_COORDS(_horse, ENTITY.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS(_ped, 1.8f, -1.8f, 0f), false, false, false, true);
                    _mountingUntil = now + 8000;
                    _lastMount = 0;
                }
                else if (himOn)
                {
                    _dismountUntil = now + 8000;
                    _lastMount = 0;
                }
            }
            if (meOn && !himOn && _order != BodyguardOrder.Hold && Peds.Exists(_horse) && now < _mountingUntil)
            {
                if (now - _lastMount > 1500)   // re-issued while he walks up, not every frame
                {
                    _lastMount = now;
                    TASK.TASK_MOUNT_ANIMAL(_ped, _horse, -1, -1, 2f, 0, 0, 0);
                }
                return;
            }
            if (!meOn && himOn && now < _dismountUntil && now - _lastMount > 1500)
            {
                _lastMount = now;
                TASK.TASK_DISMOUNT_ANIMAL(_ped, 0, 0, 0, 0, 0);
            }
        }

        // The man we shoot is his too, without an order: aimed at or locked on, then fired on.
        bool TickAttackMine(long now)
        {
            if (!_hold.MayEngage || now < _dismountUntil) return false;   // let him get off the horse first
            int myPed = PLAYER.PLAYER_PED_ID();
            bool attacking = PED.IS_PED_SHOOTING(myPed) || PED.IS_PED_IN_MELEE_COMBAT(myPed);
            int target = PlayerTarget();
            if (!attacking || target == 0 || target == _ped || !Peds.Exists(target)
                || ENTITY.IS_ENTITY_DEAD(target) || !PED.IS_PED_HUMAN(target))
            {
                if (target == 0 || !Peds.Exists(target) || ENTITY.IS_ENTITY_DEAD(target)) _myTarget = 0;
                return false;
            }
            if (target == _myTarget || !MayTarget(target)) return false;
            _myTarget = target;
            TASK.TASK_COMBAT_PED(_ped, target, 0, 16);
            _engagedUntil = now + 3000;
            CoopScript.Log($"bodyguard: joining in against {target}");
            return true;
        }

        static unsafe int PlayerTarget()
        {
            int entity = 0;
            if (PLAYER.GET_PLAYER_TARGET_ENTITY(PLAYER.PLAYER_ID(), &entity) && entity != 0) return entity;
            return AimedAt();
        }

        // The group alone doesn't make him defend us (seen in game, 4 Dec: it stood by while we were shot), so:
        // anyone near who fights us or aims at us is his fight. Attack orders pick their own man.
        bool TickFight(long now)
        {
            if (_order == BodyguardOrder.Attack || !_hold.MayEngage || PED.IS_PED_IN_COMBAT(_ped, 0) || now < _dismountUntil) return false;
            if (now - _lastFight < TaskEveryMs) return false;
            _lastFight = now;

            int myPed = PLAYER.PLAYER_PED_ID();
            foreach (int h in EntityScan.Peds(new[] { Peds.Position(myPed) }, 40f))
            {
                if (h == myPed || h == _ped || !Peds.Exists(h) || ENTITY.IS_ENTITY_DEAD(h) || !PED.IS_PED_HUMAN(h)) continue;
                if (PED.GET_CURRENT_TARGET_FOR_PED(h) != myPed && !PED.IS_PED_IN_COMBAT(h, myPed)) continue;
                if (Peds.Ours.Contains(h) || !MayTarget(h)) continue;
                TASK.TASK_COMBAT_PED(_ped, h, 0, 16);
                _engagedUntil = now + 3000;   // the follow order waits: issued in the same tick, it would cancel this
                if (h != _loggedFightTarget || now - _loggedFightAt > 10000)
                {
                    _loggedFightTarget = h; _loggedFightAt = now;
                    CoopScript.Log($"bodyguard: engaging {h}, who is fighting the player");
                }
                return true;
            }
            return false;
        }

        void Follow(float offset, long now)
        {
            if (now < _mountingUntil) return;   // walking up to his horse: a follow order would call him off
            if (now < _dismountUntil) return;   // getting off: a follow order would leave him in the saddle
            if (now < _engagedUntil) return;   // a combat order was just given: follow would cancel it
            if (PED.IS_PED_IN_COMBAT(_ped, 0)) return;   // mid-fight: don't reset the combat task
            if (now - _lastTask < TaskEveryMs) return;
            _lastTask = now;
            TASK.TASK_FOLLOW_TO_OFFSET_OF_ENTITY(_ped, PLAYER.PLAYER_PED_ID(), new Vector3(0f, -offset, 0f), 2f, -1, 1.5f, true, false, false, true, false, false);
        }

        void TickSeats(long now)
        {
            if (now - _lastSeat < SeatCheckMs) return;
            _lastSeat = now;
            int vehicle = Peds.VehicleOf(_ped);
            if (vehicle == 0 || PED.IS_PED_ON_MOUNT(_ped)) return;
            Vector3 at = ENTITY.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS(vehicle, 2.5f, 0f, 0f);
            ENTITY.SET_ENTITY_COORDS(_ped, at, false, false, false, true);
            CoopScript.Log("bodyguard: pulled out of a seat");
        }

        // Story missions: no opening fire until the player does, and never at a mission ally (its own fire only; a
        // cutscene or a load is left to the game). net48 has no mission map, so only the friendly guess applies there.
        void TickMission(long now)
        {
            int myPed = PLAYER.PLAYER_PED_ID();
            int health = ENTITY.GET_ENTITY_HEALTH(myPed);
            bool hurt = _lastHealth >= 0 && health < _lastHealth;
            _lastHealth = health;
            bool inMission = MissionProbe.StoryMission;
            _hold.Update(inMission, PED.IS_PED_SHOOTING(myPed) || hurt || PED.IS_PED_IN_COMBAT(myPed, 0));

            bool mayFight = _hold.MayEngage;
            if (mayFight != _combatOn)
            {
                _combatOn = mayFight;
                PED.SET_PED_COMBAT_ATTRIBUTES(_ped, 5, mayFight);
                PED.SET_PED_COMBAT_ATTRIBUTES(_ped, 46, mayFight);   // CA_ALWAYS_FIGHT: off = it won't start ones
                CoopScript.Log($"bodyguard: {(mayFight ? "free to open fire" : "holding fire until you start the fight")}");
            }
            if (!inMission) return;

            int target = _order == BodyguardOrder.Attack ? _target : PED.GET_CURRENT_TARGET_FOR_PED(_ped);
            if (target != 0 && Peds.Exists(target) && !MayTarget(target))
            {
                TASK.CLEAR_PED_TASKS(_ped, false, true);
                Order(BodyguardOrder.Follow);
                CoopScript.Log($"bodyguard: stopped firing on {target}: a mission ally");
                return;
            }
            if (!mayFight && PED.IS_PED_IN_COMBAT(_ped, 0))
            {
                TASK.CLEAR_PED_TASKS(_ped, false, true);
                Order(_order);
            }
        }

        // The friendly guess only guards a story mission's people. Outside one, whoever you point at is fair game:
        // a lawman or a stranger is your call, not the mod's.
        bool MayTarget(int ped) =>
            BodyguardRules.MayTarget(MissionRoles.Side(ped), MissionProbe.StoryMission
                && OwnedWorld.MissionAlly(ped, PLAYER.PLAYER_PED_ID(), PED.IS_PED_IN_COMBAT(ped, PLAYER.PLAYER_PED_ID()), out _));

        void Order(BodyguardOrder order)
        {
            _order = order;
            if (order != BodyguardOrder.Attack) _target = 0;   // an Attack re-asserted in a mission keeps its man
            _lastTask = 0; _lastGuard = 0;
            if (order == BodyguardOrder.Hold)
            {
                TASK.CLEAR_PED_TASKS(_ped, false, true);
                TASK.TASK_GUARD_CURRENT_POSITION(_ped, 4f, 8f, false);
            }
        }

        // His tag over his head, drawn like a partner's (src/Mod/NameTags.cs), never in a cutscene or at a card table.
        public void Draw(bool menusOpen)
        {
            if (!Visuals.Names || TableGames.Busy || Cutscenes.Playing || !Exists || _dead || _leaving) return;
            if (PLAYER.PLAYER_PED_ID() == 0) return;
            NameTags.DrawExtra(_ped, _name, Peds.Position(PLAYER.PLAYER_PED_ID()), menusOpen);
        }

        // The commands list (src/Mod/PickList.cs): one row per order, the same list the key opens.
        void Open()
        {
            if (!Peds.Exists(_ped)) return;
            PickList.Open("BODYGUARD", new List<(string, Action)>
            {
                ("Follow me", () => Order(BodyguardOrder.Follow)),
                ("Hold this spot", () => Order(BodyguardOrder.Hold)),
                ("Attack my target", Attack),
                ("Stay close", () => Order(BodyguardOrder.Close)),
                (PED.IS_PED_ON_MOUNT(_ped) ? "Get down" : "Mount up", () => Order(BodyguardOrder.Mount)),
                ("Dismiss", () => Leave("dismissed")),
            }, null, $"{_name}: aim at someone, then pick Attack my target (up to 20 s after you aim).");
        }

        void Attack()
        {
            int target = AimedAt();
            if (target == 0 && _now - _lastAimMs <= 20000 && Peds.Exists(_lastAim)
                && Peds.Position(_lastAim).DistanceTo(Peds.Position(PLAYER.PLAYER_PED_ID())) <= 80f)
                target = _lastAim;   // aimed at before the menu opened
            if (target == 0 || !Peds.Exists(target) || ENTITY.IS_ENTITY_DEAD(target)) { CoopScript.Say("Aim at someone first, then pick this."); return; }
            if (!MayTarget(target)) { CoopScript.Say("Your bodyguard won't shoot them."); return; }
            Order(BodyguardOrder.Attack);
            _target = target;
            TASK.TASK_COMBAT_PED(_ped, _target, 0, 16);
        }

        static unsafe int AimedAt()
        {
            int entity = 0;
            return PLAYER.GET_ENTITY_PLAYER_IS_FREE_AIMING_AT(PLAYER.PLAYER_ID(), &entity) ? entity : 0;
        }
    }
}
