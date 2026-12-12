"""Unit tests for tools/ci/check_asmdefs.py. Run: python3 -m unittest discover -s tools/ci/tests"""
import json
import os
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
import check_asmdefs as ca  # noqa: E402

TEST_EDIT = {"defineConstraints": ["UNITY_INCLUDE_TESTS"], "overrideReferences": True,
             "precompiledReferences": ["nunit.framework.dll"], "autoReferenced": False,
             "includePlatforms": ["Editor"]}
TEST_PLAY = {"defineConstraints": ["UNITY_INCLUDE_TESTS"], "overrideReferences": True,
             "precompiledReferences": ["nunit.framework.dll"], "autoReferenced": False,
             "includePlatforms": []}
RUNNER_EDIT = ["UnityEngine.TestRunner", "UnityEditor.TestRunner"]


class Base(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = os.path.join(self.tmp.name, "Assets")
        os.makedirs(self.root)

    def tearDown(self):
        self.tmp.cleanup()

    def add(self, name, refs=(), guid=None, **extra):
        d = os.path.join(self.root, name.replace(".", "/"))
        os.makedirs(d, exist_ok=True)
        p = os.path.join(d, name + ".asmdef")
        with open(p, "w") as f:
            json.dump({"name": name, "references": list(refs), **extra}, f)
        if guid:
            with open(p + ".meta", "w") as f:
                f.write(f"fileFormatVersion: 2\nguid: {guid}\n")

    def violations(self):
        v, _ = ca.run([self.root])
        return v

    def base_project(self):
        self.add("Frontier.Core")
        self.add("Frontier.Contracts", ["Frontier.Core"])
        self.add("Frontier.Fakes", ["Frontier.Core", "Frontier.Contracts"])


class LayerTests(Base):
    def test_clean_project_passes(self):
        self.base_project()
        self.add("Frontier.Weather.Runtime", ["Frontier.Core", "Frontier.Contracts"])
        self.add("Frontier.Weather.Editor", ["Frontier.Weather.Runtime"], includePlatforms=["Editor"])
        self.add("Frontier.Weather.Tests",
                 ["Frontier.Weather.Runtime", "Frontier.Fakes"] + RUNNER_EDIT, **TEST_EDIT)
        self.add("Frontier.Weather.Fakes", ["Frontier.Contracts"])
        self.add("Frontier.Weather.Tests.PlayMode",
                 ["Frontier.Weather.Runtime", "UnityEngine.TestRunner"], **TEST_PLAY)
        self.add("Frontier.Survival.Runtime", ["Frontier.Core", "Frontier.Contracts"])
        self.add("Frontier.Game", ["Frontier.Weather.Runtime", "Frontier.Survival.Runtime",
                                   "Frontier.Fakes"])
        self.assertEqual(self.violations(), [])

    def test_module_to_module_runtime_fails(self):
        self.base_project()
        self.add("Frontier.Weather.Runtime", ["Frontier.Core"])
        self.add("Frontier.Survival.Runtime", ["Frontier.Weather.Runtime"])
        v = self.violations()
        self.assertEqual(len(v), 1)
        self.assertIn("LAYER Frontier.Survival.Runtime -> Frontier.Weather.Runtime", v[0])

    def test_guid_reference_is_resolved(self):
        self.base_project()
        self.add("Frontier.Weather.Runtime", ["Frontier.Core"], guid="a" * 32)
        self.add("Frontier.Survival.Runtime", ["GUID:" + "a" * 32])
        self.assertTrue(any("LAYER" in x for x in self.violations()))

    def test_unknown_frontier_name(self):
        self.base_project()
        self.add("Frontier.Survival.Runtime", ["Frontier.Nope.Runtime"])
        self.assertTrue(any(x.startswith("UNRESOLVED") for x in self.violations()))

    def test_contracts_may_not_reference_module(self):
        self.base_project()
        self.add("Frontier.Weather.Runtime", ["Frontier.Core"])
        self.add("Frontier.Contracts.Extra", [])  # bad name
        v = self.violations()
        self.assertTrue(any(x.startswith("NAMING") for x in v))

    def test_core_may_not_reference_contracts(self):
        self.add("Frontier.Core", ["Frontier.Contracts"])
        self.add("Frontier.Contracts", ["Frontier.Core"])
        v = self.violations()
        self.assertTrue(any("Frontier.Core must not" in x for x in v))
        self.assertTrue(any(x.startswith("CYCLE") for x in v))

    def test_runtime_may_not_use_fakes_or_editor(self):
        self.base_project()
        self.add("Frontier.Weather.Editor", ["Frontier.Core"], includePlatforms=["Editor"])
        self.add("Frontier.Weather.Runtime", ["Frontier.Fakes", "Frontier.Weather.Editor"])
        v = self.violations()
        self.assertTrue(any("fakes" in x for x in v))
        self.assertTrue(any("Editor assembly" in x for x in v))

    def test_tests_may_not_use_other_module_runtime(self):
        self.base_project()
        self.add("Frontier.Weather.Runtime", ["Frontier.Core"])
        self.add("Frontier.Survival.Tests.EditMode", ["Frontier.Weather.Runtime"] + RUNNER_EDIT, **TEST_EDIT)
        self.assertTrue(any("LAYER" in x for x in self.violations()))

    def test_third_party_refs_ignored(self):
        self.base_project()
        self.add("Frontier.Weather.Runtime", ["Unity.Mathematics", "Unity.Burst", "GUID:" + "c" * 32])
        self.assertEqual(self.violations(), [])


    def test_fakes_rules(self):
        self.base_project()
        self.add("Frontier.Weather", ["Frontier.Core"])
        self.add("Frontier.Survival", ["Frontier.Fakes"])            # runtime -> fakes: bad
        self.add("Frontier.Wildlife.Editor", ["Frontier.Fakes"], includePlatforms=["Editor"])  # bad
        v = self.violations()
        self.assertTrue(any("Frontier.Survival -> Frontier.Fakes" in x for x in v))
        self.assertTrue(any("Frontier.Wildlife.Editor -> Frontier.Fakes" in x for x in v))
        self.assertEqual(len([x for x in v if x.startswith("LAYER")]), 2)

    def test_fakes_may_not_reference_modules(self):
        self.base_project()
        self.add("Frontier.Weather", ["Frontier.Core"])
        self.add("Frontier.Fakes", ["Frontier.Contracts", "Frontier.Weather"])
        v = self.violations()
        self.assertTrue(any("fakes may only reference" in x for x in v))

    def test_editor_cross_module_fails(self):
        self.base_project()
        self.add("Frontier.Weather", ["Frontier.Core"])
        self.add("Frontier.Survival.Editor", ["Frontier.Weather"], includePlatforms=["Editor"])
        self.assertTrue(any("LAYER Frontier.Survival.Editor -> Frontier.Weather" in x for x in self.violations()))


class SetupTests(Base):
    def test_editmode_test_missing_settings(self):
        self.base_project()
        self.add("Frontier.Weather.Tests", ["Frontier.Core"])
        v = self.violations()
        self.assertTrue(any("UNITY_INCLUDE_TESTS" in x for x in v))
        self.assertTrue(any("includePlatforms" in x for x in v))

    def test_playmode_must_not_be_editor_only(self):
        self.base_project()
        self.add("Frontier.Weather.Tests.PlayMode", ["UnityEngine.TestRunner"], **TEST_EDIT)
        self.assertTrue(any("must not be Editor-only" in x for x in self.violations()))

    def test_misnamed_test_assembly(self):
        self.base_project()
        self.add("Frontier.Weather", ["UnityEngine.TestRunner"], defineConstraints=["UNITY_INCLUDE_TESTS"])
        self.assertTrue(any("looks like a test assembly" in x for x in self.violations()))

    def test_duplicate_name(self):
        self.base_project()
        self.add("Frontier.Weather.Runtime", [])
        d = os.path.join(self.root, "Other")
        os.makedirs(d)
        with open(os.path.join(d, "x.asmdef"), "w") as f:
            json.dump({"name": "Frontier.Weather.Runtime"}, f)
        self.assertTrue(any(x.startswith("DUPLICATE") for x in self.violations()))


class CliTests(Base):
    def test_exit_codes(self):
        self.base_project()
        self.assertEqual(ca.main(["--root", self.root]), 0)
        self.add("Frontier.A.Runtime", ["Frontier.B.Runtime"])
        self.add("Frontier.B.Runtime", [])
        report = os.path.join(self.tmp.name, "r.json")
        self.assertEqual(ca.main(["--root", self.root, "--report", report]), 1)
        with open(report) as f:
            self.assertTrue(json.load(f)["violations"])
        self.assertEqual(ca.main(["--root", os.path.join(self.tmp.name, "nope")]), 2)


if __name__ == "__main__":
    unittest.main()
