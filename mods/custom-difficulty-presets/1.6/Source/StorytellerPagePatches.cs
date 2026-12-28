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
using UnityEngine;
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

[HarmonyPatch]
internal static class StorytellerPage_DoWindowContents_Patch {
    private static IEnumerable<MethodBase> TargetMethods() {
        yield return AccessTools.Method(
            typeof(Page_SelectStoryteller),
            nameof(Page_SelectStoryteller.DoWindowContents));
        yield return AccessTools.Method(
            typeof(Page_SelectStorytellerInGame),
            nameof(Page_SelectStorytellerInGame.DoWindowContents));
    }

    [HarmonyPostfix]
    private static void Postfix(Rect rect) {
        PresetPicker.DrawHeaderButton(rect);
    }
}

[HarmonyPatch(typeof(StorytellerUI), nameof(StorytellerUI.DrawStorytellerSelectionInterface))]
internal static class StorytellerUI_DrawStorytellerSelectionInterface_Patch {
    [HarmonyPrefix]
    private static void Prefix(DifficultyDef difficulty, Difficulty difficultyValues) {
        PresetPicker.UpdateSelection(difficulty, difficultyValues);
    }

    /// The game draws the difficulties, then asks whether a new game is being set up, to decide on showing the
    /// reload and commitment modes. The presets go between the two, which no prefix or postfix can reach.
    ///
    /// The first radio button on the page is the one in the loop over the difficulties. It is swapped for a version
    /// that knows about presets.
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
        MethodInfo radioButton = AccessTools.Method(
            typeof(Listing_Standard),
            nameof(Listing_Standard.RadioButton),
            new[] { typeof(string), typeof(bool), typeof(float), typeof(string), typeof(float?) });
        MethodInfo programState = AccessTools.PropertyGetter(typeof(Current), nameof(Current.ProgramState));

        CodeMatcher matcher = new CodeMatcher(instructions)
            .MatchStartForward(new CodeMatch(code => code.Calls(radioButton)));
        if (matcher.IsValid) {
            matcher
                .Set(OpCodes.Call, AccessTools.Method(typeof(PresetPicker), nameof(PresetPicker.DrawDifficultyRow)))
                .MatchStartForward(new CodeMatch(OpCodes.Call, programState));
        }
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
