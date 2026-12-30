# Starship weapons style guide

Made to sit beside Odyssey's grav engine, shield generator and pilot console.

- **View.** Straight down. Buildings turn with the player's placement, so nothing in the art says which way is up,
  apart from the phaser's console, which marks the gunner's side.
- **Canvas.** 64 units per cell, filled edge to edge. Buildings export at 128 pixels per cell.
- **Line.** Near-black (`#0a0b0a`), 4 units around a building or a turret top, 1.5 to 2.5 inside it.
- **Metal.** Blue-grey plate, `#7f8e98` to `#47525b`. Raised parts run lighter and recesses near-black. Soft gradients,
  lit from the top left.
- **Glow.** The only strong colour, and it says which weapon it is: amber (`#ffb35c`, `#ff7a1f`) for phasers,
  red (`#ff7a5c`, `#ff5a3c`) for photons.
- **Turret tops.** Drawn aiming right. The game turns them a quarter turn, so right in the file is north in the game.
- **Beam.** The Tesseron's own beam and glow, tinted red in `PhaserEffects.xml`. The game's beam shader adds noise
  wherever a sprite is red, so a sprite that is red all the way across turns into a blotchy bar.
- **Torpedo in flight.** Uses an additive shader, so dark areas disappear.

Run `Art/export.sh` after any change. It also rebuilds the menu icons and the Workshop cover.
