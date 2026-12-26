using System;
using UnityModManagerNet;

namespace RTSmartQuicksaves
{
    /// <summary>
    /// Saved by UMM as Settings.xml in the mod's folder. A field missing from an older file keeps
    /// the default given here, because XmlSerializer runs the constructor first.
    /// </summary>
    public class Settings : UnityModManager.ModSettings
    {
        /// <summary>
        /// Newest + older never exceed this: the top of the game's own quicksave slots slider,
        /// which protects the quicksaves if the mod stops working (see GameSlots).
        /// </summary>
        public const int MaxTotal = 25;

        public const int MinNewest = 1, MaxNewest = MaxTotal;
        public const int MinOlder = 0, MaxOlder = MaxTotal - MinNewest;
        public const int MinSpacing = 0, MaxSpacing = 120, SpacingStep = 5;

        public int NewestToKeep = 3;
        public int OlderToKeep = 8;

        /// <summary>Minutes of play time between the older quicksaves.</summary>
        public int SpacingMinutes = 15;

        public bool ShowMessage = true;
        public bool LogDetails = false;

        public override void Save(UnityModManager.ModEntry modEntry)
        {
            Save(this, modEntry);
        }

        /// <summary>For a Settings.xml edited by hand.</summary>
        public void Clamp()
        {
            NewestToKeep = Math.Max(MinNewest, Math.Min(MaxNewest, NewestToKeep));
            OlderToKeep = Math.Max(MinOlder, Math.Min(MaxTotal - NewestToKeep, OlderToKeep));
            SpacingMinutes = Math.Max(MinSpacing, Math.Min(MaxSpacing, SpacingMinutes));
        }
    }
}
