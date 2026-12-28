/*************************************************************************
 * Custom Difficulty Presets — save, manage and rename windows.
 *
 * Built on the game's own file list and rename windows, so presets handle
 * like saved games, scenarios and xenotypes.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System;
using System.IO;
using RimWorld;
using UnityEngine;
using Verse;

namespace CustomDifficultyPresets;

internal abstract class Dialog_PresetList : Dialog_FileList {
    protected Dialog_PresetList() {
        deleteTipKey = "CustomDifficultyPresets.DeleteTip";
    }

    protected override void ReloadFiles() {
        files.Clear();
        foreach (FileInfo file in PresetStore.Refresh()) {
            try {
                SaveFileInfo info = new SaveFileInfo(file);
                info.LoadData();
                files.Add(info);
            } catch (Exception error) {
                Log.Error($"[Custom Difficulty Presets] Could not read {file.Name}: {error}");
            }
        }
    }
}

internal class Dialog_SavePreset : Dialog_PresetList {
    private readonly Difficulty values;

    protected override bool ShouldDoTypeInField => true;

    public Dialog_SavePreset(Difficulty values) {
        this.values = values;
        interactButLabel = "OverwriteButton".Translate();
        typingName = PresetPicker.LoadedName ?? "";
    }

    protected override void DoFileInteraction(string fileName) {
        string name = GenFile.SanitizedFileName(fileName);
        if (!PresetStore.TrySave(name, values)) {
            return;
        }

        PresetPicker.MarkLoaded(name, values);
        Messages.Message("SavedAs".Translate(name), MessageTypeDefOf.SilentInput, historical: false);
        Close();
    }
}

/// The game's file list has no room for a rename button, so this window draws its own rows in the same layout.
internal class Dialog_ManagePresets : Dialog_PresetList {
    private const float ButtonGap = 4f;

    private Vector2 scrollPosition;

    public Dialog_ManagePresets() {
        interactButLabel = "LoadGameButton".Translate();
    }

    public override void DoWindowContents(Rect inRect) {
        Text.Font = GameFont.Small;
        if (files.Count == 0) {
            Widgets.Label(inRect, "CustomDifficultyPresets.None".Translate());
            return;
        }

        Rect listRect = inRect;
        listRect.yMax -= CloseButSize.y + 10f;
        Rect contentRect = new Rect(0f, 0f, listRect.width - 16f, files.Count * EntryHeight);
        Widgets.BeginScrollView(listRect, ref scrollPosition, contentRect);
        for (int index = 0; index < files.Count; index++) {
            Rect rowRect = new Rect(0f, index * EntryHeight, contentRect.width, EntryHeight);
            if (index % 2 == 1) {
                Widgets.DrawAltRect(rowRect);
            }
            DrawRow(rowRect, files[index]);
        }
        Widgets.EndScrollView();
    }

    private void DrawRow(Rect rowRect, SaveFileInfo file) {
        string name = Path.GetFileNameWithoutExtension(file.FileName);
        float buttonY = rowRect.y + (EntryHeight - DeleteButSize) / 2f;

        Rect deleteRect = new Rect(rowRect.xMax - DeleteButSize, buttonY, DeleteButSize, DeleteButSize);
        TooltipHandler.TipRegionByKey(deleteRect, deleteTipKey);
        if (Widgets.ButtonImage(deleteRect, TexButton.Delete, Color.white, GenUI.SubtleMouseoverColor)) {
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                "ConfirmDelete".Translate(name),
                delegate {
                    file.FileInfo.Delete();
                    ReloadFiles();
                },
                destructive: true));
        }

        Rect renameRect = new Rect(deleteRect.x - ButtonGap - DeleteButSize, buttonY, DeleteButSize, DeleteButSize);
        TooltipHandler.TipRegionByKey(renameRect, "Rename");
        if (Widgets.ButtonImage(renameRect, TexButton.Rename, Color.white, GenUI.SubtleMouseoverColor)) {
            Find.WindowStack.Add(new Dialog_RenamePreset(new RenamablePreset(name), ReloadFiles));
        }

        Rect loadRect = new Rect(
            renameRect.x - ButtonGap - InteractButWidth,
            buttonY,
            InteractButWidth,
            InteractButHeight);
        if (Widgets.ButtonText(loadRect, interactButLabel)) {
            DoFileInteraction(name);
        }

        Rect infoRect = new Rect(loadRect.x - FileInfoWidth, rowRect.y, FileInfoWidth, EntryHeight);
        DrawDateAndVersion(file, infoRect);

        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = FileNameColor(file);
        float nameWidth = infoRect.x - FileNameLeftMargin - FileNameRightMargin;
        Rect nameRect = new Rect(FileNameLeftMargin, rowRect.y, nameWidth, EntryHeight);
        Widgets.Label(nameRect, name.Truncate(nameWidth));
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
    }

    protected override void DoFileInteraction(string fileName) {
        PresetPicker.Request(fileName);
        Close();
    }
}

internal class RenamablePreset : IRenameable {
    private string name;

    public string RenamableLabel {
        get => name;
        set {
            string newName = value.Trim();
            if (newName == name) {
                return;
            }
            PresetStore.Rename(name, newName);
            PresetPicker.OnRenamed(name, newName);
            name = newName;
        }
    }

    public string BaseLabel => name;
    public string InspectLabel => name;

    public RenamablePreset(string name) {
        this.name = name;
    }
}

internal class Dialog_RenamePreset : Dialog_Rename<RenamablePreset> {
    private readonly Action onRenamed;

    /// The longest name the game's save window accepts.
    protected override int MaxNameLength => 40;

    public Dialog_RenamePreset(RenamablePreset preset, Action onRenamed) : base(preset) {
        this.onRenamed = onRenamed;
    }

    protected override AcceptanceReport NameIsValid(string name) {
        string trimmed = name.Trim();
        if (trimmed.Length == 0 || !GenText.IsValidFilename(trimmed)) {
            return false;
        }

        // Compared without case because Windows and macOS treat such names as the same file.
        bool isTaken = PresetStore.Names.Any(
            other => other != renaming.RenamableLabel && other.EqualsIgnoreCase(trimmed));
        if (isTaken) {
            return "NameIsInUse".Translate();
        }
        return true;
    }

    protected override void OnRenamed(string name) {
        onRenamed();
    }
}
