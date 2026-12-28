/*************************************************************************
 * Custom Difficulty Presets — what the mod adds to the storyteller page.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace CustomDifficultyPresets;

internal static class PresetPicker {
    private const float ButtonHeight = 30f;
    private const float ButtonGap = 10f;

    /// Presets sit one step in from "Custom...", because applying one selects Custom as well.
    private const float PresetIndent = 24f;

    private static string saveTip;

    /// The preset last saved or loaded, with a copy of its values. The preset shows as selected only while the page
    /// still matches that copy, so an edited difficulty is never mistaken for the saved one.
    private static Difficulty loadedValues;
    public static string LoadedName { get; private set; }

    /// Set by a click here or in the manage window. The page applies it on its next draw, because only the page can
    /// change which difficulty is selected.
    private static string requestedName;

    public static void OnPageOpened() {
        requestedName = null;
        PresetStore.Refresh();

        saveTip = "CustomDifficultyPresets.SaveTip".Translate();
        List<string> modNames = StorytellerPageMods.Find().Select(mod => mod.Content.Name).ToList();
        if (modNames.Any()) {
            saveTip += "\n\n" + "CustomDifficultyPresets.SaveTipMods".Translate(modNames.ToCommaList());
        }
    }

    public static void Request(string name) {
        requestedName = name;
    }

    public static void MarkLoaded(string name, Difficulty values) {
        LoadedName = name;
        loadedValues = Gen.MemberwiseClone(values);
    }

    public static void OnRenamed(string oldName, string newName) {
        if (LoadedName == oldName) {
            LoadedName = newName;
        }
    }

    /// Draws the presets and their buttons below the game's list of difficulties.
    public static void DrawPresets(Listing_Standard listing, ref DifficultyDef chosen, ref Difficulty values) {
        bool matchesLoaded = chosen != null
            && chosen.isCustom
            && loadedValues != null
            && DifficultyValues.AreEqual(values, loadedValues);

        float labelWidth = listing.ColumnWidth - PresetIndent - Widgets.RadioButtonSize - ButtonGap;
        foreach (string name in PresetStore.Names) {
            bool selected = matchesLoaded && name == LoadedName;
            string tip = "CustomDifficultyPresets.PresetTip".Translate(name);
            if (listing.RadioButton(name.Truncate(labelWidth), selected, PresetIndent, tip, 0f)) {
                Request(name);
            }
            listing.Gap(3f);
        }

        if (requestedName != null) {
            string name = requestedName;
            requestedName = null;
            if (PresetStore.TryLoad(name, values)) {
                chosen = DefDatabase<DifficultyDef>.AllDefs.First(def => def.isCustom);
                MarkLoaded(name, values);
            }
        }

        listing.Gap(6f);
        Rect saveRect = listing.GetRect(ButtonHeight);
        listing.Gap(listing.verticalSpacing);
        DrawButtons(saveRect, listing.GetRect(ButtonHeight), hasDifficulty: chosen != null, values);
    }

    /// Draws the same buttons beside "Set to standard playstyle...", so a difficulty can be saved without
    /// scrolling back up. The game leaves that spot empty and has just moved the listing below it.
    public static void DrawCustomSectionButtons(Listing_Standard listing, Difficulty values) {
        listing.Gap(-(ButtonHeight + listing.verticalSpacing));
        Rect row = listing.GetRect(ButtonHeight);
        listing.Gap(listing.verticalSpacing);

        float buttonWidth = (row.width - ButtonGap) / 2f;
        DrawButtons(row.LeftPartPixels(buttonWidth), row.RightPartPixels(buttonWidth), hasDifficulty: true, values);
    }

    private static void DrawButtons(Rect saveRect, Rect manageRect, bool hasDifficulty, Difficulty values) {
        TooltipHandler.TipRegion(saveRect, saveTip);
        if (Widgets.ButtonText(saveRect, "CustomDifficultyPresets.Save".Translate())) {
            if (hasDifficulty) {
                Find.WindowStack.Add(new Dialog_SavePreset(values));
            } else {
                Messages.Message("MustChooseDifficulty".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            }
        }

        if (Widgets.ButtonText(manageRect, "CustomDifficultyPresets.Manage".Translate())) {
            Find.WindowStack.Add(new Dialog_ManagePresets());
        }
    }
}
