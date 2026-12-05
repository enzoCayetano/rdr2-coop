// One automatic move to the host (the party fetching us, after the host's scene, after the story restore):
// fade to black, freeze the mover, wait for the ground at the host to load, put them down, fade back in.
// Every move goes through here so all of them get the same wait: the merged party MoveTo landed with no
// collision wait on the restore and after-scene paths, so a guest could drop onto unloaded ground (5 Dec).
using RDR2;
using RDR2.Math;
using RDR2.Native;
using RDR2Coop.Net;

namespace RDR2Coop.Mod
{
    static class HostMove
    {
        const float GuarmaY = -4500f;

        static int _mover;
        static Vector3 _landHost, _target;
        static float _landHeading;
        static byte _landSlot;
        static long _sinceMs;
        static string _note;
        static bool _inGuarmaZone;

        public static bool Busy { get; private set; }
        /// <summary>A guest's own story mission is ending: never move them meanwhile (CoopScript.OwnMissionWarning).</summary>
        public static bool Held { get; set; }

        public static void Start(PlayerState host, byte slot, long now, string note = null)
        {
            if (Busy || Held) return;
            var me = Game.Player.Character;
            if (me == null || !me.Exists()) return;
            var hostAt = CoopScript.ToGame(host.Position);
            _landHost = hostAt; _landHeading = host.Heading; _landSlot = slot;
            var at = Target(host, slot);
            _target = at;
            EnsureWorldZone(at);
            STREAMING.REQUEST_COLLISION_AT_COORD(at);
            int mover = RideDouble.Mover(me);
            if (LandingSpot.Land(mover, hostAt, host.Heading, slot, "party"))   // the ground is there already: no wait
            {
                CAM.DO_SCREEN_FADE_IN(800);
                if (!string.IsNullOrEmpty(note)) CoopScript.Say(note);
                return;
            }
            CAM.DO_SCREEN_FADE_OUT(300);
            ENTITY.SET_ENTITY_COORDS(mover, at, false, false, false, false);
            ENTITY.FREEZE_ENTITY_POSITION(mover, true);
            ENTITY.SET_ENTITY_INVINCIBLE(me.Handle, true);
            _mover = mover; _sinceMs = now; _note = note;
            Busy = true;
            CoopScript.Log($"party: moved next to the host at {Peds.Position(mover)}: waiting for the ground there to load");
        }

        // Every frame, before anything that may end the session: a lost link must not strand us frozen behind black.
        public static void Tick(long now)
        {
            if (!Busy) return;
            var me = Game.Player.Character;
            if (me == null || !me.Exists() || me.IsDead || !Peds.Exists(_mover)) { Release(); return; }
            bool collision = ENTITY.HAS_COLLISION_LOADED_AROUND_ENTITY(_mover);
            Vector3? floor = collision ? (LandingSpot.Near(_landHost, _landHeading, _landSlot, _mover) ?? Ground(_target)) : null;
            switch (LandingWait.Next(now - _sinceMs, collision, floor.HasValue))
            {
                case LandingStep.Land:
                    if (LandingSpot.Near(_landHost, _landHeading, _landSlot, _mover) is Vector3 spot)
                        ENTITY.SET_ENTITY_COORDS(_mover, spot + new Vector3(0f, 0f, 0.5f), false, false, false, false);
                    else SnapToGround(_mover, _target);
                    CoopScript.Log($"party: landed after waiting {now - _sinceMs} ms for the ground");
                    Release();
                    return;
                case LandingStep.GiveUp:
                    CoopScript.Log($"party: no clear floor at the host after {now - _sinceMs} ms (collision {(collision ? "loaded" : "still missing")}): let go where we are");
                    Release();
                    return;
            }
        }

        public static void Abort() { if (Busy) Release(); }

        static void Release()
        {
            Busy = false;
            var me = Game.Player.Character;
            if (Peds.Exists(_mover)) ENTITY.FREEZE_ENTITY_POSITION(_mover, false);
            if (me != null && me.Exists())
            {
                ENTITY.SET_ENTITY_INVINCIBLE(me.Handle, DownState.MeDown);   // down keeps its own hold on us
                PLAYER.SET_PLAYER_CONTROL(Game.Player.Handle, true, 0, false);
            }
            _mover = 0;
            CAM.DO_SCREEN_FADE_IN(800);
            if (!string.IsNullOrEmpty(_note)) CoopScript.Say(_note);
            _note = null;
        }

        static Vector3 Target(PlayerState host, byte slot) =>
            CoopScript.ToGame(Landing.At(host.Position, host.Heading, (slot == 0 ? 0f : ((slot % 3) - 1) * 2f, -2.5f)));

        static unsafe Vector3? Ground(Vector3 at)
        {
            float z = 0f;
            // From a little above the spot, not 20 m: that found the highest surface (a roof, a tree, a shelf).
            if (!MISC.GET_GROUND_Z_FOR_3D_COORD(at.X, at.Y, at.Z + 1f, &z, false)) return null;
            return new Vector3(at.X, at.Y, z);
        }

        static unsafe void SnapToGround(int mover, Vector3 target)
        {
            float gz = 0f;
            if (MISC.GET_GROUND_Z_FOR_3D_COORD(target.X, target.Y, target.Z + 1f, &gz, false))
            {
                var cur = Peds.Position(mover);
                if (cur.Z < gz - 0.5f || System.Math.Abs(cur.Z - gz) > 5f)
                    ENTITY.SET_ENTITY_COORDS(mover, new Vector3(target.X, target.Y, gz + 0.5f), false, false, false, false);
            }
        }

        static void EnsureWorldZone(Vector3 target)
        {
            bool guarma = target.Y < GuarmaY;
            int wantWater = guarma ? 1 : 0;
            if (guarma == _inGuarmaZone && WATER._GET_WORLD_WATER_TYPE() == wantWater) return;
            _inGuarmaZone = guarma;
            STREAMING._SET_GUARMA_WORLDHORIZON_ACTIVE(guarma);
            WATER._SET_WORLD_WATER_TYPE(wantWater);
            CoopScript.Log($"party: switched world zone to {(guarma ? "Guarma" : "mainland")}");
        }
    }
}
