using System;
using Kingmaker.Settings;

namespace RTSmartQuicksaves
{
    /// <summary>
    /// Keeps the game's own "quicksave slots" setting at the top of its slider (25). The mod's
    /// own total (newest + older) is capped at the same number. The mod does not use that setting while it works. It is the safety net
    /// for when it does not: after a game update that breaks the mod, or after the mod is removed,
    /// the game goes back to overwriting its oldest slot, and with a low setting that would
    /// destroy quicksaves this mod had kept. At the maximum, the game first fills the free slots
    /// and only then overwrites the oldest. The setting is only ever raised, never lowered, and
    /// stays raised after the mod is removed.
    /// </summary>
    internal static class GameSlots
    {
        /// <summary>The top of the game's own slider for this setting.</summary>
        internal const int SliderMax = 25;

        /// <summary>The value last written, to report once in the quicksave message; 0 if none.</summary>
        internal static int RaisedTo { get; set; }

        /// <summary>The game's current value, or -1 if its settings are not loaded yet.</summary>
        internal static int Current()
        {
            try
            {
                return SettingsRoot.Game.Save.QuicksaveSlots.GetValue();
            }
            catch (Exception)
            {
                return -1;
            }
        }

        internal static void Ensure()
        {
            try
            {
                int wanted = SliderMax;
                var slots = SettingsRoot.Game.Save.QuicksaveSlots;
                int current = slots.GetValue();
                if (current >= wanted)
                {
                    return;
                }
                slots.SetValueAndConfirm(wanted);
                SettingsController.Instance.SaveAll();
                RaisedTo = wanted;
                Main.Log($"Raised the game's quicksave slots setting from {current} to {wanted}.");
            }
            catch (Exception e)
            {
                Main.LogException("Could not raise the game's quicksave slots setting", e);
            }
        }
    }
}
