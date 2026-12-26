using System;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;

namespace RTSmartQuicksaves
{
    public static class Main
    {
        private static UnityModManager.ModEntry s_Entry;
        private static Harmony s_Harmony;

        private static float s_NextCount;
        private static int s_Count = -1;

        internal static Settings Settings { get; private set; } = new Settings();
        internal static bool Enabled { get; private set; }

        /// <summary>
        /// The mod is switched on but does not fit this game version: quicksaves work as without
        /// it, and the player is told on screen.
        /// </summary>
        internal static bool Broken { get; private set; }

        private const string BrokenText = "Smart Quicksaves does not work with this game version. "
            + "Old quicksaves are no longer removed. Once 25 exist, each new one overwrites the oldest. "
            + "Make manual saves for anything you want to keep.";

#if RQS_TEST
        // Test build only (-p:DefineConstants=RQS_TEST): force each failure to see its warning.
        internal static bool TestMissingHook;
        internal static bool TestFailPruning;
#endif

        private static bool s_BrokenShown;
        private static float s_BrokenShowAt = -1f;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            s_Entry = modEntry;
            Settings = UnityModManager.ModSettings.Load<Settings>(modEntry);
            Settings.Clamp();

            modEntry.OnToggle = OnToggle;
            modEntry.OnGUI = OnGUI;
            modEntry.OnUpdate = OnUpdate;
            modEntry.OnSaveGUI = entry =>
            {
                Settings.Save(entry);
                if (Enabled)
                {
                    GameSlots.Ensure();
                }
            };
            modEntry.OnUnload = entry =>
            {
                Stop();
                return true;
            };
            return true;
        }

        /// <summary>False makes Unity Mod Manager show the mod as not active.</summary>
        private static bool OnToggle(UnityModManager.ModEntry entry, bool enable)
        {
            if (enable)
            {
                return Start();
            }
            Stop();
            return true;
        }

        private static bool Start()
        {
            if (Enabled)
            {
                return true;
            }
            Keeper.Reset();
            s_Harmony = new Harmony(s_Entry.Info.Id);
            try
            {
                Patches.Install(s_Harmony);
            }
            catch (Exception e)
            {
                LogException("Does not fit this game version. Quicksaves work as without the mod", e);
                Stop();
                // Stay switched on, only to keep the game's slots setting raised and to warn.
                Broken = true;
                s_BrokenShown = false;
                s_Harmony = new Harmony(s_Entry.Info.Id);
                Patches.InstallWarningOnly(s_Harmony);
                GameSlots.Ensure();
                return true;
            }
            Enabled = true;
            GameSlots.Ensure(); // does nothing if the game's settings are not loaded yet
            return true;
        }

        private static void Stop()
        {
            Enabled = false;
            Broken = false;
            s_Harmony?.UnpatchAll(s_Harmony.Id);
            s_Harmony = null;
        }

        /// <summary>Shows the warning: after each quicksave, and once a few seconds into a game.</summary>
        internal static void WarnBroken()
        {
            if (Broken)
            {
                GameSlots.Ensure();
                Keeper.Show(BrokenText);
                s_BrokenShown = true;
            }
        }

        /// <summary>
        /// The hooks are in place but deleting the surplus failed: say so on screen. New slots
        /// have stopped (see Keeper), and work again as soon as pruning does.
        /// </summary>
        internal static void WarnPruningFailed()
        {
            Keeper.Show("Smart Quicksaves could not remove old quicksaves and has paused. "
                + "Once 25 exist, each new one overwrites the oldest. "
                + "Make manual saves for anything you want to keep.");
        }

        /// <summary>
        /// At a quicksave: a few seconds later, so that the game's own "saved" text, which uses
        /// the same place on screen, does not replace the warning at once.
        /// </summary>
        internal static void WarnBrokenSoon()
        {
            s_BrokenShown = false;
            s_BrokenShowAt = Time.unscaledTime + 4f;
        }

        private static void OnUpdate(UnityModManager.ModEntry entry, float dt)
        {
            if (!Broken || s_BrokenShown)
            {
                return;
            }
            try
            {
                bool inGame = Kingmaker.Game.HasInstance && Kingmaker.Game.Instance.CurrentlyLoadedArea != null
                    && !string.IsNullOrEmpty(Kingmaker.Game.Instance.Player?.GameId)
                    && !Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance.IsLoadingInProcess;
                if (!inGame)
                {
                    s_BrokenShowAt = -1f;
                }
                else if (s_BrokenShowAt < 0f)
                {
                    s_BrokenShowAt = Time.unscaledTime + 5f;
                }
                else if (Time.unscaledTime >= s_BrokenShowAt)
                {
                    WarnBroken();
                }
            }
            catch (Exception)
            {
                // Not in a state to tell yet; try again next frame.
            }
        }

        internal static void Log(string text) => s_Entry.Logger.Log(text);

        internal static void LogException(string context, Exception e)
        {
            // UMM's LogException prints only the stack, so say what happened first.
            s_Entry.Logger.Error($"{context}: {e.GetType().Name}: {e.Message}");
            s_Entry.Logger.LogException(e);
        }

        // ---- settings window ----

        private static void OnGUI(UnityModManager.ModEntry entry)
        {
            Settings s = Settings;

#if RQS_TEST
            GUILayout.Label("TEST BUILD. Not for normal play.");
            TestMissingHook = GUILayout.Toggle(TestMissingHook,
                " TEST: pretend the game's save code changed (then switch the mod off and on)");
            TestFailPruning = GUILayout.Toggle(TestFailPruning, " TEST: make removing old quicksaves fail");
            GUILayout.Space(10f);
#endif
            if (Broken)
            {
                GUILayout.Label("NOT WORKING: " + BrokenText);
                GUILayout.Space(10f);
            }

            GUILayout.Label("Every quicksave is a new save. The newest are always kept. Of the older ones, "
                + "only some are kept, spaced out in play time. The rest are deleted after each quicksave.");
            s.NewestToKeep = Slider("Newest to keep", s.NewestToKeep, Settings.MinNewest, Settings.MaxNewest, 1);
            s.OlderToKeep = Slider("Older to keep", s.OlderToKeep, Settings.MinOlder, Settings.MaxOlder, 1);
            // Together at most 25, the most the game's own setting can protect. The newest win.
            s.Clamp();
            GUILayout.Label($"Newest and older together: {s.NewestToKeep + s.OlderToKeep} of at most {Settings.MaxTotal}.");
            s.SpacingMinutes = Slider("Minutes played between older ones", s.SpacingMinutes,
                Settings.MinSpacing, Settings.MaxSpacing, Settings.SpacingStep);

            GUILayout.Space(10f);
            s.ShowMessage = GUILayout.Toggle(s.ShowMessage, " Show how many quicksaves were kept and removed");
            s.LogDetails = GUILayout.Toggle(s.LogDetails, " Log each new and deleted quicksave");

            // Change the count only between frames: OnGUI runs several times per frame and must
            // draw the same controls each time.
            if (Event.current.type == EventType.Layout && Time.unscaledTime >= s_NextCount)
            {
                s_NextCount = Time.unscaledTime + 1f;
                s_Count = CountOrUnknown();
            }
            int gameSlots = GameSlots.Current();
            if (gameSlots >= 0)
            {
                GUILayout.Space(10f);
                GUILayout.Label("The game's own \"quicksave slots\" setting is kept at its maximum "
                    + $"(now {gameSlots}). It is not used while this mod works. It protects your quicksaves "
                    + "if the mod stops working or is removed, and it stays raised after removal.");
            }
            if (s_Count >= 0)
            {
                GUILayout.Space(10f);
                GUILayout.Label("Quicksaves of this playthrough: " + s_Count);
            }
        }

        private static int CountOrUnknown()
        {
            try
            {
                return Keeper.CountQuicksaves();
            }
            catch (Exception)
            {
                return -1; // For example while a game is loading. Only a display.
            }
        }

        private static int Slider(string label, int value, int min, int max, int step)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(300f));
            float moved = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(300f));
            GUILayout.Label(value.ToString(), GUILayout.Width(60f));
            GUILayout.EndHorizontal();
            // Only snap when moved, so a value typed into Settings.xml survives.
            return Mathf.Approximately(moved, value) ? value : Mathf.RoundToInt(moved / step) * step;
        }
    }
}
