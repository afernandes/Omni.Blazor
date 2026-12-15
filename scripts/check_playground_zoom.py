"""Native zoom check with full Chromium and an isolated temporary profile."""
import argparse
import json
from functools import partial
from http.server import ThreadingHTTPServer
from math import isclose
from pathlib import Path
from tempfile import TemporaryDirectory
from threading import Thread

from playwright.sync_api import sync_playwright

from serve_github_pages import GitHubPagesRequestHandler


def inspect(context, url):
    worker = context.service_workers[0] if context.service_workers else context.wait_for_event("serviceworker")
    page = context.pages[0]
    page.goto(url)
    selector = page.get_by_role("combobox", name="Componente", exact=True)
    selector.wait_for()
    results = []
    for zoom in (2, 4):
        actual = worker.evaluate("""async zoom => {
            const [tab] = await chrome.tabs.query({active: true, currentWindow: true});
            await chrome.tabs.setZoom(tab.id, zoom);
            return chrome.tabs.getZoom(tab.id);
        }""", zoom)
        if not isclose(actual, zoom):
            raise ValueError(f"Zoom was {actual} instead of {zoom}")
        page.wait_for_function("zoom => Math.abs(window.innerWidth - 1280 / zoom) < 2", arg=zoom)
        for name in ("ListBox", "MultiListBox", "RadioGroup", "PivotGrid", "Timeline", "DiffViewer", "Sparkline",
                     "Password", "PasswordStrength", "TagInput", "SegmentedControl", "Breadcrumb", "PaneHeader",
                     "Bento", "Kanban", "Gantt", "Virtualize", "Form", "FormField", "ValidationSummary",
                     "Menu", "Popover", "ConfirmPrompt", "Tabs", "Accordion", "Splitter", "Chart",
                     "DiagramCanvas", "StatGroup", "AvatarGroup", "Stepper", "Carousel", "Overlay",
                     "DescriptionList", "Result", "Icon", "PanelMenu", "ToolBar", "CheckBoxList", "Radio",
                     "SignaturePad", "SpeechToText", "SpeechToTextButton",
                     "FileUpload", "VirtualKeyboard", "RecurrenceEditor", "Chat", "OptionCard", "CardBody",
                     "CardGroup", "Hero", "Mosaic", "MosaicCard", "CarouselItem",
                     "Fab", "FabMenu", "FabMenuItem", "ScrollToTopButton", "SocialButton", "SplitButton",
                     "Step", "GlobalSearch", "Hotkey", "ExitPrompt", "MenuBar", "PanelMenuItem", "PanelMenuSection", "MenuSeparator",
                     "SecurityCode", "MentionInput", "PickList",
                     "DataFilter", "TreeGridColumn",
                     "Message", "Citation", "PromptInput",
                     "Col", "Masonry", "SplitView", "SplitAsideLabel",
                     "RequiredValidator", "EmailValidator", "LengthValidator",
                     "CompareValidator", "RangeValidator", "RegexValidator", "CustomValidator", "DataAnnotationValidator", "ValidationMessage", "PropertyGrid", "DataFormWizard",
                     "DataGridColumn", "DescriptionItem", "TimelineItem",
                     "TabItem", "AccordionItem", "MenuBarItem",
                     "AppBar", "Footer", "CommandPalette",
                     "Spreadsheet", "TreeItem", "BottomSheet", "MenuItem", "StreamingText", "ThinkingBlock",
                     "SuggestionChips", "DocumentViewer"):
            selector.select_option("Omni" + name)
            preview = page.locator(f'.preview[data-component="Omni{name}"]')
            preview.wait_for()
            page.evaluate("document.fonts.ready.then(() => true)")
            page.evaluate("new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve(true))))")
            result = page.evaluate("""() => ({
                width: innerWidth,
                overflow: document.documentElement.scrollWidth - document.documentElement.clientWidth
            })""")
            results.append(dict(result, component=name, zoom=zoom))
    return results


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--executable", type=Path)
    args = parser.parse_args()
    handler = partial(GitHubPagesRequestHandler, directory=str(args.site.resolve(strict=True)),
                      path_base="/Omni.Blazor/")
    with TemporaryDirectory() as temp, sync_playwright() as pw:
        extension = Path(temp) / "zoom"
        extension.mkdir()
        manifest = {"manifest_version": 3, "name": "Local zoom check", "version": "1.0",
                    "background": {"service_worker": "zoom.js"}}
        (extension / "manifest.json").write_text(json.dumps(manifest), encoding="utf-8")
        (extension / "zoom.js").write_text("chrome.runtime.onInstalled.addListener(() => {});", encoding="utf-8")
        with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server:
            thread = Thread(target=server.serve_forever)
            thread.start()
            try:
                with pw.chromium.launch_persistent_context(
                    Path(temp) / "profile", executable_path=args.executable, channel="chromium",
                    headless=True, locale="pt-BR", viewport={"width": 1280, "height": 960},
                    args=[f"--disable-extensions-except={extension}", f"--load-extension={extension}"]
                ) as context:
                    url = f"http://127.0.0.1:{server.server_port}/Omni.Blazor/showcase/playground"
                    results = inspect(context, url)
            finally:
                server.shutdown()
                thread.join()
    args.output.write_text(json.dumps(results, indent=2) + "\n", encoding="utf-8")
    return int(any(row["overflow"] > 0 for row in results))


if __name__ == "__main__":
    raise SystemExit(main())
