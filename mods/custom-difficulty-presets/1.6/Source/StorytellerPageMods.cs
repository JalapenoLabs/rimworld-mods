/*************************************************************************
 * Custom Difficulty Presets — settings of other mods on the storyteller page.
 *
 * Some mods put their difficulty in their own mod settings rather than in the
 * game's Difficulty, and add a button for it to the storyteller page. Hard
 * Burn does this. Those mods are recognised by their Harmony patches on the
 * page, so no mod has to be listed here by name.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CustomDifficultyPresets;

internal static class StorytellerPageMods {
    private static readonly Type[] PageTypes = {
        typeof(Page_SelectStoryteller),
        typeof(Page_SelectStorytellerInGame),
        typeof(StorytellerUI),
        typeof(Dialog_AnomalySettings),
    };

    /// Every mod that patches the storyteller page and has settings of its own.
    public static List<Mod> Find() {
        HashSet<Assembly> patchers = new HashSet<Assembly>();
        foreach (MethodInfo method in PageTypes.SelectMany(AccessTools.GetDeclaredMethods)) {
            Patches patches = Harmony.GetPatchInfo(method);
            if (patches == null) {
                continue;
            }

            IEnumerable<Patch> allPatches = patches.Prefixes
                .Concat(patches.Postfixes)
                .Concat(patches.Transpilers)
                .Concat(patches.Finalizers);
            foreach (Patch patch in allPatches) {
                patchers.Add(patch.PatchMethod.Module.Assembly);
            }
        }

        return LoadedModManager.ModHandles
            .Where(mod => SavedModSettings.SettingsOf(mod) != null)
            .Where(mod => mod.Content.assemblies.loadedAssemblies.Any(patchers.Contains))
            .ToList();
    }
}

/// One mod's settings inside a preset.
///
/// All of the mod's settings are kept, not only the difficulty ones, because nothing in a mod marks which is which.
internal class SavedModSettings : IExposable {
    public static readonly AccessTools.FieldRef<Mod, ModSettings> SettingsOf =
        AccessTools.FieldRefAccess<Mod, ModSettings>("modSettings");

    private Mod mod;
    private string modClass;

    /// Used by the game's save system when it loads a preset.
    public SavedModSettings() { }

    public SavedModSettings(Mod mod) {
        this.mod = mod;
        modClass = mod.GetType().FullName;
    }

    public void ExposeData() {
        Scribe_Values.Look(ref modClass, "modClass");
        if (Scribe.mode == LoadSaveMode.LoadingVars) {
            mod = LoadedModManager.ModHandles.FirstOrDefault(
                handle => handle.GetType().FullName == modClass && SettingsOf(handle) != null);
            if (mod == null) {
                Log.Message($"[Custom Difficulty Presets] Skipped the settings of {modClass}, which is not active.");
            }
        }
        if (mod == null) {
            return;
        }

        // Loaded into the mod's live settings object, because mods keep their own reference to it.
        if (Scribe.EnterNode("settings")) {
            try {
                SettingsOf(mod).ExposeData();
            } finally {
                Scribe.ExitNode();
            }
        }
    }

    /// Stores the loaded settings the way closing the mod's settings window does, so the mod can react to them.
    public void Apply() {
        mod?.WriteSettings();
    }
}
