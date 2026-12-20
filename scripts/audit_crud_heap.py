"""Compare V8 snapshots on a local demo, with a matched idle page as control."""
import json
import re
import sys
from collections import Counter, deque
from urllib.parse import urlparse


def cycle(page):
    from playwright.sync_api import expect

    scope = page.get_by_test_id("data-grid-form-standalone")
    scope.get_by_role("button", name="Adicionar", exact=True).click()
    editor = scope.get_by_role("dialog")
    editor.get_by_role("textbox", name="Nome").fill("Cliente browser")
    editor.get_by_role("textbox", name="E-mail").fill("browser@exemplo.com")
    editor.get_by_role("button", name="Salvar", exact=True).click()
    row = scope.locator("tbody tr").filter(has_text="Cliente browser")
    row.get_by_role("button", name="Editar", exact=True).click()
    editor.get_by_role("textbox", name="Nome").fill("Cliente browser editado")
    editor.get_by_role("button", name="Salvar", exact=True).click()
    row.filter(has_text="editado").get_by_role("button", name="Mais ações").click()
    expect(page.locator(".omni-context-menu").get_by_role("menuitem").first).to_be_focused()
    page.get_by_role("menuitem", name=re.compile("^Remover")).click()
    scope.get_by_role("alertdialog").get_by_role("button", name="Confirmar").click()
    row.wait_for(state="detached")


def snapshot(session):
    chunks = []

    def collect(data):
        chunks.append(data["chunk"])

    session.send("HeapProfiler.collectGarbage")
    usage = session.send("Runtime.getHeapUsage")["usedSize"]
    session.on("HeapProfiler.addHeapSnapshotChunk", collect)
    try:
        session.send("HeapProfiler.takeHeapSnapshot")
    finally:
        session.remove_listener("HeapProfiler.addHeapSnapshotChunk", collect)
    return usage, json.loads("".join(chunks))


def main(url):
    from playwright.sync_api import sync_playwright

    if urlparse(url).hostname not in {"localhost", "127.0.0.1"}:
        raise ValueError("Use a local demo")
    with sync_playwright() as api:
        browser = api.chromium.launch()
        pages = [browser.new_page() for _ in range(2)]
        sessions = []
        for page in pages:
            page.goto(url + "/showcase/data-grid-form")
            page.get_by_test_id("data-grid-form-interactive").wait_for(state="attached")
            for _ in range(5):
                cycle(page)
            session = page.context.new_cdp_session(page)
            session.send("HeapProfiler.enable")
            sessions.append(session)
        previous = [None, None]
        for step in (0, 25, 50):
            if step:
                for _ in range(25):
                    cycle(pages[0])
            for index, session in enumerate(sessions):
                used, heap = snapshot(session)
                print(index, step, used, heap["snapshot"]["node_count"], flush=True)
                previous[index] = analyze(heap, previous[index])
                del heap
        browser.close()


def analyze(heap, previous):
    meta = heap["snapshot"]["meta"]
    nodes, edges, strings = heap["nodes"], heap["edges"], heap["strings"]
    fields, links = meta["node_fields"], meta["edge_fields"]
    width, stride = len(fields), len(links)
    kind, name, identity, size, count = map(fields.index, ("type", "name", "id", "self_size", "edge_count"))
    target, edge_type = links.index("to_node"), links.index("type")
    types = meta["node_types"][kind]
    edge_types = meta["edge_types"][edge_type]
    offsets = {}
    current = set()
    totals = Counter()
    cursor = 0

    def label(pos):
        category = types[nodes[pos + kind]]
        if category in ("object", "closure", "native"):
            return category + "/" + strings[nodes[pos + name]].split(" ")[0][:60]
        return category

    for pos in range(0, len(nodes), width):
        offsets[pos] = cursor
        cursor += nodes[pos + count] * stride
        current.add(nodes[pos + identity])
        totals[label(pos)] += nodes[pos + size]
    if cursor != len(edges):
        raise ValueError("Invalid V8 graph")
    if previous:
        old, baseline = previous
        growth = totals - baseline
        print("growth", growth.most_common(6))
        # Shortest non-weak paths illustrate reachability, not exclusive ownership.
        wanted = {key for key, _ in growth.most_common(6)}
        parent = {0: None}
        queue = deque([0])
        while queue and wanted:
            pos = queue.popleft()
            key = label(pos)
            if key in wanted and nodes[pos + identity] not in old and nodes[pos + size]:
                wanted.remove(key)
                path = []
                p = pos
                while p is not None:
                    path.append(label(p))
                    p = parent[p]
                print("path", " <- ".join(path[:10]))
            start = offsets[pos]
            for edge in range(start, start + nodes[pos + count] * stride, stride):
                dest = edges[edge + target]
                if dest not in parent and edge_types[edges[edge + edge_type]] != "weak":
                    parent[dest] = pos
                    queue.append(dest)
    return current, totals


if __name__ == "__main__":
    main(sys.argv[1])
