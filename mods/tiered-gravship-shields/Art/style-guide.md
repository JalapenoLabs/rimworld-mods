# Gravship shield generator style guide

Measured from vanilla's `GravshipShieldGenerator` (192 x 192, 64 px per tile).

- **One view.** The building does not rotate, so each tier has a single `top.svg`.
- **Same machine, upgraded.** Every tier keeps vanilla's square chassis, dome, top opening and door, in the same
  places. A higher tier adds parts to it.
- **Canvas.** `viewBox="0 0 192 192"`, filled edge to edge. Exports are 384 x 384, so they stay sharp zoomed in.
- **Line.** Only the chassis has a heavy near-black edge (`#0a0b0a`). Lines inside it are 1 to 1.5 units.
- **Light.** Soft gradients, lit from the top and slightly right, darker toward the bottom.
- **Colour.** Muted metals. The only bright colour is the glow, which matches the tier's shield: grey, blue, amber.
- **No faces.** Round lamps in the corners read as eyes and long sloped ones as a smile, so tier 3 uses slits.

## Export

Run from the mod folder:

```shell
rsvg-convert -w 384 -h 384 Art/assets/tier-2/top.svg -o 1.6/Textures/Things/Building/GravshipShieldGeneratorTierTwo.png
rsvg-convert -w 384 -h 384 Art/assets/tier-3/top.svg -o 1.6/Textures/Things/Building/GravshipShieldGeneratorTierThree.png
rsvg-convert -w 1280 -h 720 Art/Preview.svg -o About/Preview.png
```

`Art/Preview.svg` links the two sprites, so export it again whenever one of them changes. It uses Noto Sans.
