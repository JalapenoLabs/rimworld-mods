/*************************************************************************
 * Custom Difficulty Presets — hooks into the storyteller page.
 *
 * Both the new-game page and the in-game one draw through StorytellerUI, so
 * patching it covers the two of them.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CustomDifficultyPresets;

[HarmonyPatch]
internal static class StorytellerPage_PreOpen_Patch {
    private static IEnumerable<MethodBase> TargetMethods() {
        yield return AccessTools.Method(typeof(Page_SelectStoryteller), nameof(Page_SelectStoryteller.PreOpen));
        yield return AccessTools.Method(
            typeof(Page_SelectStorytellerInGame),
            nameof(Page_SelectStorytellerInGame.PreOpen));
    }

    [HarmonyPostfix]
    private static void Postfix() {
        PresetPicker.OnPageOpened();
    }
}

[HarmonyPatch(typeof(StorytellerUI), nameof(StorytellerUI.DrawStorytellerSelectionInterface))]
internal static class StorytellerUI_DrawStorytellerSelectionInterface_Patch {
    /// The game draws the difficulties, then asks whether a new game is being set up, to decide on showing the
    /// reload and commitment modes. The presets go between the two, which no prefix or postfix can reach.
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
        MethodInfo programState = AccessTools.PropertyGetter(typeof(Current), nameof(Current.ProgramState));
        CodeMatcher matcher = new CodeMatcher(instructions)
            .MatchStartForward(new CodeMatch(OpCodes.Call, programState));
        if (matcher.IsInvalid) {
            Log.Error("[Custom Difficulty Presets] Presets cannot be shown, because the storyteller page has changed.");
            return matcher.InstructionEnumeration();
        }

        // The loop over the difficulties jumps here when it ends, so its labels move to the first new instruction.
        List<Label> labels = matcher.Instruction.ExtractLabels();
        return matcher
            .Insert(
                new CodeInstruction(OpCodes.Ldarg_S, (byte)4).WithLabels(labels), // infoListing
                new CodeInstruction(OpCodes.Ldarg_2), // ref difficulty
                new CodeInstruction(OpCodes.Ldarg_3), // ref difficultyValues
                CodeInstruction.Call(typeof(PresetPicker), nameof(PresetPicker.DrawPresets)))
            .InstructionEnumeration();
    }
}

[HarmonyPatch(typeof(StorytellerUI), "DrawCustomRight")]
internal static class StorytellerUI_DrawCustomRight_Patch {
    [HarmonyPrefix]
    private static void Prefix(Listing_Standard listing, Difficulty difficulty) {
        PresetPicker.DrawCustomSectionButtons(listing, difficulty);
    }
}
