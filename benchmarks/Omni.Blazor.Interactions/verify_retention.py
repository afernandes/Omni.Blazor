"""Validate a reconnect run from the interaction benchmark, including older logs."""

import argparse
import json
from pathlib import Path
from statistics import median


def verify(lines, cycles, clients, pause):
    expected = (f"Circuits opened={clients} connected={2 * clients} "
                f"closed={clients} disposed={clients}")
    if lines.count(expected) != 1:
        raise ValueError(f"Missing circuit evidence: {expected}")
    records = [json.loads(line) for line in lines if line.startswith("{")]
    runs = [record for record in records if "heap" in record]
    if len(runs) != clients:
        raise ValueError("Incomplete client results")

    checkpoints = [*range(0, cycles, 25), cycles]
    heaps = []
    for index, run in enumerate(runs):
        samples = run["heap"]
        # The reconnect probe and timing loop each mount one additional workload.
        if [s["cycles"] for s in samples] != [n + 2 for n in checkpoints]:
            raise ValueError(f"Missing collection on client {index}")
        if run["elapsedMs"] < cycles * pause - 1:
            raise ValueError(f"Short session on client {index}")
        last = alive = 0
        for sample in samples:
            # Three new weak references per mount, plus any transient survivors.
            if sample["tracked"] != 3 * (sample["cycles"] - last) + alive:
                raise ValueError(f"Incomplete tracking on client {index}")
            if sample["previous"] or not 0 <= sample["alive"] <= sample["tracked"]:
                raise ValueError(f"Retention on client {index}: {sample}")
            last, alive = sample["cycles"], sample["alive"]
        if alive:
            raise ValueError(f"Unreleased final workload on client {index}")
        heaps.append([s["bytes"] for s in samples])

    # The heap belongs to the process. Do not add samples from concurrent clients.
    return {
        "samples": len(checkpoints) * clients,
        "references": (cycles + 2) * 3 * clients,
        "elapsedSeconds": [round(run["elapsedMs"] / 1000, 1) for run in runs],
        "firstMedianBytes": median(heap[0] for heap in heaps),
        "lastMedianBytes": median(heap[-1] for heap in heaps),
        "peakBytes": max(map(max, heaps)),
        "maxAlive": max(s["alive"] for run in runs for s in run["heap"]),
    }


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("file", type=Path)
    parser.add_argument("--cycles", type=int, default=3600)
    parser.add_argument("--clients", type=int, default=3)
    parser.add_argument("--pause", type=int, default=1000)
    args = parser.parse_args()
    lines = args.file.read_text(encoding="utf-8-sig").splitlines()
    print(json.dumps(verify(lines, args.cycles, args.clients, args.pause)))
