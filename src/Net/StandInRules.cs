// Is a partner's stand-in the one we should be steering, or must it be made again? A load, a story swap or a
// teleport can leave the handle non-null with the entity gone; the respawn test used to look only for a missing
// stand-in and a changed model, so the game's own removal left the partner invisible until they left our range
// (review of 5 Dec). Pure so the tests can run it.
namespace RDR2Coop.Net
{
    public static class StandInRules
    {
        /// <summary>True when the stand-in must be spawned: none, no longer in the game, or another model.</summary>
        public static bool NeedsRebuild(bool hasPuppet, bool exists, uint model, uint wanted) =>
            !hasPuppet || !exists || model != wanted;
    }
}
