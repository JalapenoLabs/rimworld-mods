/*************************************************************************
 * Custom Difficulty Presets — preset files.
 *
 * Each preset is one XML file in the "DifficultyPresets" folder of the save
 * data folder, next to the game's own Scenarios and Xenotypes folders.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;

namespace CustomDifficultyPresets;

internal static class PresetStore {
    private const string Extension = ".xml";

    /// Created on every use, the way the game treats its own save folders, so deleting it mid-game breaks nothing.
    private static string FolderPath =>
        Directory.CreateDirectory(Path.Combine(GenFilePaths.SaveDataFolderPath, "DifficultyPresets")).FullName;

    /// Kept in memory because the page redraws its preset list several times per frame.
    public static List<string> Names { get; private set; } = new List<string>();

    public static List<FileInfo> Refresh() {
        List<FileInfo> files = new DirectoryInfo(FolderPath)
            .GetFiles("*" + Extension)
            .OrderBy(file => file.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        Names = files.Select(file => Path.GetFileNameWithoutExtension(file.Name)).ToList();
        return files;
    }

    private static string PathOf(string name) {
        return Path.Combine(FolderPath, name + Extension);
    }

    public static bool TrySave(string name, Difficulty difficulty) {
        List<SavedModSettings> modSettings = StorytellerPageMods.Find()
            .Select(mod => new SavedModSettings(mod))
            .ToList();
        try {
            SafeSaver.Save(PathOf(name), "savedDifficultyPreset", delegate {
                ScribeMetaHeaderUtility.WriteMetaHeader();
                ExposePreset(difficulty, ref modSettings);
            });
        } catch (Exception error) {
            // SafeSaver has already shown the player an error window.
            Log.Error($"[Custom Difficulty Presets] Could not save preset '{name}': {error}");
            return false;
        }

        Refresh();
        return true;
    }

    public static bool TryLoad(string name, Difficulty difficulty) {
        List<SavedModSettings> modSettings = null;
        try {
            Scribe.loader.InitLoading(PathOf(name));
            ExposePreset(difficulty, ref modSettings);
            Scribe.loader.initer.RegisterForPostLoadInit(difficulty);
            Scribe.loader.FinalizeLoading();
        } catch (Exception error) {
            Scribe.ForceStop();
            Log.Error($"[Custom Difficulty Presets] Could not load preset '{name}': {error}");
            Messages.Message(
                "CustomDifficultyPresets.LoadFailed".Translate(name),
                MessageTypeDefOf.RejectInput,
                historical: false);
            return false;
        }

        // Mods write their settings with the same save system, so this has to wait until loading has finished.
        // An entry is null when that mod's settings failed to load; the game has logged why.
        foreach (SavedModSettings saved in modSettings.Where(saved => saved != null)) {
            saved.Apply();
        }
        return true;
    }

    private static void ExposePreset(Difficulty difficulty, ref List<SavedModSettings> modSettings) {
        DifficultyValues.Expose(difficulty);
        Scribe_Collections.Look(ref modSettings, "modSettings", LookMode.Deep);
        modSettings ??= new List<SavedModSettings>();
    }

    public static void Rename(string oldName, string newName) {
        File.Move(PathOf(oldName), PathOf(newName));
        Refresh();
    }
}
