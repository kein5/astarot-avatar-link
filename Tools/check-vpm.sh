#!/usr/bin/env bash
# Resolve the published package's ranges independently of the development project's pins.
set -euo pipefail

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
project="$work/project"
package=io.github.kein5.astarot-avatar-link
mkdir -p "$work/home" "$project/Assets" "$project/ProjectSettings" "$project/Packages/$package"
printf 'm_EditorVersion: 2022.3.22f1\n' > "$project/ProjectSettings/ProjectVersion.txt"
printf '{"dependencies":{},"locked":{}}\n' > "$project/Packages/vpm-manifest.json"
cp "Packages/$package/package.json" "$project/Packages/$package/"

(
  export HOME="$work/home" XDG_DATA_HOME="$work/data"
  vrc-get repo add https://vpm.nadena.dev/vpm.json
  vrc-get resolve --project "$project"
)
# A successful but empty resolution would leave the package unchecked.
jq -e --slurpfile manifest "$project/Packages/$package/package.json" '
  ($manifest[0].vpmDependencies | keys) as $required |
  ($required | length) > 0 and ($required - (.locked | keys) | length) == 0
' "$project/Packages/vpm-manifest.json"
