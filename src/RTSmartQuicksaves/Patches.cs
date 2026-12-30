// Game members reached by reflection or by name, not checked by the compiler:
//   SaveManager.PostSaveCallback(SaveInfo, SaveCreateDTO)   private, patched
//   Game.LoadingAreaMarker                                  private class, compared by name
// Also patched, but public: SaveManager.GetNextQuickslot()
using System;
using System.Reflection;
using HarmonyLib;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Persistence.SavesStorage;

namespace RTSmartQuicksaves
{
    internal static class Patches
    {
        /// <summary>
        /// Installs both patches or throws. The pruning patch goes first: without it, new slots
        /// would pile up without limit.
        /// </summary>
        internal static void Install(Harmony harmony)
        {
#if RQS_TEST
            if (Main.TestMissingHook)
            {
                throw new MissingMethodException(nameof(SaveManager), "PostSaveCallback (forced by the test build)");
            }
#endif
            // The game also has an explicit interface method of this name, which calls this one.
            MethodInfo postSave = AccessTools.DeclaredMethod(typeof(SaveManager), "PostSaveCallback",
                new[] { typeof(SaveInfo), typeof(SaveCreateDTO) });
            MethodInfo nextSlot = AccessTools.DeclaredMethod(typeof(SaveManager),
                nameof(SaveManager.GetNextQuickslot), Type.EmptyTypes);
            if (postSave == null || nextSlot == null)
            {
                throw new MissingMethodException(nameof(SaveManager),
                    postSave == null ? "PostSaveCallback" : nameof(SaveManager.GetNextQuickslot));
            }
            harmony.Patch(postSave, postfix: new HarmonyMethod(typeof(Patches), nameof(AfterSave)));
            harmony.Patch(nextSlot, prefix: new HarmonyMethod(typeof(Patches), nameof(BeforeNextQuickslot)),
                postfix: new HarmonyMethod(typeof(Patches), nameof(AfterNextQuickslot)));
        }

        /// <summary>
        /// For when the mod does not fit the game version: changes nothing, only tells the player
        /// at each quicksave. Returns false if even this hook is not there.
        /// </summary>
        internal static bool InstallWarningOnly(Harmony harmony)
        {
            try
            {
                MethodInfo nextSlot = AccessTools.DeclaredMethod(typeof(SaveManager),
                    nameof(SaveManager.GetNextQuickslot), Type.EmptyTypes);
                if (nextSlot == null)
                {
                    return false;
                }
                harmony.Patch(nextSlot, postfix: new HarmonyMethod(typeof(Patches), nameof(WarnOnQuicksave)));
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void WarnOnQuicksave()
        {
            Main.WarnBrokenSoon();
        }

        /// <summary>Before the game picks a slot, so that it cannot pick a save that is then deleted.</summary>
        private static void BeforeNextQuickslot(SaveManager __instance)
        {
            if (Main.Enabled)
            {
                Keeper.BeforeQuicksave(__instance);
            }
        }

        /// <summary>
        /// Every quicksave (F5 or menu) asks here for its slot. The game returns its oldest slot
        /// once all are used; give it a new one instead.
        /// </summary>
        private static void AfterNextQuickslot(SaveManager __instance, ref SaveInfo __result)
        {
            // Ironman returns its single save, of type IronMan: not ours.
            if (!Main.Enabled || __result == null || __result.Type != SaveInfo.SaveType.Quick)
            {
                return;
            }
            GameSlots.Ensure();
            __result = Keeper.NewSlot(__instance, __result);
        }

        /// <summary>
        /// Runs on the main thread, from the game's command queue, after the file is written and
        /// the game has shown its own "saved" message. Not called for a failed save.
        /// </summary>
        private static void AfterSave(SaveManager __instance, SaveInfo saveInfo)
        {
            if (Main.Enabled && saveInfo != null && saveInfo.Type == SaveInfo.SaveType.Quick)
            {
                Keeper.OnQuicksaved(__instance, saveInfo);
            }
        }
    }
}
