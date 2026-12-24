"""Tests for build_listing.py. Standard library only.

    python3 -m unittest discover -s Tools/listing
"""

from __future__ import annotations

import http.server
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


if __name__ == "__main__":
    unittest.main()
