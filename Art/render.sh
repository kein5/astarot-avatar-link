#!/bin/sh
# Renders the icons in Art/icons into the package's textures.
# Needs rsvg-convert (librsvg), ImageMagick 7 (magick) and the font "Noto Sans CJK JP" (Bold),
# which draws the translation mark. Run from anywhere: sh Art/render.sh
set -eu
unset CDPATH
here=$(cd "$(dirname "$0")" && pwd)
out="$here/../Packages/io.github.kein5.astarot-avatar-link/Runtime/Textures"
work=$(mktemp -d "${TMPDIR:-/tmp}/hicpacth-art.XXXXXX")
trap 'rm -rf "$work"' EXIT
mkdir -p "$out"

for name in badge-translating badge-speaking badge-voice-changer menu-show menu-place menu-place-head menu-place-chest menu-place-wrist; do
  rsvg-convert -w 256 -h 256 "$here/icons/$name.svg" -o "$work/$name.png"
done

# The badges' atlas, 512 x 512: translating top left, speaking top right, voice changer bottom left.
magick -size 256x256 xc:none "$work/empty.png"
magick \( "$work/badge-translating.png" "$work/badge-speaking.png" +append \) \
       \( "$work/badge-voice-changer.png" "$work/empty.png" +append \) \
       -append -define png:color-type=6 "$out/BadgeAtlas.png"

# The menu's icons, 256 x 256 each, and the ASTAROT app icon for the menu itself.
for name in menu-show menu-place menu-place-head menu-place-chest menu-place-wrist; do
  magick "$work/$name.png" -define png:color-type=6 "$out/Menu-${name#menu-}.png"
done
cp "$here/icons/astarot-icon-256.png" "$out/Menu-astarot.png"
echo "Wrote the textures to $out"
