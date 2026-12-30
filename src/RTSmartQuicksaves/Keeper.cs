using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.WarningNotification;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.Settings;

namespace RTSmartQuicksaves
{
    internal static class Keeper
    {
        private static bool s_SlotErrorLogged;

        /// <summary>
        /// Set while pruning fails. New slots stop then, and the game reuses its own as without
        /// the mod, so saves cannot pile up. The next pruning that works clears it.
        /// </summary>
        private static bool s_PruningBroken;

        /// <summary>Removed before the save under way, to count them in its message.</summary>
        private static int s_RemovedBefore;

        internal static void Reset()
        {
            s_SlotErrorLogged = false;
            s_PruningBroken = false;
            s_RemovedBefore = 0;
        }

        /// <summary>
        /// Quicksaves deleted on one computer can come back from another through Steam Cloud. With
        /// too many of them, NewSlot would overwrite the oldest and the new save would get its old
        /// name. So apply the rule before the save as well, but only then.
        /// </summary>
        internal static void BeforeQuicksave(SaveManager manager)
        {
            s_RemovedBefore = 0;
            if (s_PruningBroken)
            {
                return;
            }
            try
            {
                // The game asks for a slot before it checks whether saving is allowed at all.
                if (SettingsRoot.Difficulty.OnlyOneSave.GetValue() || !manager.IsSaveAllowed(SaveInfo.SaveType.Quick))
                {
                    return;
                }
                Settings settings = Main.Settings;
                int count = Quicksaves(manager, PlaythroughId()).Count;
                if (!Retention.TooMany(count, settings.NewestToKeep, settings.OlderToKeep))
                {
                    return;
                }
                string skip = manager.CurrentState == SaveManager.State.Saving
                    ? "another save is under way"
                    : Prune(manager, null, out _, out s_RemovedBefore);
                Main.Log(skip != null
                    ? $"{count} quicksaves, too many to add one, but not pruned before saving: {skip}"
                    : $"{count} quicksaves, too many to add one: removed {s_RemovedBefore} before saving, so that the new save gets its own slot.");
            }
            catch (Exception e)
            {
                // The save goes on as without this step; the pruning after it decides what is broken.
                Main.LogException("Pruning before the quicksave failed", e);
            }
        }

        /// <summary>A new quicksave slot, or the game's own choice if that is not possible.</summary>
        internal static SaveInfo NewSlot(SaveManager manager, SaveInfo fromGame)
        {
            if (s_PruningBroken)
            {
                return Fallback(manager, fromGame);
            }
            try
            {
                // Also replace a slot that is already new: the game numbers it by the count of
                // quicksaves, which repeats numbers after pruning.
                List<SaveInfo> existing = Quicksaves(manager, PlaythroughId());
                // Safety net: if pruning keeps being skipped, stop adding slots well before they
                // pile up, and let the game reuse its own.
                Settings settings = Main.Settings;
                if (Retention.TooMany(existing.Count, settings.NewestToKeep, settings.OlderToKeep))
                {
                    Main.Log("Too many quicksaves are waiting to be pruned; overwriting the oldest.");
                    return Fallback(manager, fromGame);
                }
                string prefix = UIStrings.Instance.SaveLoadTexts.SavePrefixQuick;
                int number = Numbering.Next(existing.Select(s => s.Name), prefix);
                SaveInfo slot = manager.CreateNewSave(prefix + number);
                slot.Type = SaveInfo.SaveType.Quick;
                Detail("New slot: " + slot.Name);
                return slot;
            }
            catch (Exception e)
            {
                if (!s_SlotErrorLogged)
                {
                    s_SlotErrorLogged = true;
                    Main.LogException("No new quicksave slot, using the game's (logged once)", e);
                }
                return fromGame;
            }
        }

        /// <summary>
        /// The slot to use when no new one should be added: the game's choice if that is a new
        /// slot, else the oldest quicksave of the playthrough. The game's own choice of a slot to
        /// overwrite only looks at part of the list and may not be the oldest.
        /// </summary>
        private static SaveInfo Fallback(SaveManager manager, SaveInfo fromGame)
        {
            try
            {
                if (!fromGame.IsActuallySaved)
                {
                    return fromGame;
                }
                SaveInfo oldest = Quicksaves(manager, PlaythroughId())
                    .Where(s => s.IsActuallySaved && s.OperationState == SaveInfo.StateType.None
                        && !s.IsReceivedFromOtherPlayer)
                    .OrderBy(s => s.SystemSaveTime)
                    .FirstOrDefault();
                return oldest ?? fromGame;
            }
            catch (Exception)
            {
                return fromGame;
            }
        }

        internal static void OnQuicksaved(SaveManager manager, SaveInfo saved)
        {
            try
            {
                string skip = Prune(manager, saved, out int kept, out int removed);
                s_PruningBroken = false;
                if (skip != null)
                {
                    // The game's own message stays up.
                    Main.Log("Pruning skipped, the next quicksave catches up: " + skip);
                }
                else if (Main.Settings.ShowMessage)
                {
                    ShowMessage(kept, removed + s_RemovedBefore);
                }
            }
            catch (Exception e)
            {
                s_PruningBroken = true;
                Main.LogException("Pruning failed; the game reuses its own slots until it works again", e);
                Main.WarnPruningFailed();
            }
            s_RemovedBefore = 0;
        }

        /// <summary>
        /// Returns why nothing was done, or null. <paramref name="saved"/> is the save just made, or
        /// null before a save.
        /// </summary>
        private static string Prune(SaveManager manager, SaveInfo saved, out int kept, out int removed)
        {
            kept = removed = 0;
#if RQS_TEST
            if (Main.TestFailPruning)
            {
                throw new InvalidOperationException("Pruning failure forced by the test build");
            }
#endif
            string gameId = PlaythroughId();
            if (string.IsNullOrEmpty(gameId) || (saved != null && saved.GameId != gameId))
            {
                return "the save is not from the current playthrough";
            }
            if (!manager.AreSavesUpToDate)
            {
                return "the save list is being updated";
            }
            // A load asked for during the save waits in the queue and may be for an old quicksave.
            if (manager.CurrentState == SaveManager.State.Loading
                || LoadingProcess.Instance.FindProcess(p => p.GetType().Name == "LoadingAreaMarker") != null)
            {
                return "a load is under way";
            }

            // Keyed by file name: a save copied by hand has the same SaveId as the original.
            Dictionary<string, SaveInfo> saves = Quicksaves(manager, gameId)
                .Where(s => s.IsActuallySaved && s.Saver != null
                    && s.OperationState == SaveInfo.StateType.None && !s.IsReceivedFromOtherPlayer)
                .GroupBy(s => s.FileName)
                .ToDictionary(g => g.Key, g => g.Last());
            string newId = saved?.FileName;
            if (saved != null && (newId == null || !saves.ContainsKey(newId)))
            {
                return "the new save is not in the save list";
            }

            Settings settings = Main.Settings;
            List<string> surplus = Retention.SelectForDeletion(
                saves.Select(p => new Retention.Entry(p.Key, p.Value.SystemSaveTime, p.Value.GameTotalTime)),
                newId, settings.NewestToKeep, settings.OlderToKeep, TimeSpan.FromMinutes(settings.SpacingMinutes));
            foreach (string id in surplus)
            {
                SaveInfo save = saves[id];
                Detail($"Deleting {save.Name} ({id}), saved {save.SystemSaveTime:s}, played {save.GameTotalTime}");
                // As the save window does it: removes the file, the Steam Cloud copy and the list entry.
                manager.RequestDeleteSave(save);
            }
            removed = surplus.Count;
            kept = saves.Count - removed;
            // The settings in force, so that the log explains a decision made before a change.
            Detail($"{kept} kept, {removed} removed (newest {settings.NewestToKeep}, older {settings.OlderToKeep}, {settings.SpacingMinutes} min)");
            return null;
        }

        /// <summary>The quicksaves of a playthrough, as a copy: enumerating holds the game's lock.</summary>
        private static List<SaveInfo> Quicksaves(SaveManager manager, string gameId)
        {
            return manager.ToList()
                .Where(s => s.Type == SaveInfo.SaveType.Quick && s.GameId == gameId)
                .ToList();
        }

        /// <summary>For the settings window; -1 if there is no playthrough or the list is not ready.</summary>
        internal static int CountQuicksaves()
        {
            SaveManager manager = Game.HasInstance ? Game.Instance.SaveManager : null;
            string gameId = manager != null ? PlaythroughId() : null;
            return string.IsNullOrEmpty(gameId) || !manager.AreSavesUpToDate
                ? -1
                : Quicksaves(manager, gameId).Count(s => s.IsActuallySaved);
        }

        private static string PlaythroughId() => Game.Instance.Player?.GameId;

        /// <summary>
        /// Same place and format as the game's message, which came just before in the same frame,
        /// so this text replaces it. The game's sound and combat log line are left as they are.
        /// </summary>
        private static void ShowMessage(int kept, int removed)
        {
            Show(Message(kept, removed));
        }

        private static string Message(int kept, int removed)
        {
            string text = $"Quicksaved. {kept} quicksave{(kept == 1 ? "" : "s")} kept"
                + (removed > 0 ? $", {removed} removed." : ".");
            if (GameSlots.RaisedTo > 0)
            {
                text += $" The game's quicksave slots setting was raised to {GameSlots.RaisedTo}.";
                GameSlots.RaisedTo = 0;
            }
            return text;
        }

        /// <summary>The game's own on-screen notice, without sound or a combat log line.</summary>
        internal static void Show(string text)
        {
            try
            {
                EventBus.RaiseEvent<IWarningNotificationUIHandler>(h =>
                    h.HandleWarning(text, addToLog: false, WarningNotificationFormat.Common, withSound: false));
            }
            catch (Exception e)
            {
                // Not a pruning failure.
                Main.LogException("Message not shown", e);
            }
        }

        private static void Detail(string text)
        {
            if (Main.Settings.LogDetails)
            {
                Main.Log(text);
            }
        }
    }
}
