"""Check route ownership before launching the browser audit."""
import json
import unittest
from collections import defaultdict
from pathlib import Path


class CatalogRouteTests(unittest.TestCase):
    def test_catalog_routes_match_accessibility_inventory(self):
        root = Path(__file__).resolve().parents[2]
        catalog = json.loads((root / "docs/components.json").read_text(encoding="utf-8-sig"))
        reference = root / "docs/auditoria/evidencias/evolucao/acessibilidade-45.json"
        routes = json.loads(reference.read_text(encoding="utf-8"))["routes"]
        actual = defaultdict(list)
        for component in catalog["components"]:
            actual[component["showcaseRoute"]].append(component["name"])

        self.assertEqual(set(routes), set(actual))
        for path, components in actual.items():
            with self.subTest(path=path):
                self.assertEqual(routes[path]["components"], components)
