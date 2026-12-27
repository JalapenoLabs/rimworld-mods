# Biosculpter Pod - Anyone Can Use

A RimWorld mod that adds an **Unassign** button to biosculpter pods, so anyone
can use a pod that is locked to someone else.

In the base game, a pod "biotunes" to whoever finishes a cycle in it. Their
cycles run 25% faster, but nobody else can use the pod for 80 days. Unassigning
releases the pod right away. Pods you leave alone keep their owner and bonus.

Requires **Harmony** and the **Ideology** DLC. Supports RimWorld 1.6 and 1.7.
Safe to add or remove mid-save.

## How it works

One Harmony postfix on `CompBiosculpterPod.CompGetGizmosExtra` adds the button
when the pod is biotuned. It opens a confirmation that states the speed bonus
being given up, read from the pod's def so it stays right when another mod
changes it. Confirming calls vanilla's own `SetBiotuned(null)`, the same call the
game makes when biotuning expires.

- **While someone is inside**, the button is disabled. The pod biotunes to its
  occupant again when the cycle ends, so unassigning would only slow it down.
- **Automatic age reversal** belongs to the biotuned pawn, so vanilla turns it off
  too. The confirmation says so when it is on.
- **The next cycle biotunes the pod again**, to whoever finishes it, as in the
  base game.

The button's label and icon are vanilla's own. The other text is in
`1.6/Languages/`, for all 29 languages RimWorld supports.

## Building

From the monorepo root:

```shell
mage build biosculpter-anyone-can-use
```

The compiled assembly is written to `1.6/Assemblies/BiosculpterAnyoneCanUse.dll`.
RimWorld 1.7 loads the `1.6/` folder because the mod has no `1.7/` folder.
