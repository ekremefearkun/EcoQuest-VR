namespace Denizinyeri.Menu
{
    /// <summary>
    /// Persistent tutorial state, stored through the same <see cref="MenuSettings.Store"/>
    /// (PlayerPrefs in game, memory in tests) as settings and level progress.
    ///  - The welcome prompt is offered only until the player answers it once (play or skip).
    ///  - Completing the tutorial is remembered separately.
    ///  - The main menu can request a replay; the first level consumes that request on load.
    /// </summary>
    public static class TutorialProgress
    {
        private const string Prefix = "Denizinyeri.Tutorial.";
        private const string OfferedKey = Prefix + "Offered";
        private const string CompletedKey = Prefix + "Completed";
        private const string ReplayKey = Prefix + "ReplayRequested";

        public static bool HasBeenOffered => MenuSettings.Store.GetInt(OfferedKey, 0) != 0;
        public static bool IsCompleted => MenuSettings.Store.GetInt(CompletedKey, 0) != 0;
        public static bool IsReplayRequested => MenuSettings.Store.GetInt(ReplayKey, 0) != 0;

        /// <summary>First-time players get the welcome prompt; anyone who answered it does not.</summary>
        public static bool ShouldOfferOnEntry => !HasBeenOffered;

        public static void MarkOffered() => Set(OfferedKey, true);

        public static void MarkCompleted()
        {
            MenuSettings.Store.SetInt(OfferedKey, 1);
            Set(CompletedKey, true);
        }

        /// <summary>Main menu "replay tutorial": the next first-level load starts it directly.</summary>
        public static void RequestReplay() => Set(ReplayKey, true);

        /// <summary>Returns true once per replay request and clears it.</summary>
        public static bool ConsumeReplayRequest()
        {
            if (!IsReplayRequested)
                return false;
            Set(ReplayKey, false);
            return true;
        }

        public static void Reset()
        {
            MenuSettings.Store.DeleteKey(OfferedKey);
            MenuSettings.Store.DeleteKey(CompletedKey);
            MenuSettings.Store.DeleteKey(ReplayKey);
            MenuSettings.Store.Save();
        }

        private static void Set(string key, bool value)
        {
            MenuSettings.Store.SetInt(key, value ? 1 : 0);
            MenuSettings.Store.Save();
        }
    }
}
