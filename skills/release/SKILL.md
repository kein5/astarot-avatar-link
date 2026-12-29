---
name: release
description: Prepare, publish and verify ASTAROT Avatar Link releases on GitHub and the VPM listing. For preparation or review requests, stop before publication.
---

# Release ASTAROT Avatar Link

Work in `kein5/astarot-avatar-link`. Run commands from the repository root in
Bash with `set -euo pipefail`. Keep the variables in the same session.
Publish only when the maintainer has authorized the version and publication.

## Prepare the version

1. Fetch `origin` and tags. Start from `develop`. Review changes since the
   previous release and choose an unused version accepted by
   `Tools/release/version.jq`. Update the shipped package's `package.json`
   and `CHANGELOG.md`. Update both package badge URLs and alt texts in
   `README.md` (double hyphens in the badge URL). Preserve the separate
   minimum ASTAROT version unless compatibility changed.
2. Run `mise run check`, `mise exec -- python3 -m unittest discover -s Tools/release`,
   `mise exec -- python3 -m unittest discover -s Tools/listing` and
   `bash Dev/test-setup.sh`. Record Unity and VRChat verification separately.
3. Merge the reviewed bump into `develop`, then the reviewed release PR from
   `develop` into `main` after CI passes. Use merge commits. Fetch again and
   inspect the exact release commit in a clean checkout.

```bash
repo=kein5/astarot-avatar-link
pkg=io.github.kein5.astarot-avatar-link
git fetch origin main --tags
sha=$(git rev-parse origin/main)
test "$(git rev-parse HEAD)" = "$sha"
test -z "$(git status --porcelain)"
version=$(jq -ser --arg package "$pkg" -f Tools/release/version.jq "Packages/$pkg/package.json")
tag=v$version
zip="$pkg-$version.zip"
printf '%s %s\n' "$tag" "$sha"
git ls-remote --tags origin "refs/tags/$tag"
gh release list -R "$repo" --limit 100
```

## Publish the tag and release

Confirm the printed version and SHA match the approved release. Check for
an existing tag, release or draft (including older pages), and active
release runs. Stop on a conflict or an API error. Keep main unchanged
during dispatch. Run `gh workflow run release.yml -R "$repo" --ref main`
once. Identify the new dispatch by workflow, time and head SHA with
`gh run list -R "$repo" --workflow release.yml --event workflow_dispatch --branch main`.
Watch its ID with `gh run watch RUN_ID -R "$repo" --exit-status`.

The workflow attests the ZIP, creates a draft targeting the run SHA,
checks both assets and publishes it, creating the tag. Never pre-create
or move the tag. On failure inspect the run and draft before retrying.
Get approval before deleting a failed draft. If already published,
resume verification and listing only. Ship corrections in a new version.

## Read back the published files

```bash
git fetch origin "refs/tags/$tag"
test "$(git rev-parse 'FETCH_HEAD^{commit}')" = "$sha"
gh release view "$tag" -R "$repo" --json isDraft,assets,url |
  jq -e --arg zip "$zip" '.isDraft == false and ([.assets[].name] | sort) == ([$zip,"package.json"] | sort)'
out=$(mktemp -d)
gh release download "$tag" -R "$repo" -D "$out" -p "$zip" -p package.json
gh attestation verify "$out/$zip" -R "$repo"
unzip -t "$out/$zip"
unzip -p "$out/$zip" package.json | cmp - "$out/package.json"
cmp "$out/package.json" "Packages/$pkg/package.json"
```

## Refresh VPM and verify Pages

Publication with `GITHUB_TOKEN` does not trigger the listing workflow.
Dispatch `gh workflow run listing.yml -R "$repo" --ref main` manually.
Identify and watch the new run as above using `listing.yml`. Wait for
both build and deploy to succeed. Read the public site back.

```bash
site=https://kein5.github.io/astarot-avatar-link
curl -fsSL "$site/" -o "$out/index.html"
grep -F "$version" "$out/index.html"
digest=$(sha256sum "$out/$zip" | cut -d' ' -f1)
curl -fsSL "$site/index.json" | jq -e --arg p "$pkg" --arg v "$version" \
  --arg url "https://github.com/$repo/releases/download/$tag/$zip" --arg digest "$digest" '
  .packages[$p].versions[$v] |
  .name == $p and .version == $v and .url == $url and .zipSHA256 == $digest'
```

Retry stale Pages reads for a few minutes. If still stale, inspect the
listing build logs for a skipped asset. Report the SHA, tag, release and
run URLs, digest, listing URL and any outstanding checks.
