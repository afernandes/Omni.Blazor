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
    delta = {k: median(row[k] for row in readings[-5:]) - median(row[k] for row in readings[:5])
             for k in ("documents", "nodes", "jsEventListeners", "js_bytes")}
    return dict(chromium=run["chromium"], cycles=cycles, timings=timings, delta=delta)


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
