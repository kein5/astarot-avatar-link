#!/bin/sh
# Creates the Unity project used to build and check ASTAROT Avatar Link, outside the repository.
#
#   sh Dev/setup-dev-project.sh <project folder>
#
# The project gets the VRChat Avatars SDK, NDMF and Modular Avatar at the versions below (each
# released at least 14 days before it was pinned), and references this repository's package and
# its development package by path, so edits in the repository show in the project.
# The VRChat SDK needs every built-in module of Unity and the test framework (its editor tests),
# as in VCC's avatar template.
# Needs vrc-get (https://github.com/vrc-get/vrc-get) with the VRChat and bd_ (Modular Avatar)
# repositories added. Unity 2022.3.22f1 opens it.
set -eu
# Keep relative paths starting with a dash from being read as options.
project=${1:?usage: setup-dev-project.sh <project folder>}
case "$project" in -*) project=./$project ;; esac
if ! command -v vrc-get >/dev/null 2>&1; then
  echo "Install vrc-get and add it to PATH before creating the Unity project." >&2
  exit 1
fi
unset CDPATH
# Preserve any trailing newlines until the path has been checked.
repo=$(cd -P "$(dirname "$0")/.." && printf '%s.' "$PWD")
repo=${repo%.}
case "$repo" in
  *[[:cntrl:]]*)
    echo "The repository path must not contain control characters." >&2
    exit 1
    ;;
esac
json_repo=$(printf '%s\n' "$repo" | sed 's/["\\]/\\&/g')
mkdir -p "$project"
cd -P "$project"
project=$PWD
case "$project" in
  "$repo"|"$repo"/*)
    echo "Choose a Unity project folder outside the repository: $repo" >&2
    exit 1
    ;;
esac

VRCHAT_AVATARS=3.10.6
NDMF=1.14.8
MODULAR_AVATAR=1.18.7

mkdir -p "$project/Assets" "$project/Packages" "$project/ProjectSettings"
printf 'm_EditorVersion: 2022.3.22f1\nm_EditorVersionWithRevision: 2022.3.22f1 (887be4894c44)\n' > "$project/ProjectSettings/ProjectVersion.txt"
cat > "$project/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.unity.test-framework": "1.1.33",
    "com.unity.textmeshpro": "3.0.6",
    "com.unity.timeline": "1.7.5",
    "com.unity.ugui": "1.0.0",
    "com.unity.modules.ai": "1.0.0",
    "com.unity.modules.androidjni": "1.0.0",
    "com.unity.modules.animation": "1.0.0",
    "com.unity.modules.assetbundle": "1.0.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.cloth": "1.0.0",
    "com.unity.modules.director": "1.0.0",
    "com.unity.modules.imageconversion": "1.0.0",
    "com.unity.modules.imgui": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.particlesystem": "1.0.0",
    "com.unity.modules.physics": "1.0.0",
    "com.unity.modules.physics2d": "1.0.0",
    "com.unity.modules.screencapture": "1.0.0",
    "com.unity.modules.terrain": "1.0.0",
    "com.unity.modules.terrainphysics": "1.0.0",
    "com.unity.modules.tilemap": "1.0.0",
    "com.unity.modules.ui": "1.0.0",
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.umbra": "1.0.0",
    "com.unity.modules.unityanalytics": "1.0.0",
    "com.unity.modules.unitywebrequest": "1.0.0",
    "com.unity.modules.unitywebrequestassetbundle": "1.0.0",
    "com.unity.modules.unitywebrequestaudio": "1.0.0",
    "com.unity.modules.unitywebrequesttexture": "1.0.0",
    "com.unity.modules.unitywebrequestwww": "1.0.0",
    "com.unity.modules.vehicles": "1.0.0",
    "com.unity.modules.video": "1.0.0",
    "com.unity.modules.vr": "1.0.0",
    "com.unity.modules.wind": "1.0.0",
    "com.unity.modules.xr": "1.0.0",
    "io.github.kein5.astarot-avatar-link": "file:$json_repo/Packages/io.github.kein5.astarot-avatar-link",
    "io.github.kein5.astarot-avatar-link.dev": "file:$json_repo/Dev/io.github.kein5.astarot-avatar-link.dev"
  }
}
JSON
[ -f "$project/Packages/vpm-manifest.json" ] || echo '{"dependencies":{},"locked":{}}' > "$project/Packages/vpm-manifest.json"
vrc-get install --yes com.vrchat.avatars "$VRCHAT_AVATARS"
vrc-get install --yes nadena.dev.ndmf "$NDMF"
vrc-get install --yes nadena.dev.modular-avatar "$MODULAR_AVATAR"
echo "Created $project. Open it with Unity 2022.3.22f1, or run Dev/build-and-check.sh."
