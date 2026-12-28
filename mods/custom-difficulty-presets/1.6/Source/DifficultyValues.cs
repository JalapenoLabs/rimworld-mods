/*************************************************************************
 * Custom Difficulty Presets — the values stored on the game's Difficulty.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace CustomDifficultyPresets;

/// Saves, loads and compares every value on a Difficulty.
internal static class DifficultyValues {
    /// Everything stored on the class: base game, DLC, and fields other mods add to it.
    private static readonly List<FieldInfo> Fields = typeof(Difficulty)
        .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        .Where(field => !field.IsDefined(typeof(UnsavedAttribute), inherit: false))
        .ToList();

    /// Works on the difficulty in place, because the page and the running game hold on to that object.
    ///
    /// The values are recorded twice. The game's own save code is the only way to reach data that mods patch
    /// into it, and it rebuilds cached values. But it can miss a field: RimWorld 1.7 never saves
    /// `childShamblersAllowed`. So each field is also recorded by name, and that copy wins.
    public static void Expose(Difficulty difficulty) {
        if (Scribe.EnterNode("difficulty")) {
            try {
                difficulty.ExposeData();
            } finally {
                Scribe.ExitNode();
            }
        }

        if (Scribe.EnterNode("fields")) {
            try {
                ExposeFields(difficulty);
            } finally {
                Scribe.ExitNode();
            }
        }
    }

    private static void ExposeFields(Difficulty difficulty) {
        // Values for settings the preset has never seen, such as those of a DLC bought after it was saved.
        // Vanilla also starts "Custom..." from Rough, which the game shows as "Strive to survive".
        Difficulty defaults = new Difficulty(DifficultyDefOf.Rough);

        foreach (FieldInfo field in Fields) {
            // Def references are left to the game's own save code, which knows how to look them up.
            if (!ParseHelper.HandlesType(field.FieldType)) {
                continue;
            }

            string text = Scribe.mode == LoadSaveMode.Saving
                ? field.GetValue(difficulty)?.ToString()
                : null;
            Scribe_Values.Look(ref text, field.Name);

            if (Scribe.mode != LoadSaveMode.LoadingVars) {
                continue;
            }
            if (text != null && !ParseHelper.CanParse(field.FieldType, text)) {
                Log.Warning($"[Custom Difficulty Presets] Ignored unreadable value '{text}' for {field.Name}.");
                text = null;
            }

            object value = text == null
                ? field.GetValue(defaults)
                : ParseHelper.FromString(text, field.FieldType);
            field.SetValue(difficulty, value);
        }
    }

    public static bool AreEqual(Difficulty left, Difficulty right) {
        return Fields.All(field => Equals(field.GetValue(left), field.GetValue(right)));
    }
}
