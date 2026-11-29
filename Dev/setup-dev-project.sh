#!/bin/sh
# Creates the Unity project used to build and check ASTAROT Avatar Link, outside the repository.
#
#   sh Dev/setup-dev-project.sh <project folder>
#
# The project gets the VRChat Avatars SDK, NDMF and Modular Avatar at the versions below (each
# released at least 14 days before it was pinned), and references this repository's package and
# its development package by path, so edits in the repository show in the project.
# Needs vrc-get (https://github.com/vrc-get/vrc-get) with the VRChat and bd_ (Modular Avatar)
# repositories added. Unity 2022.3.22f1 opens it.
set -eu
project=${1:?usage: setup-dev-project.sh <project folder>}
repo=$(cd "$(dirname "$0")/.." && pwd)

VRCHAT_AVATARS=3.10.6
NDMF=1.14.8
MODULAR_AVATAR=1.18.7

mkdir -p "$project/Assets" "$project/Packages" "$project/ProjectSettings"
printf 'm_EditorVersion: 2022.3.22f1\nm_EditorVersionWithRevision: 2022.3.22f1 (887be4894c44)\n' > "$project/ProjectSettings/ProjectVersion.txt"
cat > "$project/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.unity.ugui": "1.0.0",
    "com.unity.modules.animation": "1.0.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.imageconversion": "1.0.0",
    "com.unity.modules.imgui": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.particlesystem": "1.0.0",
    "com.unity.modules.physics": "1.0.0",
    "com.unity.modules.ui": "1.0.0",
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.unitywebrequest": "1.0.0",
    "com.unity.modules.vr": "1.0.0",
    "com.unity.modules.xr": "1.0.0",
    "io.github.kein5.hicpacth": "file:$repo/Packages/io.github.kein5.hicpacth",
    "io.github.kein5.hicpacth.dev": "file:$repo/Dev/io.github.kein5.hicpacth.dev"
  }
}
JSON
[ -f "$project/Packages/vpm-manifest.json" ] || echo '{"dependencies":{},"locked":{}}' > "$project/Packages/vpm-manifest.json"
cd "$project"
vrc-get install --yes com.vrchat.avatars "$VRCHAT_AVATARS"
vrc-get install --yes nadena.dev.ndmf "$NDMF"
vrc-get install --yes nadena.dev.modular-avatar "$MODULAR_AVATAR"
echo "Created $project. Open it with Unity 2022.3.22f1, or run Dev/build-and-check.sh."
