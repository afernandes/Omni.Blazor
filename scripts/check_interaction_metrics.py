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


def check(report):
    for key in ("nodes", "jsEventListeners"):
        if report["growth"][key] >= report["samples"]:
            raise ValueError(f"{key} grew by at least one per opening on average")


def compare_latency(report, host):
    # Max p95 from Chromium CI runs 50540225692, 50542177145 and 50559735038.
    # The initial cohort is small, so flag outliers without failing the build.
    baseline = {"server": 56.4, "wasm": 43.8}[host]
    threshold = round(baseline * 2, 2)
    observed = report["milliseconds"]["frame"]["p95"]
    return dict(host=host, referenceMs=baseline, warningMs=threshold, exceeded=observed > threshold)


if __name__ == "__main__":
    path = Path(sys.argv[1])
    data = summarize(ET.parse(path).getroot())
    if len(sys.argv) > 2:
        comparison = compare_latency(data, sys.argv[2])
        data["latency"] = comparison
        data["commit"] = os.environ.get("GITHUB_SHA")
        data["run"] = os.environ.get("GITHUB_RUN_ID")
        p95 = data["milliseconds"]["frame"]["p95"]
        summary = (f"Chromium {comparison['host']} · p95 {p95} ms · "
                   f"aviso acima de {comparison['warningMs']} ms")
        if comparison["exceeded"]:
            print("::warning::" + summary)
        if os.environ.get("GITHUB_STEP_SUMMARY"):
            with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as output:
                print(summary, file=output)
    path.with_name("interaction.json").write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(data))
    check(data)
