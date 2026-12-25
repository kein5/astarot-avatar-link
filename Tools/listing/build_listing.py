#!/usr/bin/env python3
"""Builds the VPM listing (index.json) of ASTAROT Avatar Link from the repository's releases.

Each published release that carries the package's zip and its package.json becomes one version in
the listing, with the zip's URL and SHA-256. Drafts are left out. Standard library only.

    GITHUB_TOKEN=... python3 Tools/listing/build_listing.py --repo kein5/astarot-avatar-link --out site

Writes <out>/index.json and <out>/index.html (a page with the link that adds the listing to VCC).
"""

from __future__ import annotations

import argparse
import hashlib
import html
import json
import os
import pathlib
import re
import tempfile
import urllib.parse
import urllib.request

PACKAGE = "io.github.kein5.astarot-avatar-link"
SEMVER_RE = re.compile(
    r"^([0-9]+)\.([0-9]+)\.([0-9]+)"
    r"(?:-([0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*))?"
    r"(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$"
)
LISTING = {
    "name": "ASTAROT Avatar Link",
    "id": "io.github.kein5.astarot-avatar-link",
    "author": "kein5",
}


def fetch(url: str, token: str | None, accept: str = "application/vnd.github+json") -> bytes:
    request = urllib.request.Request(url, headers={"Accept": accept, "User-Agent": "astarot-avatar-link-listing"})
    if token:
        # Asset downloads redirect to another host, and urllib copies normal headers there.
        request.add_unredirected_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(request, timeout=60) as response:
        return response.read()


def releases(repo: str, token: str | None) -> list[dict]:
    found: list[dict] = []
    page = 1
    while True:
        batch = json.loads(fetch(f"https://api.github.com/repos/{repo}/releases?per_page=100&page={page}", token))
        if not isinstance(batch, list) or not all(isinstance(item, dict) for item in batch):
            raise ValueError(f"Invalid GitHub releases page {page}: expected an array of objects")
        found.extend(batch)
        if len(batch) < 100:
            return found
        page += 1


def download_asset(asset: dict, token: str | None) -> bytes:
    data = fetch(asset["url"], token, accept="application/octet-stream")
    expected = asset.get("size")
    if expected is not None and len(data) != expected:
        raise ValueError(f"{asset['name']}: expected {expected} bytes, received {len(data)}")
    return data


def valid_download_url(url: object) -> bool:
    if not isinstance(url, str) or any(c.isspace() or not c.isprintable() for c in url):
        return False
    try:
        parsed = urllib.parse.urlsplit(url)
        return (
            parsed.scheme == "https" and bool(parsed.hostname)
            and parsed.port != 0 and bool(parsed.path.strip("/"))
        )
    except ValueError:
        return False


def build(repo: str, token: str | None) -> dict:
    owner, name = repo.split("/", 1)
    versions: dict[str, dict] = {}
    for release in releases(repo, token):
        if release.get("draft"):
            continue
        files = release.get("assets")
        if not isinstance(files, list) or not all(
            isinstance(asset, dict) and isinstance(asset.get("name"), str) and asset["name"]
            for asset in files
        ):
            raise ValueError(f"Invalid assets for GitHub release {release.get('id', 'unknown')}")
        assets = {asset["name"]: asset for asset in files}
        manifest_asset = assets.get("package.json")
        if manifest_asset is None:
            continue
        manifest = json.loads(download_asset(manifest_asset, token))
        if not isinstance(manifest, dict) or manifest.get("name") != PACKAGE:
            continue
        version = manifest.get("version")
        if not isinstance(version, str) or not version:
            continue
        zip_name = f"{PACKAGE}-{version}.zip"
        zip_asset = assets.get(zip_name)
        if zip_asset is None:
            continue
        url = zip_asset.get("browser_download_url")
        if not valid_download_url(url):
            raise ValueError(f"Invalid download URL for {zip_name}")
        data = download_asset(zip_asset, token)
        manifest["url"] = url
        manifest["zipSHA256"] = hashlib.sha256(data).hexdigest()
        versions[version] = manifest
    return {
        **LISTING,
        "url": f"https://{owner.lower()}.github.io/{name}/index.json",
        "packages": {PACKAGE: {"versions": versions}},
    }


def _version_sort_key(version: str) -> tuple:
    match = SEMVER_RE.fullmatch(version)
    if match is None:
        return (0, (), 0, (), version)
    core = (int(match.group(1)), int(match.group(2)), int(match.group(3)))
    prerelease = match.group(4)
    if prerelease is None:
        return (1, core, 1, (), version)
    parts = tuple(
        (0, int(part), "") if part.isdigit() else (1, 0, part)
        for part in prerelease.split(".")
    )
    return (1, core, 0, parts, version)


def page(listing: dict) -> str:
    url = listing["url"]
    versions = sorted(listing["packages"][PACKAGE]["versions"], key=_version_sort_key, reverse=True)
    items = "".join(f"<li>{html.escape(v)}</li>" for v in versions) or "<li>No release yet.</li>"
    return f"""<!doctype html>
<html lang="en">
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>ASTAROT Avatar Link</title>
<h1>ASTAROT Avatar Link</h1>
<p>A VPM listing for VRChat Creator Companion (VCC) and ALCOM.</p>
<p><a href="vcc://vpm/addRepo?url={html.escape(url)}">Add to VCC</a> or add this URL by hand: <code>{html.escape(url)}</code></p>
<h2>Versions</h2>
<ul>{items}</ul>
<p><a href="https://github.com/{html.escape(LISTING['author'])}/astarot-avatar-link">Source and instructions</a></p>
</html>
"""


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--repo", required=True, help="owner/name of the GitHub repository")
    parser.add_argument("--out", required=True, help="folder to write index.json and index.html to")
    args = parser.parse_args()
    listing = build(args.repo, os.environ.get("GITHUB_TOKEN"))
    out = pathlib.Path(args.out)
    out.mkdir(parents=True, exist_ok=True)
    # Finish both writes before replacing either file in the output directory.
    with tempfile.TemporaryDirectory(dir=out) as tmp:
        staged = pathlib.Path(tmp)
        index = json.dumps(listing, indent=2, ensure_ascii=False) + "\n"
        (staged / "index.json").write_text(index, encoding="utf-8")
        (staged / "index.html").write_text(page(listing), encoding="utf-8")
        for name in ("index.html", "index.json"):
            (staged / name).replace(out / name)
    count = len(listing["packages"][PACKAGE]["versions"])
    print(f"Wrote {out / 'index.json'} with {count} version(s)")


if __name__ == "__main__":
    main()
