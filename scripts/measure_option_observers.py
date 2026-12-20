"""Measure the incremental JS registrations on isolated form controls in Chromium."""
import statistics
import sys
from urllib.parse import urlparse

from playwright.sync_api import sync_playwright


def main(url):
    if urlparse(url).hostname not in {"localhost", "127.0.0.1"}:
        raise ValueError("Use a local demo")
    with sync_playwright() as api:
        browser = api.chromium.launch()
        page = browser.new_page()
        page.goto(url + "/showcase/select")
        page.get_by_test_id("select-interactive").wait_for(state="attached")
        session = page.context.new_cdp_session(page)

        def usage():
            session.send("HeapProfiler.collectGarbage")
            return session.send("Runtime.getHeapUsage")["usedSize"]

        run = page.evaluate_handle("""async () => {
            const {invoke} = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
            const form = document.createElement('form');
            document.body.append(form);
            const controls = [], handles = [];
            return {
                build(n) {
                    form.replaceChildren();
                    controls.length = 0;
                    for (let i = 0; i < n; i++) {
                        const root = form.appendChild(document.createElement('div'));
                        const trigger = root.appendChild(document.createElement(i % 2 ? 'input' : 'button'));
                        trigger.setAttribute('role', 'combobox');
                        controls.push(trigger);
                    }
                },
                attach() {
                    const start = performance.now();
                    controls.forEach((el, i) => handles.push(invoke(i % 2 ? 'mountAutoCompleteTrigger' : 'mountSelectTrigger', [el])));
                    return performance.now() - start;
                },
                dispose() {
                    const start = performance.now();
                    while (handles.length) handles.pop().dispose();
                    return performance.now() - start;
                }
            };
        }""")
        for count in (50, 100, 500):
            run.evaluate("(r, n) => r.build(n)", count)
            samples = []
            for _ in range(8):
                before = usage()
                start = run.evaluate("r => r.attach()")
                attached = usage()
                end = run.evaluate("r => r.dispose()")
                samples.append((start, end, attached - before, usage() - before))
            print(count, [round(statistics.median(values), 2) for values in zip(*samples[1:])])
        run.dispose()
        browser.close()


if __name__ == "__main__":
    main(sys.argv[1])
