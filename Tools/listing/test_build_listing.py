"""Tests for build_listing.py. Standard library only.

    python3 -m unittest discover -s Tools/listing
"""

from __future__ import annotations

import http.server
import re
import threading
import unittest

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


if __name__ == "__main__":
    unittest.main()
