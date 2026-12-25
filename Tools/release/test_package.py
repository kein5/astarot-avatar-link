"""Check Unity asset metadata in the package before Unity can regenerate it."""

from pathlib import Path
import re
import subprocess
import unittest

PACKAGE = Path(__file__).resolve().parents[2] / "Packages" / "io.github.kein5.astarot-avatar-link"


class PackageTest(unittest.TestCase):
    def test_package_manifest_passes_release_validation(self):
        result = subprocess.run(
            ["jq", "-ser", "--arg", "package", PACKAGE.name,
             "-f", Path(__file__).with_name("version.jq"), PACKAGE / "package.json"],
            text=True, capture_output=True,
        )
        self.assertEqual(result.returncode, 0, result.stderr or f"Invalid name or version in {PACKAGE}/package.json")

    def test_assets_and_metadata_are_paired(self):
        self.assertTrue((PACKAGE / "package.json").is_file())
        for path in PACKAGE.rglob("*"):
            with self.subTest(path=path.relative_to(PACKAGE)):
                if path.suffix == ".meta":
                    self.assertTrue(path.with_suffix("").exists(), f"Orphan metadata: {path}")
                else:
                    self.assertTrue(path.with_name(path.name + ".meta").is_file(), f"Missing metadata: {path}")

    def test_each_meta_file_has_one_unique_guid(self):
        seen = {}
        for path in PACKAGE.rglob("*.meta"):
            with self.subTest(path=path.relative_to(PACKAGE)):
                guids = re.findall(r"^guid: (.*)$", path.read_text(encoding="utf-8"), re.MULTILINE)
                self.assertEqual(len(guids), 1)
                guid = guids[0].lower()
                self.assertRegex(guid, r"^[0-9a-f]{32}$")
                if guid in seen:
                    self.fail(f"{path} shares its GUID with {seen[guid]}")
                seen[guid] = path
