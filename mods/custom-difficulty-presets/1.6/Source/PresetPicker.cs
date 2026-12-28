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

    /// Matches the height and line of the button Hard Burn puts in the page's header.
    private const float HeaderButtonHeight = 34f;
    private const float HeaderButtonWidth = 220f;

    /// Kept free on the right of the header for the in-game page's close button.
    private const float HeaderRightMargin = 30f;

    /// The width of Hard Burn's own header button.
    private const float HardBurnButtonWidth = 270f;

    /// Presets sit one step in from "Custom...", because applying one selects Custom as well.
    private const float PresetIndent = 24f;

    private static string saveTip;
    private static bool isHardBurnActive;

    /// The preset last saved or loaded, with a copy of its values.
    private static Difficulty loadedValues;
    public static string LoadedName { get; private set; }

    /// Whether the loaded preset shows as selected. It does only while the page still matches its values, so an edited
    /// difficulty is never mistaken for the saved one.
    private static bool isPresetSelected;

    /// Set by a click here or in the manage window. The page applies it on its next draw, because only the page can
    /// change which difficulty is selected.
    private static string requestedName;

    public static void OnPageOpened() {
        requestedName = null;
        PresetStore.Refresh();
        isHardBurnActive =
            ModLister.GetActiveModWithIdentifier("cjessop.hardburnoverhaul", ignorePostfix: true) != null;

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

    /// Runs before the page draws its list, because the "Custom..." row comes before the presets.
    public static void UpdateSelection(DifficultyDef chosen, Difficulty values) {
        isPresetSelected = chosen != null
            && chosen.isCustom
            && loadedValues != null
            && DifficultyValues.AreEqual(values, loadedValues);
    }

    /// Stands in for the game's own call that draws one row of its difficulty list, with the same parameters.
    ///
    /// To the game, a preset is a custom difficulty, so it would light up "Custom..." along with the preset. Only the
    /// preset should be lit. Clicking "Custom..." then keeps the values and just lets go of the preset.
    public static bool DrawDifficultyRow(
        Listing_Standard listing,
        string label,
        bool active,
        float tabIn,
        string tooltip,
        float? tooltipDelay) {
        bool isClicked = listing.RadioButton(label, active && !isPresetSelected, tabIn, tooltip, tooltipDelay);
        if (isClicked && active && isPresetSelected) {
            LoadedName = null;
            loadedValues = null;
        }
        return isClicked;
    }

    /// Draws the presets below the game's list of difficulties.
    public static void DrawPresets(Listing_Standard listing, ref DifficultyDef chosen, ref Difficulty values) {
        float labelWidth = listing.ColumnWidth - PresetIndent - Widgets.RadioButtonSize - ButtonGap;
        foreach (string name in PresetStore.Names) {
            bool selected = isPresetSelected && name == LoadedName;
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
    }

    /// Draws the manage button in the page's header, where presets can be loaded whatever difficulty is selected.
    public static void DrawHeaderButton(Rect pageRect) {
        float right = pageRect.xMax - HeaderRightMargin;
        if (isHardBurnActive) {
            right -= HardBurnButtonWidth + ButtonGap;
        }

        Text.Font = GameFont.Small;
        DrawManageButton(new Rect(right - HeaderButtonWidth, pageRect.y, HeaderButtonWidth, HeaderButtonHeight));
    }

    /// Draws the buttons beside "Set to standard playstyle...", which only shows while "Custom..." is selected.
    /// The game leaves that spot empty and has just moved the listing below it.
    public static void DrawCustomSectionButtons(Listing_Standard listing, Difficulty values) {
        listing.Gap(-(ButtonHeight + listing.verticalSpacing));
        Rect row = listing.GetRect(ButtonHeight);
        listing.Gap(listing.verticalSpacing);

        float buttonWidth = (row.width - ButtonGap) / 2f;
        Rect saveRect = row.LeftPartPixels(buttonWidth);
        TooltipHandler.TipRegion(saveRect, saveTip);
        if (Widgets.ButtonText(saveRect, "CustomDifficultyPresets.Save".Translate())) {
            Find.WindowStack.Add(new Dialog_SavePreset(values));
        }
        DrawManageButton(row.RightPartPixels(buttonWidth));
    }

    private static void DrawManageButton(Rect rect) {
        if (Widgets.ButtonText(rect, "CustomDifficultyPresets.Manage".Translate())) {
            Find.WindowStack.Add(new Dialog_ManagePresets());
        }
    }
}
