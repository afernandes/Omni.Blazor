"""Compare shallow allocation sizes and sample strong paths in Chromium snapshots."""
import argparse
import json
from collections import Counter, deque
from pathlib import Path


def read_snapshot(path):
    with path.open(encoding="utf-8") as stream:
        data = json.load(stream)
    meta = data["snapshot"]["meta"]
    fields = meta["node_fields"]
    width = len(fields)
    nodes = data["nodes"]
    strings = data["strings"]
    types = meta["node_types"][fields.index("type")]
    offsets = [fields.index(name) for name in ("type", "name", "id", "self_size", "edge_count")]
    labels, identities, sizes, starts = [], [], Counter(), [0]
    for index in range(0, len(nodes), width):
        kind, name, identity, size, count = (nodes[index + field] for field in offsets)
        group = types[kind]
        if group in ("object", "native", "closure"):
            group += "/" + strings[name]
        sizes[group] += size
        identities.append(identity)
        labels.append(group)
        starts.append(starts[-1] + count)

    edge_fields = meta["edge_fields"]
    stride = len(edge_fields)
    edges = data["edges"]
    if starts[-1] * stride != len(edges):
        raise ValueError("Incomplete edge table")
    kind = edge_fields.index("type")
    target = edge_fields.index("to_node")
    weak = meta["edge_types"][kind].index("weak")
    parents = {0: None}
    queue = deque([0])
    while queue:
        source = queue.popleft()
        for edge in range(starts[source] * stride, starts[source + 1] * stride, stride):
            child = edges[edge + target] // width
            if edges[edge + kind] != weak and child not in parents:
                parents[child] = source
                queue.append(child)
    return sizes, identities, labels, parents


def compare(folder):
    previous = None
    for cycle in (100, 300, 500):
        sizes, ids, labels, parents = read_snapshot(folder / f"navigation-{cycle}.heapsnapshot")
        print(f"{cycle} cycles, {len(ids)} nodes, {sum(sizes.values())} shallow bytes")
        if previous is not None:
            delta = sizes.copy()
            delta.subtract(previous)
            paths = Counter()
            for node in parents:
                if ids[node] in known or not labels[node].startswith(("object/", "native/blink::MediaQuery")):
                    continue
                path = []
                while node is not None:
                    path.append(labels[node].split("<", 1)[0].split(" / http", 1)[0])
                    node = parents[node]
                paths[tuple(reversed(path))] += 1
            for group, size in delta.most_common(10):
                if size > 0:
                    print(f"  {group}: +{size}")
            for path, count in paths.most_common(5):
                print(f"  {count} new: {' > '.join(path)}")
        previous, known = sizes, set(ids)


def compare_phases(folder):
    for cycle in range(18, 21):
        for stage in ("edit", "modal", "list"):
            path = folder / f"navigation-{cycle}-{stage}.heapsnapshot"
            sizes, _, labels, _ = read_snapshot(path)
            group = "native/blink::MediaQuerySet"
            print(f"{cycle} {stage}: {labels.count(group)} MediaQuerySet, {sizes[group]} shallow bytes")


def compare_isolation(folder):
    for name in ("control", "hidden", "text", "icon", "plain", "grid", "clone", "unstyled", "search", "editor", "list", "tbody", "thead", "tfoot"):
        counts = []
        for cycle in (2, 12):
            _, _, labels, _ = read_snapshot(folder / f"navigation-{name}-{cycle}.heapsnapshot")
            counts.append(labels.count("native/blink::MediaQuerySet"))
        print(f"{name}: {counts[0]} -> {counts[1]}, delta={counts[1] - counts[0]}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--phases", action="store_true")
    modes.add_argument("--isolation", action="store_true")
    args = parser.parse_args()
    if args.isolation:
        compare_isolation(args.folder)
    elif args.phases:
        compare_phases(args.folder)
    else:
        compare(args.folder)
