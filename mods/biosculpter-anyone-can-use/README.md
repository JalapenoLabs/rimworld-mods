# Biosculpter Pod - Anyone Can Use

A RimWorld mod that stops biosculpter pods from locking themselves to one person.

In the base game, a pod "biotunes" to whoever finishes a cycle in it, and nobody
else can use it for 80 days. With this mod, pods never biotune.

Requires **Harmony** and the **Ideology** DLC. Supports RimWorld 1.6 and 1.7.
Safe to add or remove mid-save: pods that are already biotuned are released when
the save loads.

## How it works

Every change of a pod's owner goes through one method,
`CompBiosculpterPod.SetBiotuned`. A Harmony prefix clears its argument, which
covers both ways a pod gets an owner:

- **A cycle finishes.** Vanilla tunes the pod to its occupant; now it stays untuned.
- **A save loads.** Vanilla re-applies each pod's saved owner through the same
  method, so pods tuned before the mod was added are released.

A second patch removes "(and biotuning)" from the inspect pane of a running pod, in
every language. The building's description also drops biotuning: an XML patch
replaces the English text, and `1.6/Languages/` replaces Ideology's translation in
the other 28 languages RimWorld supports.

### What goes away with biotuning

- The 25% faster cycles for the biotuned pawn.
- The automatic age reversal toggle, which vanilla only offers for the biotuned
  pawn. Age reversal cycles can still be started by hand.

## Building

From the monorepo root:

```shell
mage build biosculpter-anyone-can-use
```

The compiled assembly is written to `1.6/Assemblies/BiosculpterAnyoneCanUse.dll`.
RimWorld 1.7 loads the `1.6/` folder because the mod has no `1.7/` folder.
