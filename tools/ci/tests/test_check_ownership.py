import os
import sys
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
import check_ownership as co  # noqa: E402

CFG = {
    "workstreams": {
        "1.2": {"name": "Core", "paths": ["Assets/Frontier/Core/"]},
        "5.1": {"name": "Weather", "paths": ["Assets/Frontier/Weather/**", "docs/contracts/weather.md"]},
    },
    "shared": ["docs/STATUS.md"],
    "protected": ["Assets/Frontier/Contracts/", "ProjectSettings/*.asset", "Packages/manifest.json"],
}


class OwnershipTests(unittest.TestCase):
    def test_patterns(self):
        self.assertTrue(co.matches("Assets/Frontier/Core/A.cs", ["Assets/Frontier/Core/"]))
        self.assertTrue(co.matches("Assets/Frontier/Core", ["Assets/Frontier/Core"]))
        self.assertFalse(co.matches("Assets/Frontier/CoreX/A.cs", ["Assets/Frontier/Core"]))
        self.assertTrue(co.matches("Assets/Frontier/Weather/Runtime/W.cs", ["Assets/Frontier/Weather/**"]))
        self.assertTrue(co.matches("ProjectSettings/TagManager.asset", ["ProjectSettings/*.asset"]))
        self.assertFalse(co.matches("ProjectSettings/sub/x.asset", ["ProjectSettings/*.asset"]))

    def test_analyse(self):
        r = co.analyse(["Assets/Frontier/Core/A.cs", "Assets/Frontier/Weather/Runtime/W.cs",
                        "docs/STATUS.md", "Assets/Frontier/Contracts/IClock.cs", "README.md"], CFG)
        self.assertEqual(set(r["touched"]), {"1.2", "5.1"})
        self.assertEqual(r["protected"], ["Assets/Frontier/Contracts/IClock.cs"])
        self.assertEqual(r["unowned"], ["README.md"])
        text = co.render(r, CFG)
        self.assertIn("spans 2 workstreams", text)
        self.assertIn("integrator review", text)


if __name__ == "__main__":
    unittest.main()
