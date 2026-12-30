#!/usr/bin/env bash
# Renders the SVG sources in Art/assets/ to the textures the game loads.
# Run it from any folder. It needs rsvg-convert and ImageMagick.
set -euo pipefail

cd "$(dirname "$0")/.."
assets="Art/assets"
things="1.6/Textures/Things"
commands="1.6/Textures/UI/StarshipWeapons"

mkdir -p "$things"/{Building,Mote,Projectile}/StarshipWeapons "$things/Item/StarshipWeapons/PhotonTorpedo" "$commands"

# render <source> <width> <height> <target>
render() {
  rsvg-convert --width "$2" --height "$3" "$assets/$1.svg" --output "$4.png"
}

building="$things/Building/StarshipWeapons"
render phaser-array/base 256 256 "$building/PhaserArray_Base"
render phaser-array/emitter 192 192 "$building/PhaserArray_Emitter"
render photon-launcher/base 256 384 "$building/PhotonLauncher_Base"
render photon-launcher/sensor 96 96 "$building/PhotonLauncher_Sensor"

for stack in a b c; do
  render "photon-torpedo/stack-$stack" 128 128 "$things/Item/StarshipWeapons/PhotonTorpedo/PhotonTorpedo_$stack"
done
render photon-torpedo/in-flight 256 256 "$things/Projectile/StarshipWeapons/PhotonTorpedo"

# The phaser's beam and glow are the game's own textures, tinted in PhaserEffects.xml.
render phaser-effects/scorch 64 64 "$things/Mote/StarshipWeapons/PhaserScorch"

render commands/salvo 128 128 "$commands/Salvo"
render commands/unload 128 128 "$commands/Unload"

# The build menu icons show each weapon assembled and aiming up. A top's size is its turretTopDrawSize in
# ShipWeapons.xml, at 128 pixels per cell.
magick "$building/PhaserArray_Base.png" \
  \( "$building/PhaserArray_Emitter.png" -rotate -90 -resize 154x154 \) \
  -gravity center -composite "$building/PhaserArray_MenuIcon.png"
magick "$building/PhotonLauncher_Base.png" \
  \( "$building/PhotonLauncher_Sensor.png" -rotate -90 -resize 90x90 \) \
  -gravity center -composite \
  -background none -extent 384x384 -resize 256x256 "$building/PhotonLauncher_MenuIcon.png"

if [[ -f Art/Preview.svg ]]; then
  rsvg-convert --width 1280 --height 720 Art/Preview.svg --output About/Preview.png
fi
