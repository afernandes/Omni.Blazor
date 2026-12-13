"""Summarize warmed Chromium runs. Keep measurements separate from release thresholds."""
import argparse
import json
import math
from pathlib import Path
from statistics import median

from showcase_budgets import evaluate


def summarize(run, cycles):
    samples = run["samples"]
    if len(samples) != cycles or cycles < 10 or any(s["cycle"] != n for n, s in enumerate(samples, 1)):
        raise ValueError("Missing or out-of-order samples")
    timings = {}
    for key in sorted(k for k in samples[0] if k.endswith("_ms")):
        values = sorted(row[key] for row in samples)
        if any(not math.isfinite(v) or v < 0 for v in values):
            raise ValueError("Invalid duration")
        timings[key] = {f"p{p}": values[(p * cycles - 1) // 100] for p in (50, 95, 99)}
    readings = [row for row in samples if "js_bytes" in row]
    if not timings or len(readings) < 10:
        raise ValueError("Insufficient metrics")
    counters = ["documents", "nodes", "jsEventListeners", "js_bytes"]
    if any("managed_bytes" in row for row in readings):
        counters.append("managed_bytes")
    for row in readings:
        if any(not isinstance(row.get(k), int) or row[k] < 0 for k in counters):
            raise ValueError("Missing or invalid memory counter")
    delta = {k: median(row[k] for row in readings[-5:]) - median(row[k] for row in readings[:5])
             for k in counters}
    peak = {k: max(row[k] for row in readings) for k in counters}
    return dict(chromium=run["chromium"], cycles=cycles, timings=timings, delta=delta,
                peak=peak, observations=len(readings))


def summarize_playground(run, cycles):
    result = summarize(run, cycles)
    rows = run["samples"]
    expected = {"Gantt_ms", "Kanban_ms", "Virtualize_ms", "TagInput_ms",
                "LayoutDuration_ms", "RecalcStyleDuration_ms", "ScriptDuration_ms"}
    if set(result["timings"]) != expected:
        raise ValueError("Missing rendering timings")
    allocations = [row["managed_allocated"] for row in rows]
    # The WASM host uses GetTotalAllocatedBytes(precise: false), which can
    # report the same cumulative value until the next allocation block.
    if any(row["managed_bytes"] <= 0 for row in rows) or allocations[0] <= 0 or any(
            right < left for left, right in zip(allocations, allocations[1:])):
        raise ValueError("Missing managed allocation observations")
    result["allocation_increments"] = sum(b > a for a, b in zip(allocations, allocations[1:]))
    result["allocated_per_cycle"] = (round((allocations[-1] - allocations[0]) / (cycles - 1))
                                     if result["allocation_increments"] else None)
    return result


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    framework = args.site / "_framework"
    result = {}
    for ext in ("wasm", "wasm.br"):
        size = sum(f.stat().st_size for f in framework.glob("*." + ext))
        if not size:
            raise ValueError(f"Missing {ext} assets")
        result[ext + "_bytes"] = size
    for scenario, cycles in (("themes", 1000), ("dialog", 5000), ("navigation", 1000)):
        run = json.loads(Path(f"artifacts/showcase-{scenario}.json").read_bytes())
        result[scenario] = summarize(run, cycles)
    budgets = json.loads(Path("scripts/navigation-budgets.json").read_bytes())
    metrics, failures = evaluate(run["samples"], budgets)
    result["navigation"].update(metrics=metrics, budgets=budgets, exceeded=failures)
    args.output.parent.mkdir(exist_ok=True, parents=True)
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    return int(bool(failures))


if __name__ == "__main__":
    raise SystemExit(main())
