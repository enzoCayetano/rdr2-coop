// A partner's everyday actions on our screen (0.10.0, [Visuals] Actions): their item use is sent whole (the item
// and the game's step of it) and run on their stand-in, so the game plays its own animation for eating, drinking,
// smoking or the journal. Looting and skinning are only detected: the game's loot dictionaries play nothing on a
// player ped through TASK_PLAY_ANIM (tried 5 Dec: mech_pickup@loot_body@*, mech_skin@duck@carcass_loot), and the
// real loot task would loot our copy of a body for real. See FORK.md.
using RDR2.Native;
using RDR2Coop.Net;

namespace RDR2Coop.Mod
{
    static class PartnerActions
    {
        /// <summary>What they are doing now, for the status report: an item use, else looting or skinning.</summary>
        public static void Capture(int ped, ref PlayerState s)
        {
            if (TASK.IS_PED_RUNNING_TASK_ITEM_INTERACTION(ped))
            {
                s.Act = PartnerAct.Item;
                s.ActItem = TASK.GET_ITEM_INTERACTION_ITEM_ID(ped);
                s.ActState = TASK.GET_ITEM_INTERACTION_STATE(ped);
                return;
            }
            foreach (int t in PartnerAction.LootTasks)
                if (TASK.GET_IS_TASK_ACTIVE(ped, t)) { s.Act = PartnerAct.Loot; return; }
        }

        /// <summary>Their item use on the stand-in, once per item and step. True while it is theirs to play, so the
        /// caller gives no other order. On foot only: a rider's stand-in is steered by its horse.</summary>
        public static bool Play(int ped, PlayerState s, ref uint item, ref uint state)
        {
            if (s.Act != PartnerAct.Item) { item = state = 0; return false; }
            if (s.ActItem != item || s.ActState != state)
            {
                item = s.ActItem; state = s.ActState;
                if (s.ActItem != 0) TASK.START_TASK_ITEM_INTERACTION(ped, s.ActItem, s.ActState, 1, 0, -1f);
            }
            return true;
        }
    }
}
