#!/usr/bin/env bash
set -euo pipefail

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mkdir -p "$work/repo/Dev" "$work/bin"
cp Dev/setup-dev-project.sh "$work/repo/Dev/"
printf '#!/bin/sh\nexit 0\n' > "$work/bin/vrc-get"
chmod +x "$work/bin/vrc-get"
export PATH="$work/bin:$PATH"
cd "$work"
ln -s repo alias

for path in repo repo/Dev alias/child; do
  if sh repo/Dev/setup-dev-project.sh "$path" 2>error.log; then
    echo "Setup accepted an in-repository project: $path" >&2
    exit 1
  fi
  grep -F 'outside the repository' error.log
  test ! -e "$path/Packages"
  test ! -e "$path/ProjectSettings"
done

sh repo/Dev/setup-dev-project.sh "repo sibling"
test -s "repo sibling/Packages/manifest.json"
test -s "repo sibling/ProjectSettings/ProjectVersion.txt"
