// A crime's lawmen pop up right behind you when the game's dispatch spawns them close. Outside story
// missions, push dispatch's spawn ring out so the same responders appear further off and ride in; inside
// one, give the game its own settings back (story missions stage their own law).
// shortcut: these are GTA V natives. If RDR2's dispatch ignores them, lawmen still appear close and the
// "first seen at" log says so; moving close spawns back down the road would be the next step.
using System.Collections.Generic;
using RDR2;
using RDR2.Native;
using RDR2Coop.Net;

namespace RDR2Coop.Mod
{
    sealed class LawSpawn
    {
        readonly HashSet<int> _seen = new HashSet<int>();   // lawmen already logged
        bool _active;
        long _scanMs = -60000;

        // Every frame, with or without a session: the law and its dispatch are the game's own either way.
        public void Tick(long now)
        {
            bool mission = MissionProbe.StoryMission || MissionProbe.InMissionScene;
            bool active = LawSpawnRules.Active(Sync.LawRidesIn, MissionProbe.StoryMission, MissionProbe.InMissionScene);
            if (active != _active)
            {
                _active = active;
                if (active) Apply(true);
                else Reset(mission ? "a mission runs its own law: the game's spawn distances are back"
                                   : "switched off: the game's spawn distances are back");
                return;
            }
            if (!active) return;
            Apply(false);   // every frame: the game may put its own settings back, and this costs three calls
            if (now - _scanMs < 500) return;
            _scanMs = now;
            int me = PLAYER.PLAYER_PED_ID();
            if (me == 0) return;
            var at = Peds.Position(me);
            if (_seen.Count > 64) _seen.Clear();   // a gang's worth of lawmen: the oldest are done
            foreach (int ped in EntityScan.Peds(new[] { at }, 300f))
            {
                if (ped == me || !LawSync.IsLawman(ped) || !_seen.Add(ped)) continue;
                float d = Peds.Position(ped).DistanceTo(at);
                bool mounted = PED.IS_PED_ON_MOUNT(ped) || PED.IS_PED_IN_ANY_VEHICLE(ped, false);
                CoopScript.Log($"law spawn: lawman first seen at {d:0} m, {(mounted ? "mounted" : "on foot")}"
                    + (LawSpawnRules.AppearedClose(d) ? ", too close" : ""));
            }
        }

        void Apply(bool say)
        {
            MISC._SET_DISPATCH_MIN_SPAWN_DISTANCE(LawSpawnRules.MinMetres);
            MISC.SET_DISPATCH_IDEAL_SPAWN_DISTANCE(LawSpawnRules.IdealMetres);
            MISC._SET_DISPATCH_MAX_SPAWN_DISTANCE(LawSpawnRules.MaxMetres);
            if (say) CoopScript.Log("law spawn: lawmen answering a crime appear 80-250 m out (ideal 150) and ride in");
        }

        /// <summary>Puts the game's own spawn distances back; the line says why.</summary>
        public void Reset(string why)
        {
            MISC._RESET_DISPATCH_MIN_SPAWN_DISTANCE();
            MISC.RESET_DISPATCH_IDEAL_SPAWN_DISTANCE();
            MISC._RESET_DISPATCH_MAX_SPAWN_DISTANCE();
            _active = false;
            _seen.Clear();
            CoopScript.Log("law spawn: " + why);
        }
    }
}
