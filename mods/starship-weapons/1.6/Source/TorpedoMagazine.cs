/*************************************************************************
 * Neb's Starship Weapons — the tubes that hold loaded torpedoes.
 *
 * The game's own shell loader holds a single shell. This one holds several, of
 * mixed types, and fires them in the order they went in.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace StarshipWeapons;

[StaticConstructorOnStartup]
internal static class StarshipWeaponsTextures {
    public static readonly Texture2D Salvo = ContentFinder<Texture2D>.Get("UI/StarshipWeapons/Salvo");
    public static readonly Texture2D Unload = ContentFinder<Texture2D>.Get("UI/StarshipWeapons/Unload");
}

public class CompProperties_TorpedoMagazine : CompProperties {
    public int capacity = 6;

    /// Where each round sits when the building faces north. One per round of capacity.
    public List<Vector2> tubePositions = new List<Vector2>();

    public float roundDrawSize = 0.6f;

    public CompProperties_TorpedoMagazine() {
        compClass = typeof(CompTorpedoMagazine);
    }

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef) {
        foreach (string error in base.ConfigErrors(parentDef)) {
            yield return error;
        }
        if (tubePositions.Count != capacity) {
            yield return $"has {tubePositions.Count} tubePositions for a capacity of {capacity}";
        }
    }
}

public class CompTorpedoMagazine : ThingComp, IStoreSettingsParent {
    private List<ThingDef> rounds = new List<ThingDef>();
    private StorageSettings allowedShells;

    public CompProperties_TorpedoMagazine Props => (CompProperties_TorpedoMagazine)props;

    public IReadOnlyList<ThingDef> Rounds => rounds;
    public int Count => rounds.Count;
    public int FreeSpace => Props.capacity - rounds.Count;
    public bool IsEmpty => rounds.Count == 0;
    public ThingDef NextShell => rounds.FirstOrDefault();

    /// Rounds fire from the front of the list, and the last one in sits in the last tube still filled.
    public Vector3 NextTubePosition => TubePosition(rounds.Count - 1);

    public bool StorageTabVisible => true;

    public override void Initialize(CompProperties props) {
        base.Initialize(props);
        allowedShells = new StorageSettings(this);
        allowedShells.CopyFrom(parent.def.building.defaultStorageSettings);
    }

    public void Load(ThingDef shell, int count) {
        for (int index = 0; index < count; index++) {
            rounds.Add(shell);
        }
    }

    public ThingDef TakeNext() {
        ThingDef shell = rounds[0];
        rounds.RemoveAt(0);
        return shell;
    }

    private void DropRounds(IntVec3 cell, Map map) {
        foreach (IGrouping<ThingDef, ThingDef> group in rounds.GroupBy(round => round)) {
            Thing shells = ThingMaker.MakeThing(group.Key);
            shells.stackCount = group.Count();
            GenPlace.TryPlaceThing(shells, cell, map, ThingPlaceMode.Near);
        }
        rounds.Clear();
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap) {
        base.PostDestroy(mode, previousMap);

        // Vanish is how the game removes things without anything happening to them, such as with a dev tool.
        if (previousMap != null && mode != DestroyMode.Vanish) {
            DropRounds(parent.Position, previousMap);
        }
    }

    private Vector3 TubePosition(int index) {
        Vector2 offset = Props.tubePositions[index];
        return parent.DrawPos + new Vector3(offset.x, 0f, offset.y).RotatedBy(parent.Rotation.AsAngle);
    }

    public override void PostDraw() {
        base.PostDraw();

        Quaternion rotation = parent.Rotation.AsQuat;
        Mesh mesh = MeshPool.GridPlane(Vector2.one * Props.roundDrawSize);
        for (int index = 0; index < rounds.Count; index++) {
            ThingDef shell = rounds[index];
            Graphic graphic = shell.graphic is Graphic_StackCount stack
                ? stack.SubGraphicForStackCount(1, shell)
                : shell.graphic;
            Vector3 position = TubePosition(index) + Altitudes.AltIncVect;
            Graphics.DrawMesh(mesh, position, rotation, graphic.MatSingle, 0);
        }
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra() {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) {
            yield return gizmo;
        }

        if (parent.Faction != Faction.OfPlayer) {
            yield break;
        }

        // The game shows information panels like this one only for a single selected building.
        if (Find.Selector.SingleSelectedThing == parent) {
            yield return new Gizmo_TorpedoMagazine(this);
        }

        foreach (Gizmo gizmo in StorageSettingsClipboard.CopyPasteGizmosFor(allowedShells)) {
            yield return gizmo;
        }

        if (!IsEmpty) {
            yield return new Command_Action {
                defaultLabel = "StarshipWeapons.Unload".Translate(),
                defaultDesc = "StarshipWeapons.UnloadDesc".Translate(),
                icon = StarshipWeaponsTextures.Unload,
                action = () => DropRounds(parent.Position, parent.Map),
            };
        }
    }

    public override string CompInspectStringExtra() {
        string loaded = "StarshipWeapons.Loaded".Translate(Count, Props.capacity);
        if (IsEmpty) {
            return loaded;
        }

        string contents = rounds
            .GroupBy(round => round)
            .Select(group => $"{group.Count()}x {group.Key.label}")
            .ToCommaList();
        return $"{loaded} ({contents})";
    }

    public override void PostExposeData() {
        base.PostExposeData();
        Scribe_Collections.Look(ref rounds, "rounds", LookMode.Def);
        Scribe_Deep.Look(ref allowedShells, "allowedShells", this);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) {
            rounds ??= new List<ThingDef>();
            // Shells from a mod that has since been removed load as null.
            rounds.RemoveAll(round => round == null);
        }
    }

    public StorageSettings GetStoreSettings() {
        return allowedShells;
    }

    public StorageSettings GetParentStoreSettings() {
        return parent.def.building.fixedStorageSettings;
    }

    public void Notify_SettingsChanged() {
        // Rounds already in the tubes stay there. The unload button takes them out.
    }
}

/// A row of slots showing what is loaded, in firing order from the left.
internal class Gizmo_TorpedoMagazine : Gizmo {
    private const float SlotSize = 30f;
    private const float SlotGap = 4f;
    private const float Padding = 8f;
    private const float LabelHeight = 22f;

    private static readonly Color SlotColor = new Color(0.1f, 0.11f, 0.13f);

    private readonly CompTorpedoMagazine magazine;

    public Gizmo_TorpedoMagazine(CompTorpedoMagazine magazine) {
        this.magazine = magazine;
        Order = -100f;
    }

    public override float GetWidth(float maxWidth) {
        return magazine.Props.capacity * (SlotSize + SlotGap) - SlotGap + Padding * 2f;
    }

    public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms) {
        Rect panel = new Rect(topLeft.x, topLeft.y, GetWidth(maxWidth), Height);
        Widgets.DrawWindowBackground(panel);

        Rect inner = panel.ContractedBy(Padding);
        Text.Font = GameFont.Tiny;
        Widgets.Label(
            new Rect(inner.x, inner.y, inner.width, LabelHeight),
            "StarshipWeapons.Loaded".Translate(magazine.Count, magazine.Props.capacity));
        Text.Font = GameFont.Small;

        for (int index = 0; index < magazine.Props.capacity; index++) {
            Rect slot = new Rect(
                inner.x + index * (SlotSize + SlotGap),
                inner.y + LabelHeight,
                SlotSize,
                SlotSize);
            Widgets.DrawBoxSolid(slot, SlotColor);
            if (index >= magazine.Count) {
                continue;
            }

            ThingDef round = magazine.Rounds[index];
            Widgets.DefIcon(slot, round);
            TooltipHandler.TipRegion(slot, round.LabelCap);
        }
        return new GizmoResult(GizmoState.Clear);
    }
}
