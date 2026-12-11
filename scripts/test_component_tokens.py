import unittest
from check_component_tokens import undefined_references


class IsolatedStyleTests(unittest.TestCase):
    def test_resolves_theme_local_and_fallback_references(self):
        css = ".box { --omni-local: red; color: var(--omni-local); background: var(--omni-bg); border-color: var(--omni-override, red); }"
        self.assertEqual([], list(undefined_references(css, {"--omni-bg"})))

    def test_flags_unresolved_reference_with_line_number(self):
        css = "/* var(--omni-comment) */\na { color: var(--omni-typo); }"
        self.assertEqual([(2, "--omni-typo")], list(undefined_references(css, set())))
