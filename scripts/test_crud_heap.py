import io
import unittest
from collections import Counter
from contextlib import redirect_stdout

from audit_crud_heap import analyze


class CrudHeapTests(unittest.TestCase):
    def setUp(self):
        self.graph = {
            "snapshot": {"meta": {
                "node_fields": ["type", "name", "id", "self_size", "edge_count"],
                "edge_fields": ["type", "to_node"],
                "node_types": [["synthetic", "object"]],
                "edge_types": [["weak", "property"]],
            }},
            "strings": ["root", "Owner", "Panel"],
            "nodes": [
                0, 0, 1, 0, 2,
                1, 1, 2, 8, 1,
                1, 2, 3, 24, 1,
            ],
            "edges": [0, 10, 1, 5, 1, 10, 1, 5],
        }

    def test_analyze_cycle_and_weak_shortcut_reports_only_strong_path(self):
        output = io.StringIO()
        with redirect_stdout(output):
            previous = analyze(self.graph, ({1, 2}, Counter({"object/Owner": 8})))
            self.assertIn("object/Panel <- object/Owner <- synthetic", output.getvalue())
            self.assertNotIn("object/Panel <- synthetic", output.getvalue())
            analyze(self.graph, previous)
        self.assertEqual(1, output.getvalue().count("path "))

    def test_analyze_missing_edge_rejects_incomplete_graph(self):
        self.graph["edges"].pop()
        with self.assertRaisesRegex(ValueError, "Invalid V8 graph"):
            analyze(self.graph, None)
