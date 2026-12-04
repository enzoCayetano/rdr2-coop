// The mission leash on our own screen (the rules: src/Net/Leash.cs). In someone's story mission, going too far
// from the host is warned and then held: only ever our own player or the horse we ride, never the host, the
// copied NPCs or other players' stand-ins.
using RDR2;
using RDR2.Math;
using RDR2.Native;
using RDR2Coop.Net;

namespace RDR2Coop.Mod
{
    sealed class MissionLeash
    {
        readonly Leash _rules = new Leash();
        // Spike (plan task 2): a point where the leash was switched on, set by the test bridge.
        public static bool TestOn;
        public static Vec3 TestPoint;
        static long _lastLog;
        static float _max;

        static readonly uint[] MoveAway = { (uint)eInputType.MoveUpOnly, (uint)eInputType.MoveUD, (uint)eInputType.HorseMoveUpOnly, (uint)eInputType.HorseMoveUD };
        bool _held;

        /// <summary>Each tick: the zone for this distance from the host, and whether the leash is armed.</summary>
        public LeashZone Tick(bool on, float distance) => _rules.Tick(on, distance);

        /// <summary>Applies the leash to our own player round this point. Every frame.</summary>
        public void Apply(Vec3 host, float distance, LeashZone zone)
        {
            int me = PLAYER.PLAYER_PED_ID();
            bool vehicle = PED.IS_PED_IN_ANY_VEHICLE(me, false);
            if (zone != LeashZone.Stop || vehicle)
            {
                // Only the stop acts (the warnings are Feed's). A driven vehicle keeps warnings only: the spike
                // couldn't hold a coach in its seat to see it stop safely, and its 300 m prompt still applies.
                if (_held && !vehicle) PED.SET_PED_MAX_MOVE_BLEND_RATIO(PED.IS_PED_ON_MOUNT(me) ? PED.GET_MOUNT(me) : me, 3f);
                _held = false;
                return;
            }
            int mover = PED.IS_PED_ON_MOUNT(me) ? PED.GET_MOUNT(me) : me;
            var ped = Game.Player.Character;
            float dx = ped.Position.X - host.X, dy = ped.Position.Y - host.Y;
            float len = (float)System.Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.1f) return;
            var fwd = ped.ForwardVector;
            bool away = (fwd.X * dx + fwd.Y * dy) / len > 0.2f;   // facing the way we're too far in
            // Spike F (plan task 2, measured): writing the velocity or the coordinates did nothing or launched us;
            // the game's own max move ratio at 0 stops us dead, and blocking the forward controls keeps a horse from
            // creeping. Nothing is applied while we face the host, so turning round and going back is free.
            PED.SET_PED_MAX_MOVE_BLEND_RATIO(mover, away ? 0f : 3f);   // 3 is the game's own max (sprint)
            if (away) foreach (uint input in MoveAway) PAD.DISABLE_CONTROL_ACTION(0, input, false);
            _held = true;
        }

        /// <summary>Spike only: what the leash sees and does, once a second (the test bridge's "leash here").</summary>
        public static void SpikeLog(float distance, float height, LeashZone zone)
        {
            long now = System.Environment.TickCount;
            if (distance > _max) _max = distance;
            if (now - _lastLog < 1000) return;
            _lastLog = now;
            CoopScript.Log($"leash test: {distance:0.0} m from the point, {height:+0.0;-0.0;0} m high, {zone}, furthest {_max:0.0}");
        }

        /// <summary>Spike only: a new test point starts a new measurement.</summary>
        public static void SpikeReset()
        {
            _max = 0;
            _lastLog = 0;
        }
    }
}
