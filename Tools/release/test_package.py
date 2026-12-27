"""Check Unity asset metadata in the package before Unity can regenerate it."""

import json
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
            (prefab, 4300000, "Meshes/Badge-*.asset", 4, 1),
            (prefab, 2100000, "Materials/Badge.mat", 1, 4),
            (prefab, 2800000, "Textures/Menu-*.png", 6, 1),
            (prefab, 9100000, "Animations/ASTAROT Avatar Link FX.controller", 1, 1),
            (material, 4800000, "Shaders/Badge.shader", 1, 1),
            (material, 2800000, "Textures/BadgeAtlas.png", 1, 1),
            (controller, 7400000, "Animations/*.anim", 15, 1),
        ]:
            with self.subTest(source=source.name, targets=pattern):
                targets = list(runtime.glob(pattern + ".meta"))
                self.assertEqual(len(targets), count)
                expected = [self.read_guid(path) for path in targets] * uses
                if source == controller:
                    expected += [self.read_guid(runtime / "Animations/Heartbeat Live.anim.meta")] * 256
                references = re.findall(
                    rf"fileid:\s*{file_id},\s*guid:\s*([0-9a-f]+)", source.read_text(encoding="utf-8").lower()
                )
                self.assertCountEqual(references, expected)

    def test_prefab_menu_hierarchy(self):
        prefab = (PACKAGE / "Runtime" / "ASTAROT Avatar Link.prefab").read_text(encoding="utf-8")
        owners = {}
        parents = {}
        controls = {}
        for block in prefab.split("--- !u!")[1:]:
            header, body = block.split("\n", 1)
            kind, file_id = header.split(" &")
            if kind == "4":
                owner = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body)[1]
                owners[file_id] = owner
                parents[owner] = re.search(r"m_Father: \{fileID: (-?\d+)\}", body)[1]
            elif kind == "114" and "\n  Control:\n" in body:
                owner = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body)[1]
                self.assertNotIn(owner, controls)
                controls[owner] = re.search(r"  Control:\n    name: (.+)", body)[1]
                if controls[owner] in ("ASTAROT", "Badge position") or controls[owner].startswith("Phrases"):
                    self.assertIn("\n  MenuSource: 1\n", body)

        # Each control's parent Transform points to the GameObject hosting its submenu.
        hierarchy = {}
        for owner, name in controls.items():
            parent = owners[parents[owner]]
            if name == "ASTAROT":
                self.assertEqual(parents[parent], "0", "Expected ASTAROT directly under the prefab root")
            hierarchy[name] = controls.get(parent)
        self.assertEqual(hierarchy, {
            "ASTAROT": None,
            "Show badges": "ASTAROT",
            "Badge position": "ASTAROT",
            "Above head": "Badge position",
            "Chest": "Badge position",
            "Left wrist": "Badge position",
            "Phrases": "ASTAROT",
            **{f"Phrases {i}-{i+7}": "Phrases" for i in range(1, 33, 8)},
            **{f"Phrase {n}": f"Phrases {i}-{i+7}" for i in range(1, 33, 8) for n in range(i, i+8)},
        })

    def test_prefab_menu_actions_match_their_controls(self):
        prefab = (PACKAGE / "Runtime" / "ASTAROT Avatar Link.prefab").read_text(encoding="utf-8")
        controls = re.findall(
            r"^  Control:\n    name: (.+)\n    icon: .*\n    type: (\d+)\n"
            r"    parameter:\n      name: *(.*)\n    value: (\S+)$",
            prefab, re.MULTILINE,
        )
        button, toggle, submenu = "101", "102", "103"
        self.assertCountEqual(controls, [
            ("Phrases", submenu, "", "0"),
            *((f"Phrases {i}-{i+7}", submenu, "", "0") for i in range(1, 33, 8)),
            *((f"Phrase {n}", button, "ASTAROT/Phrase", str(n)) for n in range(1, 33)),
            ("ASTAROT", submenu, "", "0"),
            ("Badge position", submenu, "", "0"),
            ("Show badges", toggle, "ASTAROT/Badges/Show", "1"),
            ("Above head", toggle, "ASTAROT/Badges/Place", "0"),
            ("Chest", toggle, "ASTAROT/Badges/Place", "1"),
            ("Left wrist", toggle, "ASTAROT/Badges/Place", "2"),
        ])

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

    def test_prefab_marker_and_constraint_point_to_the_expected_objects(self):
        runtime = PACKAGE / "Runtime"
        guid = self.read_guid(runtime / "HicpacthBadges.cs.meta")
        prefab = (runtime / "ASTAROT Avatar Link.prefab").read_text(encoding="utf-8")
        objects = {}
        transforms = {}
        markers = []
        constraints = []
        for block in prefab.split("--- !u!")[1:]:
            header, body = block.split("\n", 1)
            kind, file_id = header.split(" &")
            if kind == "1":
                objects[file_id] = re.search(r"^  m_Name: (.*)$", body, re.MULTILINE)[1]
            elif kind == "4":
                transforms[file_id] = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body)[1]
            elif kind == "114" and re.search(rf"m_Script: .*guid: {guid},", body):
                markers.append(body)
            elif kind == "114" and "\n  Sources:\n" in body:
                constraints.append(body)

        self.assertEqual(len(markers), 1, "Expected one HicpacthBadges component")
        references = {}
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
                references[field] = reference[1]

        self.assertEqual(len(constraints), 1, "Expected one badge constraint")
        constraint = constraints[0]
        self.assertIn("  m_GameObject: {fileID: " + transforms[references["badges"]] + "}", constraint)
        self.assertIn("\n    totalLength: 3\n", constraint)
        for index, field in enumerate(("anchorHead", "anchorChest", "anchorWrist")):
            with self.subTest(source=index):
                self.assertIn(
                    f"    source{index}:\n"
                    f"      SourceTransform: {{fileID: {references[field]}}}\n"
                    f"      Weight: {1 if index == 0 else 0}\n",
                    constraint,
                )

    def test_shipped_avatar_parameters(self):
        runtime = PACKAGE / "Runtime"
        prefab = (runtime / "ASTAROT Avatar Link.prefab").read_text(encoding="utf-8")
        fx = (runtime / "Animations/ASTAROT Avatar Link FX.controller").read_text(encoding="utf-8")
        parameters = fx.split("  m_AnimatorParameters:\n", 1)[1].split("  m_AnimatorLayers:", 1)[0]

        def entries(text, key):
            result = {}
            for block in text.split(f"  - {key}: ")[1:]:
                name, fields = block.split("\n", 1)
                self.assertNotIn(name, result)
                result[name] = dict(re.findall(r"^    (\w+): *(.*)$", fields.split("\n---")[0], re.MULTILINE))
            return result

        declarations = entries(prefab, "nameOrPrefix")
        animator = entries(parameters, "m_Name")
        # Parameter name, type, default and saved flag from the README.
        expected = {
            "ASTAROT/Translating": ("Bool", "0", "0"),
            "ASTAROT/Speaking": ("Bool", "0", "0"),
            "ASTAROT/Alive": ("Int", "0", "0"),
            "ASTAROT/Phrase": ("Int", "0", "0"),
            "ASTAROT/TTS": ("Bool", "0", "0"),
            "ASTAROT/RVC": ("Bool", "0", "0"),
            "ASTAROT/Badges/Show": ("Bool", "1", "1"),
            "ASTAROT/Badges/Place": ("Int", "0", "1"),
        }
        self.assertCountEqual(declarations, expected)
        self.assertCountEqual(animator, expected.keys() - {"ASTAROT/Phrase"})
        for name, (kind, default, saved) in expected.items():
            with self.subTest(parameter=name):
                entry = declarations[name]
                self.assertEqual(entry["syncType"], "3" if kind == "Bool" else "1")
                self.assertEqual(entry["localOnly"], "1" if name == "ASTAROT/Phrase" else "0")
                self.assertEqual(entry["remapTo"], "")
                self.assertEqual(entry["internalParameter"], "0")
                self.assertEqual(entry["isPrefix"], "0")
                self.assertEqual(entry["defaultValue"], default)
                self.assertEqual(entry["saved"], saved)
                if name == "ASTAROT/Phrase":
                    continue
                self.assertEqual(animator[name]["m_Type"], "4" if kind == "Bool" else "3")
                self.assertEqual(animator[name]["m_Default" + kind], default)

    def test_shipped_fx_layers_and_clips(self):
        animations = PACKAGE / "Runtime/Animations"
        fx = (animations / "ASTAROT Avatar Link FX.controller").read_text(encoding="utf-8")
        objects = {}
        for block in fx.split("--- !u!")[1:]:
            header, body = block.split("\n", 1)
            kind, file_id = header.split(" &")
            objects[kind, file_id] = body

        expected = {
            "Heartbeat": ("Waiting", {
                "Waiting": "Heartbeat Waiting", "Changed": "Heartbeat Live",
                **{f"Alive {i}": "Heartbeat Live" for i in range(256)},
            }),
            "TTS": ("Off", {"Off": "TTS Off", "On": "TTS On"}),
            "Show": ("On", {"Off": "Badges Hidden", "On": "Badges Shown"}),
            "Translating": ("Off", {"Off": "Translating Off", "On": "Translating On"}),
            "Speaking": ("Off", {"Off": "Speaking Off", "On": "Speaking On"}),
            "Voice changer": ("Off", {"Off": "Voice Changer Off", "On": "Voice Changer On"}),
            "Place": ("Above head", {p: f"Place {p}" for p in ("Above head", "Chest", "Left wrist")}),
        }
        layers = objects["91", "9100000"].split("  m_AnimatorLayers:\n")[1].split("  - serializedVersion: ")[1:]
        self.assertEqual(len(layers), len(expected))
        for layer in layers:
            name = re.search(r"^    m_Name: 'ASTAROT Badges: (.+)'$", layer, re.MULTILINE)[1]
            with self.subTest(layer=name):
                default, clips = expected.pop(name)
                self.assertIn("\n    m_DefaultWeight: 1\n", layer)
                machine_id = re.search(r"m_StateMachine: \{fileID: (-?\d+)\}", layer)[1]
                machine = objects["1107", machine_id]
                initial = re.search(r"m_DefaultState: \{fileID: (-?\d+)\}", machine)[1]
                states = re.findall(r"m_State: \{fileID: (-?\d+)\}", machine)
                self.assertIn(initial, states)
                for state_id in states:
                    state = objects["1102", state_id]
                    label = re.search(r"^  m_Name: (.+)$", state, re.MULTILINE)[1]
                    if state_id == initial:
                        self.assertEqual(label, default)
                    guid = self.read_guid(animations / f"{clips.pop(label)}.anim.meta")
                    self.assertIn(f"m_Motion: {{fileID: 7400000, guid: {guid},", state)
                self.assertFalse(clips, "Missing states: " + ", ".join(clips))

    def test_shipped_badge_clip_bindings(self):
        animations = PACKAGE / "Runtime/Animations"

        def bindings(clip, target):
            text = (animations / f"{clip}.anim").read_text(encoding="utf-8")
            self.assertEqual(set(re.findall(r"^    path: (.*)$", text, re.MULTILINE)), {target})
            curves = text.split("  m_FloatCurves:", 1)[1].split("  m_PPtrCurves:", 1)[0]
            for curve in curves.split("\n  - serializedVersion: ")[1:]:
                self.assertIn(f"\n    path: {target}\n", curve)
                attribute = re.search(r"^    attribute: (.+)$", curve, re.MULTILINE)[1]
                values = re.findall(r"^        value: (.+)$", curve, re.MULTILINE)
                self.assertTrue(values, clip)
                self.assertEqual(len(set(values)), 1, f"{clip}: {attribute} has inconsistent key values")
                yield attribute, values[0]

        for path, off, on in [
            ("Badges", "Badges Hidden", "Badges Shown"),
            ("Badges/Translating", "Translating Off", "Translating On"),
            ("Badges/Speaking", "Speaking Off", "Speaking On"),
            ("Badges/TTS", "TTS Off", "TTS On"),
            ("Badges/Voice changer", "Voice Changer Off", "Voice Changer On"),
        ]:
            for value, clip in enumerate((off, on)):
                with self.subTest(clip=clip):
                    self.assertEqual(list(bindings(clip, path)), [("m_IsActive", str(value))])

        for selected, place in enumerate(("Above head", "Chest", "Left wrist")):
            with self.subTest(place=place):
                self.assertCountEqual(bindings(f"Place {place}", "Badges"), [
                    (f"Sources.source{i}.Weight", "1" if i == selected else "0")
                    for i in range(3)
                ])

    def test_badge_renderers_use_the_matching_mesh_and_shared_material(self):
        runtime = PACKAGE / "Runtime"
        prefab = (runtime / "ASTAROT Avatar Link.prefab").read_text(encoding="utf-8")
        material = self.read_guid(runtime / "Materials/Badge.mat.meta")
        meshes = {
            "Translating": "Badge-Translating",
            "Speaking": "Badge-Speaking",
            "Voice changer": "Badge-VoiceChanger",
            "TTS": "Badge-TTS",
        }
        objects = {}
        filters = {}
        renderers = {}
        for block in prefab.split("--- !u!")[1:]:
            header, body = block.split("\n", 1)
            kind, file_id = header.split(" &")
            if kind == "1":
                objects[file_id] = body
            elif kind in ("33", "23"):
                owner = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body)[1]
                components = filters if kind == "33" else renderers
                self.assertNotIn(owner, components)
                components[owner] = body

        self.assertCountEqual(filters, renderers)
        names = {owner: re.search(r"^  m_Name: (.+)$", objects[owner], re.MULTILINE)[1] for owner in filters}
        self.assertCountEqual(names.values(), meshes)
        for owner, name in names.items():
            with self.subTest(badge=name):
                mesh = self.read_guid(runtime / "Meshes" / f"{meshes[name]}.asset.meta")
                self.assertIn(f"m_Mesh: {{fileID: 4300000, guid: {mesh},", filters[owner])
                self.assertIn(f"m_Materials:\n  - {{fileID: 2100000, guid: {material},", renderers[owner])
                self.assertIn("\n  m_Enabled: 1\n", renderers[owner])
                self.assertIn("\n  m_IsActive: 0\n", objects[owner])

    def test_readme_versions_match_the_package_in_both_languages(self):
        manifest = json.loads((PACKAGE / "package.json").read_text(encoding="utf-8"))
        readme = (PACKAGE.parents[1] / "README.md").read_text(encoding="utf-8")
        english, japanese = readme.split('<a name="ja"></a>')
        dependencies = {
            "VRChat Avatars SDK": "com.vrchat.avatars",
            "Modular Avatar": "nadena.dev.modular-avatar",
            "NDMF": "nadena.dev.ndmf",
        }
        for language, section in [("en", english), ("ja", japanese)]:
            with self.subTest(language=language):
                for label, key in [("Package", "version"), ("Unity", "unity")]:
                    value = manifest[key]
                    self.assertIn(f'alt="{label} {value}"', section)
                    badge = "package" if key == "version" else "Unity"
                    encoded = re.escape(value.replace('-', '--'))
                    self.assertRegex(section, rf"/badge/{badge}-{encoded}-(?!-)")
                for label, package in dependencies.items():
                    requirement = manifest["vpmDependencies"][package]
                    self.assertRegex(section, rf"(?m)^\| [^|\n]*{label}[^|\n]*\| `{re.escape(requirement)}` \|$")

    def test_shipped_assemblies_do_not_depend_on_development_code(self):
        dev = PACKAGE.parents[1] / "Dev" / f"{PACKAGE.name}.dev"
        paths = {
            "Hicpacth.Runtime": PACKAGE / "Runtime/Hicpacth.Runtime.asmdef",
            "Hicpacth.Editor": PACKAGE / "Editor/Hicpacth.Editor.asmdef",
            "Hicpacth.Dev": dev / "Editor/Hicpacth.Dev.asmdef",
        }
        names = {"GUID:" + self.read_guid(Path(str(path) + ".meta")): name for name, path in paths.items()}
        for name, path in paths.items():
            with self.subTest(assembly=name):
                assembly = json.loads(path.read_text(encoding="utf-8"))
                self.assertEqual(assembly["name"], name)
                references = {names.get(ref, ref) for ref in assembly["references"]}
                self.assertNotIn("Hicpacth.Dev", references)
                if name == "Hicpacth.Runtime":
                    self.assertNotIn("Hicpacth.Editor", references)
                    self.assertFalse(assembly["includePlatforms"])
                    self.assertFalse(assembly["excludePlatforms"])
                else:
                    self.assertEqual(assembly["includePlatforms"], ["Editor"])
                    self.assertIn("Hicpacth.Runtime", references)
