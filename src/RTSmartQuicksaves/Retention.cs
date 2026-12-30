using System;
using System.Collections.Generic;
using System.Linq;

namespace RTSmartQuicksaves
{
    /// <summary>
    /// Decides which quicksaves to delete. No game or Unity types here: tests/RetentionTests
    /// compiles this file on its own.
    /// </summary>
    public static class Retention
    {
        public sealed class Entry
        {
            public readonly string Id;
            /// <summary>Real time of the save; decides which save is newer.</summary>
            public readonly DateTime Saved;
            /// <summary>Time played in the playthrough; decides the spacing.</summary>
            public readonly TimeSpan Played;

            public Entry(string id, DateTime saved, TimeSpan played)
            {
                Id = id;
                Saved = saved;
                Played = played;
            }
        }

        /// <summary>Quicksaves above newest + older that are tolerated before no new slot is added.</summary>
        public const int Slack = 5;

        public static bool TooMany(int count, int newest, int older) => count > newest + older + Slack;

        /// <summary>
        /// Ids to delete, oldest first. Keeps the newest saves whatever their spacing, then up to
        /// <paramref name="older"/> older ones that are at least <paramref name="spacing"/> apart.
        /// <paramref name="newId"/>, the save just made, is never returned;
        /// null when pruning before a save.
        /// </summary>
        public static List<string> SelectForDeletion(IEnumerable<Entry> saves, string newId,
            int newest, int older, TimeSpan spacing)
        {
            // On equal times the new save counts as the newest.
            List<Entry> sorted = saves.OrderBy(s => s.Saved).ThenBy(s => s.Id == newId).ToList();
            int candidates = Math.Max(0, sorted.Count - newest);

            // Walk from the oldest, so that a save once kept as a spacing mark stays the mark until
            // it ages out. Walking from the newest would move the marks with every save.
            var kept = new List<Entry>();
            foreach (Entry s in sorted.Take(candidates))
            {
                // Absolute difference: play time goes back after an older save was loaded.
                if (kept.Count == 0 || (s.Played - kept[kept.Count - 1].Played).Duration() >= spacing)
                {
                    kept.Add(s);
                }
            }

            var keep = new HashSet<string>(kept.Skip(Math.Max(0, kept.Count - older)).Select(s => s.Id));
            return sorted.Take(candidates)
                .Select(s => s.Id)
                .Where(id => id != newId && !keep.Contains(id))
                .ToList();
        }
    }
}
