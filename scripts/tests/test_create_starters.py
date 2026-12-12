import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from create_starters import PROFILES, create, validate


class StarterTests(unittest.TestCase):
    def test_validate_invalid_metadata_rejects_code_and_collisions(self):
        for fields in ([], ["Id"], ["Nome", "Nome"], ["Nome;"], ["../A"], ["Cliente"]):
            with self.subTest(fields=fields), self.assertRaises(ValueError):
                validate("Cliente", fields)

    def test_create_every_profile_has_distinct_command_and_schema(self):
        with tempfile.TemporaryDirectory() as folder:
            commands = set()
            for profile in PROFILES:
                target = Path(folder) / profile
                create(target, profile, "Produto", ["Descricao"])
                config = json.loads((target / ".template.config/template.json").read_text(encoding="utf-8"))
                commands.add(config["shortName"])
                code = (target / "Home.razor.cs").read_text(encoding="utf-8")
                self.assertIn(".Column(row => row.Descricao)", code)
                self.assertIn(".Field(row => row.Descricao,", code)
                self.assertEqual(profile == "blazor-wasm", (target / "wwwroot/index.html").exists())
            self.assertEqual(len(PROFILES), len(commands))
