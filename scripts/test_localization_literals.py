import unittest

from check_localization_literals import presentation_literals


class PresentationLiteralTests(unittest.TestCase):
    def test_interpolated_upload_error_is_detected(self):
        findings = list(presentation_literals('_error = $"Limite de {MaxFileCount} arquivos.";'))
        self.assertEqual([(1, "_error", "Limite de {MaxFileCount} arquivos.")], findings)

    def test_localized_messages_empty_state_and_bound_markup_are_allowed(self):
        source = '_error = Texts.UploadFileCountExceeded;\n_error = "";\nAriaLabel="@Texts.Close"\n// _error = "example";'
        self.assertEqual([], list(presentation_literals(source)))


if __name__ == "__main__":
    unittest.main()
