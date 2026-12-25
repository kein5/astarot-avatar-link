"""Tests for build_listing.py. Standard library only.

    python3 -m unittest discover -s Tools/listing
"""

from __future__ import annotations

import hashlib
import http.server
import json
from pathlib import Path
import re
import tempfile
import threading
import unittest
from unittest import mock

import build_listing


class FetchTest(unittest.TestCase):
    def serve(self, host: str, status: int, headers: dict[str, str], body: bytes) -> tuple[str, list[str | None]]:
        """Starts a server that always gives this answer. Returns its URL and the Authorization of each request."""
        received: list[str | None] = []

        class Handler(http.server.BaseHTTPRequestHandler):
            def do_GET(self) -> None:
                received.append(self.headers.get("Authorization"))
                self.send_response(status)
                for name, value in headers.items():
                    self.send_header(name, value)
                self.send_header("Content-Length", str(len(body)))
                self.end_headers()
                self.wfile.write(body)

            def log_message(self, *args: object) -> None:
                pass

        server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Handler)
        self.addCleanup(server.server_close)
        self.addCleanup(server.shutdown)
        threading.Thread(target=server.serve_forever, daemon=True).start()
        return f"http://{host}:{server.server_port}/", received

    def test_token_stays_with_the_api_when_an_asset_redirects_to_storage(self) -> None:
        storage_url, storage_received = self.serve("localhost", 200, {}, b"asset")
        api_url, api_received = self.serve("127.0.0.1", 302, {"Location": storage_url}, b"")

        self.assertEqual(build_listing.fetch(api_url, "secret"), b"asset")

        self.assertEqual(api_received, ["Bearer secret"])
        self.assertEqual(storage_received, [None])


class OutputTest(unittest.TestCase):
    def test_page_generation_failure_preserves_both_existing_files(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            site = Path(tmp)
            for name in ("index.json", "index.html"):
                (site / name).write_text(f"old {name}", encoding="utf-8")
            with (
                mock.patch("sys.argv", ["build_listing.py", "--repo", "owner/repo", "--out", tmp]),
                mock.patch.object(build_listing, "releases", return_value=[]),
                mock.patch.object(build_listing, "page", side_effect=ValueError("cannot render")),
                self.assertRaisesRegex(ValueError, "cannot render"),
            ):
                build_listing.main()

            self.assertCountEqual([p.name for p in site.iterdir()], ["index.json", "index.html"])
            for name in ("index.json", "index.html"):
                self.assertEqual((site / name).read_text(encoding="utf-8"), f"old {name}")

    def test_registration_links_and_versions_match_the_written_index(self) -> None:
        package = build_listing.PACKAGE
        releases = []
        responses = {}
        for version in ("0.9.0", "0.10.0"):
            manifest = f"https://api.test/{version}/package.json"
            archive = f"https://api.test/{version}/package.zip"
            releases.append({"assets": [
                {"name": "package.json", "url": manifest},
                {"name": f"{package}-{version}.zip", "url": archive, "browser_download_url": archive},
            ]})
            responses[manifest] = json.dumps({"name": package, "version": version}).encode()
            responses[archive] = b"zip"

        with tempfile.TemporaryDirectory() as tmp:
            site = Path(tmp) / "listing site"
            with (
                mock.patch("sys.argv", ["build_listing.py", "--repo", "Kein5/astarot-avatar-link", "--out", str(site)]),
                mock.patch.object(build_listing, "releases", return_value=releases),
                mock.patch.object(build_listing, "fetch", side_effect=lambda url, token, accept: responses[url]),
                mock.patch("builtins.print"),
            ):
                build_listing.main()

            listing = json.loads((site / "index.json").read_text(encoding="utf-8"))
            page = (site / "index.html").read_text(encoding="utf-8")
            url = listing["url"]
            self.assertEqual(url, "https://kein5.github.io/astarot-avatar-link/index.json")
            self.assertIn(f'href="vcc://vpm/addRepo?url={url}"', page)
            self.assertIn(f"<code>{url}</code>", page)
            versions = listing["packages"][package]["versions"]
            self.assertCountEqual(versions, ["0.9.0", "0.10.0"])
            self.assertCountEqual(re.findall(r"<li>(.*?)</li>", page), versions)


class PageTest(unittest.TestCase):
    def listing_with(self, versions: list[str]) -> dict:
        return {
            **build_listing.LISTING,
            "url": "https://kein5.github.io/astarot-avatar-link/index.json",
            "packages": {build_listing.PACKAGE: {"versions": {v: {"version": v} for v in versions}}},
        }

    def rendered_versions(self, versions: list[str]) -> list[str]:
        return re.findall(r"<li>(.*?)</li>", build_listing.page(self.listing_with(versions)))

    def test_orders_multi_digit_versions_newest_first(self) -> None:
        self.assertEqual(
            self.rendered_versions(["0.8.0", "0.9.0", "0.10.0", "0.10.2", "0.10.10", "1.0.0"]),
            ["1.0.0", "0.10.10", "0.10.2", "0.10.0", "0.9.0", "0.8.0"],
        )

    def test_orders_prereleases_below_their_release(self) -> None:
        self.assertEqual(
            self.rendered_versions([
                "1.0.0-alpha",
                "1.0.0-beta.2",
                "1.0.0-beta.10",
                "1.0.0-beta",
                "1.0.0-rc.1",
                "1.0.0",
                "0.9.0",
            ]),
            [
                "1.0.0",
                "1.0.0-rc.1",
                "1.0.0-beta.10",
                "1.0.0-beta.2",
                "1.0.0-beta",
                "1.0.0-alpha",
                "0.9.0",
            ],
        )

    def test_handles_empty_versions(self) -> None:
        self.assertEqual(self.rendered_versions([]), ["No release yet."])

    def test_places_non_semver_versions_below_semver_without_crashing(self) -> None:
        self.assertEqual(
            self.rendered_versions(["unversioned", "0.8.0", "0.10.0+build.1"]),
            ["0.10.0+build.1", "0.8.0", "unversioned"],
        )


class BuildTest(unittest.TestCase):
    def test_build_includes_valid_release_and_skips_drafts_and_invalid_manifests(self) -> None:
        zip_bytes = b"fake-zip-payload"
        release_list = [
            {"assets": [{"name": "package.json", "url": "https://api.test/null/pkg"}]},
            {"assets": [{"name": "package.json", "url": "https://api.test/array/pkg"}]},
            {
                "draft": True,
                "assets": [
                    {"name": "package.json", "url": "https://api.test/draft/pkg"},
                    {"name": f"{build_listing.PACKAGE}-0.9.0.zip", "url": "https://api.test/draft/zip", "browser_download_url": "https://dl.test/draft.zip"},
                ],
            },
            {
                "draft": False,
                "assets": [],
            },
            {
                "draft": False,
                "assets": [
                    {"name": "package.json", "url": "https://api.test/other/pkg"},
                ],
            },
            {
                "draft": False,
                "assets": [
                    {"name": "package.json", "url": "https://api.test/no-version/pkg"},
                ],
            },
            {
                "draft": False,
                "assets": [
                    {"name": "package.json", "url": "https://api.test/no-zip/pkg"},
                ],
            },
            {
                "draft": False,
                "assets": [
                    {"name": "package.json", "url": "https://api.test/ok/pkg"},
                    {
                        "name": f"{build_listing.PACKAGE}-0.8.0.zip",
                        "url": "https://api.test/ok/zip",
                        "size": len(zip_bytes),
                        "browser_download_url": "https://dl.test/0.8.0.zip",
                    },
                ],
            },
        ]
        responses = {
            "https://api.github.com/repos/kein5/astarot-avatar-link/releases?per_page=100&page=1": json.dumps(release_list).encode(),
            "https://api.github.com/repos/kein5/astarot-avatar-link/releases?per_page=100&page=2": b"[]",
            "https://api.test/null/pkg": b"null",
            "https://api.test/array/pkg": b"[]",
            "https://api.test/other/pkg": json.dumps({"name": "other.package", "version": "1.0.0"}).encode(),
            "https://api.test/no-version/pkg": json.dumps({"name": build_listing.PACKAGE}).encode(),
            "https://api.test/no-zip/pkg": json.dumps({"name": build_listing.PACKAGE, "version": "0.7.0"}).encode(),
            "https://api.test/ok/pkg": json.dumps({"name": build_listing.PACKAGE, "version": "0.8.0"}).encode(),
            "https://api.test/ok/zip": zip_bytes,
        }

        with mock.patch.object(build_listing, "fetch", side_effect=lambda url, token, accept="application/vnd.github+json": responses[url]):
            listing = build_listing.build("kein5/astarot-avatar-link", "tok")

        versions = listing["packages"][build_listing.PACKAGE]["versions"]
        self.assertEqual(list(versions.keys()), ["0.8.0"])
        self.assertEqual(versions["0.8.0"]["url"], "https://dl.test/0.8.0.zip")
        self.assertEqual(versions["0.8.0"]["zipSHA256"], hashlib.sha256(zip_bytes).hexdigest())

    def test_build_rejects_incomplete_downloads_before_listing_a_version(self) -> None:
        package = build_listing.PACKAGE
        manifest = json.dumps({"name": package, "version": "1.0.0"}).encode()
        archive = f"{package}-1.0.0.zip"
        release = {"assets": [
            {"name": "package.json", "url": "manifest", "size": len(manifest)},
            {"name": archive, "url": "archive", "size": 4, "browser_download_url": "https://dl.test/file.zip"},
        ]}
        for downloads, asset in [([manifest[:-1]], "package.json"), ([manifest, b"zip"], archive)]:
            with (
                mock.patch.object(build_listing, "releases", return_value=[release]),
                mock.patch.object(build_listing, "fetch", side_effect=downloads),
                self.assertRaises(ValueError) as error,
            ):
                build_listing.build("owner/repo", None)
            self.assertIn(asset, str(error.exception))

    def test_build_rejects_unusable_zip_links_before_downloading_the_archive(self) -> None:
        package = build_listing.PACKAGE
        manifest = json.dumps({"name": package, "version": "1.0.0"}).encode()
        archive = f"{package}-1.0.0.zip"
        for url in (
            None, "", 42, "/relative.zip", "https:///missing-host", "https://dl.test/a b.zip",
            "https://dl.test:abc/file.zip", "https://[bad/file.zip", "https://dl.test/", "http://dl.test/file.zip",
        ):
            with self.subTest(url=url):
                release = {"assets": [
                    {"name": "package.json", "url": "manifest"},
                    {"name": archive, "url": "archive", "browser_download_url": url},
                ]}
                with (
                    mock.patch.object(build_listing, "releases", return_value=[release]),
                    mock.patch.object(build_listing, "fetch", return_value=manifest) as fetch,
                    self.assertRaises(ValueError) as error,
                ):
                    build_listing.build("owner/repo", None)
                self.assertIn(archive, str(error.exception))
                fetch.assert_called_once_with("manifest", None, accept="application/octet-stream")

    def test_build_rejects_malformed_asset_lists_on_published_releases(self) -> None:
        for release in ({}, {"assets": {}}, {"assets": None}, {"assets": [None]},
                        {"assets": [{}]}, {"assets": [{"name": None}]}, {"assets": [{"name": ""}]}):
            with self.subTest(release=release):
                with mock.patch.object(build_listing, "releases", return_value=[{"id": 42, **release}]):
                    with self.assertRaisesRegex(ValueError, "release 42"):
                        build_listing.build("owner/repo", None)

    def test_build_accepts_empty_asset_lists_and_ignores_incomplete_drafts(self) -> None:
        with mock.patch.object(build_listing, "releases", return_value=[{"draft": True}, {"assets": []}]):
            listing = build_listing.build("owner/repo", None)
        self.assertEqual(listing["packages"][build_listing.PACKAGE]["versions"], {})

    def test_releases_accepts_an_empty_array(self) -> None:
        with mock.patch.object(build_listing, "fetch", return_value=b"[]"):
            self.assertEqual(build_listing.releases("owner/repo", None), [])

    def test_releases_rejects_malformed_pages_instead_of_returning_partial_results(self) -> None:
        full_page = json.dumps([{"id": i} for i in range(100)]).encode()
        for invalid in (b"null", b"{}", b"false", b"[null]"):
            with self.subTest(invalid=invalid):
                with mock.patch.object(build_listing, "fetch", side_effect=[full_page, invalid]):
                    with self.assertRaisesRegex(ValueError, "page 2"):
                        build_listing.releases("owner/repo", None)

    def test_releases_stops_after_a_short_page(self) -> None:
        pages = {
            "https://api.github.com/repos/kein5/astarot-avatar-link/releases?per_page=100&page=1": json.dumps([{"id": 1}]).encode(),
        }
        with mock.patch.object(build_listing, "fetch", side_effect=lambda url, token: pages[url]):
            found = build_listing.releases("kein5/astarot-avatar-link", None)

        self.assertEqual(found, [{"id": 1}])

    def test_releases_fetches_next_page_when_page_is_full(self) -> None:
        pages = {
            "https://api.github.com/repos/kein5/astarot-avatar-link/releases?per_page=100&page=1": json.dumps([{"id": i} for i in range(100)]).encode(),
            "https://api.github.com/repos/kein5/astarot-avatar-link/releases?per_page=100&page=2": json.dumps([{"id": 100}]).encode(),
        }
        with mock.patch.object(build_listing, "fetch", side_effect=lambda url, token: pages[url]):
            found = build_listing.releases("kein5/astarot-avatar-link", None)

        self.assertEqual(len(found), 101)


if __name__ == "__main__":
    unittest.main()
