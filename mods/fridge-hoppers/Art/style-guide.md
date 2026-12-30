# Fridge hopper style guide

Measured from vanilla's `Hopper_north`, `_east` and `_south` (64 px, one cell).

- **Silhouette:** the same as vanilla's hopper in every view, so the two line up in a row.
- **Directions:** the spout points at the machine. It is at the top in north, on the right in east, and at the
  bottom in south. The game mirrors east to draw west.
- **Canvas:** `viewBox="0 0 128 128"`, exported at 128 px. The shape fills the canvas edge to edge.
- **Outline:** near-black `#0b0b0a`, about 6 units wide at 128.
- **Shading:** soft gradients, lit from the left, darker toward the right and the bottom.
- **What says "fridge":** cold blue interior, cooling coils on the back wall, frost along the front of the rim, and a
  blue band around the drum. Food covers the interior when the hopper is full, so the frost and the band have to
  carry it alone.
- **No status light.** The texture does not change with power, and the game already draws its own "no power" icon.
