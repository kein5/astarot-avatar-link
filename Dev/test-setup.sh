#!/usr/bin/env bash
set -euo pipefail

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mkdir -p "$work/repo/Dev" "$work/bin"
cp Dev/setup-dev-project.sh "$work/repo/Dev/"
cp Dev/build-and-check.sh "$work/"
mkdir -p "$work/existing/Packages"
echo original > "$work/existing/Packages/manifest.json"
if PATH="$work/bin" /bin/sh "$work/repo/Dev/setup-dev-project.sh" "$work/existing" 2>"$work/error.log"; then
  echo "Setup succeeded without vrc-get" >&2
  exit 1
fi
grep -F 'Install vrc-get' "$work/error.log"
grep -Fx original "$work/existing/Packages/manifest.json"
test ! -e "$work/existing/ProjectSettings"

cat > "$work/bin/vrc-get" <<'SH'
#!/bin/sh
set -eu
if [ -n "${MOCK_VRC_GET_INSTALL_LOG:-}" ]; then
  printf '%s\n' "$3" >> "$MOCK_VRC_GET_INSTALL_LOG"
  if [ "$3" = nadena.dev.ndmf ]; then
    exit 19
  fi
fi
SH
chmod +x "$work/bin/vrc-get"
export PATH="$work/bin:$PATH"
unset MOCK_VRC_GET_INSTALL_LOG
cd "$work"
# An NDMF failure must stop setup before Modular Avatar and preserve the exit status.
status=0
MOCK_VRC_GET_INSTALL_LOG="$work/install.log" sh repo/Dev/setup-dev-project.sh failed-install >setup.txt || status=$?
test "$status" -eq 19
printf '%s\n' com.vrchat.avatars nadena.dev.ndmf | diff -u - install.log
if grep -F 'Created ' setup.txt; then
  echo "Setup reported success after a failed install" >&2
  exit 1
fi

# The mock installer leaves the manifest untouched, exposing only setup's writes.
manifest=failed-install/Packages/vpm-manifest.json
jq -e '. == {"dependencies": {}, "locked": {}}' "$manifest" >/dev/null
echo '{"dependencies":{"example":{"version":"1.0.0"}},"locked":{"example":{"version":"1.0.0"}}}' >original.json
cp original.json "$manifest"
sh repo/Dev/setup-dev-project.sh failed-install
cmp original.json "$manifest"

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

sh repo/Dev/setup-dev-project.sh -project
test -s ./-project/Packages/manifest.json

target=$'existing\n'
sh repo/Dev/setup-dev-project.sh "$target"
test -s "$target/Packages/manifest.json"
grep -Fx original existing/Packages/manifest.json
test ! -e existing/ProjectSettings

sh repo/Dev/setup-dev-project.sh "repo sibling"
test -s "repo sibling/Packages/manifest.json"
test -s "repo sibling/ProjectSettings/ProjectVersion.txt"

quoted='repo "test"\folder'
mv repo "$quoted"
sh "$quoted/Dev/setup-dev-project.sh" project
jq -e --arg repo "$(pwd -P)/$quoted" '
  .dependencies["io.github.kein5.astarot-avatar-link"] == ("file:" + $repo + "/Packages/io.github.kein5.astarot-avatar-link") and
  .dependencies["io.github.kein5.astarot-avatar-link.dev"] == ("file:" + $repo + "/Dev/io.github.kein5.astarot-avatar-link.dev")
' project/Packages/manifest.json

invalid=$'repo\n'
mv "$quoted" "$invalid"
if sh "$invalid/Dev/setup-dev-project.sh" invalid-project 2>error.log; then
  echo "Setup accepted a newline in the repository path" >&2
  exit 1
fi
grep -F 'control characters' error.log
test ! -e invalid-project

cat > "$work/bin/unity" <<'SH'
#!/bin/sh
set -eu
while [ "$#" -gt 0 ]; do
  case "$1" in
    -projectPath) test -d "$2" && test "${2#-}" = "$2" || exit 9 ;;
    -logFile)
      touch "$2"
      case "$2" in
        */build.log) exit "${MOCK_UNITY_BUILD_STATUS:-0}" ;;
        */checks.log) test "${MOCK_UNITY_CHECK_STATUS:-0}" -eq 0 || exit "$MOCK_UNITY_CHECK_STATUS" ;;
      esac
      ;;
    -hicpacthOut)
      case "${MOCK_REPORT:-normal}" in
        missing) ;;
        empty) touch "$2/report.md" ;;
        normal) echo "Mock report" > "$2/report.md" ;;
      esac
      ;;
  esac
  shift
done
SH
chmod +x "$work/bin/unity"
UNITY="$work/bin/unity" sh "$work/build-and-check.sh" -project -results
test -f ./-results/report.md

out=$'check results\n'
mkdir "check results"
UNITY="$work/bin/unity" sh "$work/build-and-check.sh" project "$out"
for file in build.log checks.log report.md; do
  test -f "$out/$file"
  test ! -e "check results/$file"
done

for kind in missing empty; do
  if UNITY="$work/bin/unity" MOCK_REPORT="$kind" sh "$work/build-and-check.sh" project "$kind" >report.txt 2>&1; then
    echo "Checks passed with a $kind report" >&2
    exit 1
  fi
  grep -F "$kind/report.md" report.txt
done

status=0
UNITY="$work/bin/unity" MOCK_UNITY_BUILD_STATUS=17 sh "$work/build-and-check.sh" project failed-build >build.txt || status=$?
test "$status" -eq 17
test ! -e failed-build/checks.log
test ! -e failed-build/report.md

status=0
UNITY="$work/bin/unity" MOCK_UNITY_CHECK_STATUS=23 sh "$work/build-and-check.sh" project failed-checks >checks.txt || status=$?
test "$status" -eq 23
test -f failed-checks/build.log
test -f failed-checks/checks.log
if grep -F 'Checks passed' build.txt checks.txt; then
  echo "A failed run reported success" >&2
  exit 1
fi
