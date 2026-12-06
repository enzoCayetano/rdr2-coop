// The law's dispatch decides where its units appear. Spawned close, they pop up right behind you; spawned
// further out, the same riders come in from down the road. Story missions stage their own law, so they keep
// the game's settings.
namespace RDR2Coop.Net
{
    static class LawSpawnRules
    {
        public const float MinMetres = 80f, IdealMetres = 150f, MaxMetres = 250f;
        public const int ReapplyMs = 5000;   // the game may put its own settings back (a script, a reload)
        public const float CloseMetres = 40f;

        public static bool Active(bool enabled, bool storyMission, bool inMissionScene) =>
            enabled && !storyMission && !inMissionScene;

        public static bool ShouldReapply(long now, long lastAppliedMs) => now - lastAppliedMs >= ReapplyMs;

        public static bool AppearedClose(float firstSeenMetres) => firstSeenMetres < CloseMetres;
    }
}
