import sys
import unittest
from pathlib import Path

from playwright.sync_api import sync_playwright

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from audit_component_states import scan


class ComponentStateTests(unittest.TestCase):
    def test_scan_rejects_missing_styles_and_reports_only_failing_states(self):
        with sync_playwright() as pw:
            browser = pw.chromium.launch()
            page = browser.new_page()
            page.add_init_script("window.__auditReady = true")
            session = page.context.new_cdp_session(page)
            session.send("DOM.enable")
            session.send("CSS.enable")
            body = """
                <style>
                    :root { --omni-fg: black }
                    button { background: white; color: black }
                    button:hover, button:focus-visible { color: #999 }
                    button:active { color: black }
                    input::placeholder { color: #aaa }
                    .tinted { background: linear-gradient(white, gray) }
                </style>
                <main class="omni-section-demo">
                    <button class="sample">Salvar</button>
                    <button disabled>Bloqueado</button>
                    <input class="empty" placeholder="Nome">
                    <span class="tinted">Análise manual</span>
                </main>
            """
            page.route("**/*", lambda route: route.fulfill(
                content_type="text/html", body=body if route.request.url.endswith("/styled") else "<main/>"))
            with self.assertRaisesRegex(RuntimeError, "Missing Omni styles"):
                scan(page, "http://localhost", "/bare", session)
            result = scan(page, "http://localhost", "/styled", session)
            self.assertEqual({"rest", "focus", "hover", "active"}, set(result))
            for state, themes in result.items():
                self.assertEqual({"light", "dark"}, set(themes))
                for sample in themes.values():
                    self.assertEqual(1, sample["excluded"])
                    self.assertEqual(1, sample["complex"])
                    self.assertIn("empty::placeholder", sample["findings"])
                    self.assertEqual(state in {"hover", "focus"}, "sample" in sample["findings"])
            browser.close()
