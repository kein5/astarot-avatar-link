#!/bin/sh
# Builds the package's assets in the development project, then runs the checks.
#
#   sh Dev/build-and-check.sh <project folder> <output folder>
#
# UNITY is the editor to use (default: Unity Hub's 2022.3.22f1). The checks write report.md and
# pictures of the badges to the output folder, and fail with the editor's exit code.
set -eu
unset CDPATH
project=${1:?usage: build-and-check.sh <project folder> <output folder>}
case "$project" in -*) project=./$project ;; esac
out=${2:?usage: build-and-check.sh <project folder> <output folder>}
case "$out" in -*) out=./$out ;; esac
unity=${UNITY:-$HOME/Unity/Hub/Editor/2022.3.22f1/Editor/Unity}
mkdir -p "$out"
# Keep trailing newlines in the folder name through command substitution.
out=$(cd "$out" && printf '%s.' "$PWD")
out=${out%.}

"$unity" -batchmode -projectPath "$project" -logFile "$out/build.log" \
  -executeMethod Hicpacth.Dev.HicpacthBuilder.BuildFromCommandLine
echo "Built the assets (log: $out/build.log)"
"$unity" -batchmode -projectPath "$project" -logFile "$out/checks.log" \
  -executeMethod Hicpacth.Dev.HicpacthChecks.RunFromCommandLine -hicpacthOut "$out"
if [ ! -f "$out/report.md" ] || [ ! -s "$out/report.md" ]; then
  echo "Missing or empty check report: $out/report.md (log: $out/checks.log)" >&2
  exit 1
fi
echo "Checks passed (report: $out/report.md)"
