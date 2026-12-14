import unittest

from showcase_summary import missing_review_steps


class ReviewChecklistTests(unittest.TestCase):
    def test_missing_steps_require_route_rows_instead_of_prose_references(self):
        text = "See `/showcase/chart`\n| `/showcase/datagrid` | Sort a column |"
        self.assertEqual(["/showcase/chart"], missing_review_steps(text, ["/showcase/datagrid", "/showcase/chart"]))
        self.assertEqual([], missing_review_steps(text, ["/showcase/datagrid"]))
