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

    def read_guid(self, path):
        guids = re.findall(r"^guid: (.*)$", path.read_text(encoding="utf-8"), re.MULTILINE)
        self.assertEqual(len(guids), 1, str(path))
        guid = guids[0].lower()
        self.assertRegex(guid, r"^[0-9a-f]{32}$", str(path))
        return guid

    def test_each_meta_file_has_one_unique_guid(self):
        seen = {}
        for path in PACKAGE.rglob("*.meta"):
            with self.subTest(path=path.relative_to(PACKAGE)):
                guid = self.read_guid(path)
                if guid in seen:
                    self.fail(f"{path} shares its GUID with {seen[guid]}")
                seen[guid] = path

    def test_runtime_asset_references_match_shipped_metadata(self):
        runtime = PACKAGE / "Runtime"
        prefab = runtime / "ASTAROT Avatar Link.prefab"
        material = runtime / "Materials/Badge.mat"
        controller = runtime / "Animations/ASTAROT Avatar Link FX.controller"
        for source, file_id, pattern, count, uses in [
            (prefab, 4300000, "Meshes/Badge-*.asset", 3, 1),
            (prefab, 2100000, "Materials/Badge.mat", 1, 3),
            (prefab, 2800000, "Textures/Menu-*.png", 6, 1),
            (prefab, 9100000, "Animations/ASTAROT Avatar Link FX.controller", 1, 1),
            (material, 4800000, "Shaders/Badge.shader", 1, 1),
            (material, 2800000, "Textures/BadgeAtlas.png", 1, 1),
            (controller, 7400000, "Animations/*.anim", 11, 1),
        ]:
            with self.subTest(source=source.name, targets=pattern):
                targets = list(runtime.glob(pattern + ".meta"))
                self.assertEqual(len(targets), count)
                expected = [self.read_guid(path) for path in targets] * uses
                references = re.findall(
                    rf"fileid:\s*{file_id},\s*guid:\s*([0-9a-f]+)", source.read_text(encoding="utf-8").lower()
                )
                self.assertCountEqual(references, expected)

    def test_prefab_menu_icons_match_their_controls(self):
        runtime = PACKAGE / "Runtime"
        prefab = (runtime / "ASTAROT Avatar Link.prefab").read_text(encoding="utf-8")
        icons = {
            "ASTAROT": "astarot",
            "Show badges": "show",
            "Badge position": "place",
            "Above head": "place-head",
            "Chest": "place-chest",
            "Left wrist": "place-wrist",
        }
        expected = [
            (name, self.read_guid(runtime / "Textures" / f"Menu-{icon}.png.meta"))
            for name, icon in icons.items()
        ]
        controls = re.findall(
            r"^  Control:\n    name: (.+)\n    icon: \{fileID: 2800000, guid: ([0-9a-fA-F]+),",
            prefab, re.MULTILINE,
        )
        self.assertCountEqual([(name, guid.lower()) for name, guid in controls], expected)

    def test_prefab_marker_points_to_the_expected_objects(self):
        runtime = PACKAGE / "Runtime"
        guid = self.read_guid(runtime / "HicpacthBadges.cs.meta")
        prefab = (runtime / "ASTAROT Avatar Link.prefab").read_text(encoding="utf-8")
        objects = {}
        transforms = {}
        markers = []
        for block in prefab.split("--- !u!")[1:]:
            header, body = block.split("\n", 1)
            kind, file_id = header.split(" &")
            if kind == "1":
                objects[file_id] = re.search(r"^  m_Name: (.*)$", body, re.MULTILINE)[1]
            elif kind == "4":
                transforms[file_id] = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body)[1]
            elif kind == "114" and re.search(rf"m_Script: .*guid: {guid},", body):
                markers.append(body)

        self.assertEqual(len(markers), 1, "Expected one HicpacthBadges component")
        for field, name in [
            ("anchorHead", "Above head anchor"),
            ("anchorChest", "Chest anchor"),
            ("anchorWrist", "Left wrist anchor"),
            ("badges", "Badges"),
        ]:
            with self.subTest(field=field):
                reference = re.search(rf"^  {field}: \{{fileID: (-?\d+)\}}$", markers[0], re.MULTILINE)
                self.assertIsNotNone(reference)
                self.assertEqual(objects.get(transforms.get(reference[1])), name)
