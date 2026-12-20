"""Summarize Chromium selector measurements from a browser test TRX."""
import json
import os
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET


def summarize(root):
    result, = [item for item in root.iter()
               if item.tag.split("}")[-1] == "UnitTestResult"
               and "InteractionMetricsBrowserTests.Open_KeyboardAfterWarmup_" in item.get("testName", "")]
    text = "".join(result.itertext())
    if result.get("outcome") != "Passed" or "metrics uplinkMs=0 settle=False" not in text:
        raise ValueError("Expected a successful run without simulated delay or settling")

    timings = {}
    previous = (0, 0)
    for stage in ("dom", "position", "frame"):
        sample, = re.findall(
            rf"metrics {stage} samples=30 p50=([\d.,]+) p95=([\d.,]+) ms", text)
        median, tail = (float(value.replace(",", ".")) for value in sample)
        if median > tail or median < previous[0] or tail < previous[1]:
            raise ValueError(f"Inconsistent percentiles at {stage}")
        previous = median, tail
        timings[stage] = {"p50": median, "p95": tail}

    snapshots = {}
    for stage in ("before", "after"):
        pair, = re.findall(r"metrics " + stage + r" heap=(\{.*?\}) dom=(\{.*?\})", text)
        heap, dom = map(json.loads, pair)
        snapshots[stage] = dict(dom, heapBytes=heap["usedSize"])
    growth = {key: snapshots["after"][key] - snapshots["before"][key]
              for key in ("nodes", "jsEventListeners", "heapBytes")}
    return dict(samples=30, milliseconds=timings, snapshots=snapshots, growth=growth)


def pointer_metrics(root):
    panels = {"autocomplete-panel", "multiselect-popover", "entity-picker-panel"}
    measurements = {}
    for item in root.iter():
        if item.tag.split("}")[-1] != "UnitTestResult" or not (
            "InteractionMetricsBrowserTests.Open_PointerAfterWarmup_" in item.get("testName", "")
        ):
            continue
        if item.get("outcome") != "Passed":
            raise ValueError("Expected a successful pointer measurement")
        (panel, median, tail), = re.findall(
            r"metrics \.omni-([\w-]+) samples=10 p50=([\d.,]+) p95=([\d.,]+) ms",
            "".join(item.itertext()))
        p50, p95 = (float(value.replace(",", ".")) for value in (median, tail))
        if panel in measurements or panel not in panels or p50 > p95:
            raise ValueError(f"Invalid pointer measurement for {panel}")
        measurements[panel] = dict(samples=10, p50=p50, p95=p95)
    if measurements.keys() != panels:
        raise ValueError(f"Missing pointer measurements for {sorted(panels - measurements.keys())}")
    return measurements


def check(report):
    for key in ("nodes", "jsEventListeners"):
        if report["growth"][key] >= report["samples"]:
            raise ValueError(f"{key} grew by at least one per opening on average")


def compare_latency(report, host, stage="frame"):
    # Same input method and host only. A small cohort warrants warnings, not a hard gate.
    history = json.loads(Path(__file__).with_name("interaction-history.json").read_text(encoding="utf-8"))
    series = [run[host][stage] for run in history.values() if stage in run[host]]
    if len(series) < 3:
        raise ValueError(f"Insufficient history for {host}/{stage}")
    baseline = max(series)
    threshold = round(baseline * 2, 2)
    metrics = report["milliseconds"] if stage == "frame" else report["pointerMilliseconds"]
    return dict(host=host, referenceMs=baseline, warningMs=threshold,
                runs=len(series), exceeded=metrics[stage]["p95"] > threshold)


if __name__ == "__main__":
    path = Path(sys.argv[1])
    root = ET.parse(path).getroot()
    data = summarize(root)
    data["pointerMilliseconds"] = pointer_metrics(root)
    if len(sys.argv) > 2:
        comparison = compare_latency(data, sys.argv[2])
        data["latency"] = comparison
        data["pointerLatency"] = {}
        for panel in data["pointerMilliseconds"]:
            limit = compare_latency(data, sys.argv[2], panel)
            data["pointerLatency"][panel] = limit
            if limit["exceeded"]:
                print(f"::warning::{limit['host']} {panel} p95 > {limit['warningMs']} ms")
        data["commit"] = os.environ.get("GITHUB_SHA")
        data["run"] = os.environ.get("GITHUB_RUN_ID")
        p95 = data["milliseconds"]["frame"]["p95"]
        summary = (f"Chromium {comparison['host']} Â· p95 {p95} ms Â· "
                   f"aviso acima de {comparison['warningMs']} ms")
        if comparison["exceeded"]:
            print("::warning::" + summary)
        if os.environ.get("GITHUB_STEP_SUMMARY"):
            with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as output:
                print(summary, file=output)
                for panel, measurement in sorted(data["pointerMilliseconds"].items()):
                    print(f"- {panel} Â· p95 {measurement['p95']} ms", file=output)
    path.with_name("interaction.json").write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(data))
    check(data)
