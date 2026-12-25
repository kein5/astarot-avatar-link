"""Exercise the release filters with local JSON only."""

import json
from pathlib import Path
import subprocess
import unittest

HERE = Path(__file__).parent


class ReleaseTest(unittest.TestCase):
    def read_version(self, manifest):
        return subprocess.run(
            ["jq", "-ser", "--arg", "package", "example", "-f", HERE / "version.jq"],
            input=json.dumps(manifest), text=True, capture_output=True,
        )

    def test_rejects_other_or_missing_package_name(self):
        for manifest in ({"name": "other", "version": "1.2.3"}, {"version": "1.2.3"}):
            with self.subTest(manifest=manifest):
                result = self.read_version(manifest)
                self.assertNotEqual(result.returncode, 0)
                self.assertEqual(result.stdout, "")

    def test_version(self):
        valid = ("1.2.3", "1.2.3-rc.1+build.4", "1.2.3+build")
        invalid = ("1.2.3\n", "x\n1.2.3", "1.2.3\nx", "1.2.3\r", "1.2.3-", "", None, [], 42)
        for version in valid + invalid:
            with self.subTest(version=version):
                result = self.read_version({"name": "example", "version": version})
                self.assertEqual(result.returncode == 0, version in valid, result.stderr)
                self.assertEqual(result.stdout, version + "\n" if version in valid else "")

    def test_draft_requires_exactly_the_expected_files_in_either_order(self):
        archive = "example-1.2.3.zip"
        manifest = "package.json"
        for names, expected in [
            ([manifest, archive], True),
            ([archive, manifest], True),
            ([], False),
            ([archive], False),
            ([manifest, manifest], False),
            ([manifest, "example-1.2.2.zip"], False),
            (["other.json", archive], False),
            ([archive, manifest, "extra"], False),
        ]:
            with self.subTest(names=names):
                result = subprocess.run(
                    ["jq", "-e", "--arg", "zip", archive, "-f", HERE / "assets.jq"],
                    input=json.dumps({"assets": [{"name": name} for name in names]}),
                    text=True, capture_output=True,
                )
                self.assertEqual(result.returncode, 0 if expected else 1, result.stderr)
