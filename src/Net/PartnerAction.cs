// What a partner is doing that the pose flags don't cover (0.10.0, src/Mod/PartnerActions.cs): an item use,
// passed on whole so the game plays its own eating, drinking or smoking animation, and looting or skinning, which
// are one kind because both are the same crouch over a body or an animal. Task numbers from eTaskType, 1491.50
// (github.com/Halen84/RDR3-Native-Flags-And-Enums; 470 and 471 seen in game 5 Dec 2026).
namespace RDR2Coop.Net
{
    public enum PartnerAct : byte { None = 0, Item = 1, Loot = 2 }

    public static class PartnerAction
    {
        public const int ItemTask = 470;        // TASK_ITEM_INTERACTION, active with the state task below
        public const int ItemStateTask = 471;   // TASK_ITEM_INTERACTION_STATE
        // The loot family: a body (alive or dead), a container, a saddlebag, a carcass being skinned, a vehicle.
        public static readonly int[] LootTasks = { 442, 443, 444, 445, 446, 447, 462, 463, 466, 467 };

        public static bool IsLoot(int task)
        {
            for (int i = 0; i < LootTasks.Length; i++) if (LootTasks[i] == task) return true;
            return false;
        }
    }
}
