"""Summarize paired Release runs. Keep raw samples alongside the report."""
import json
import math
import subprocess
import sys
from pathlib import Path
from statistics import median

SIZES = (50, 100, 500, 100000)


def summarize(samples):
    groups = {size: {} for size in SIZES}
    for row in samples:
        size, index = row["size"], row["iteration"]
        if size not in groups or index not in range(4) or index in groups[size]:
            raise ValueError(f"Unexpected or duplicate sample {size}/{index}")
        if row["live"] != 0 or row["checks"] not in range(2, 6):
            raise ValueError(f"Release failed for {size}/{index}")
        values = [row[k] for k in ("before", "mounted", "immediate", "after", "renderMs")]
        if size == 100000:
            if not 0 < row["visible"] < 100 or len(row["refreshMs"]) != 5:
                raise ValueError("Invalid virtualized grid sample")
            values.extend([row["editMs"], *row["refreshMs"]])
        else:
            values.extend([row["validateMs"], row["revalidateMs"]])
        if any(not math.isfinite(v) or v < 0 for v in values):
            raise ValueError("Invalid measurement")
        groups[size][index] = row

    for size, group in groups.items():
        if len(group) != 4:
            raise ValueError(f"Incomplete series for {size}")
        rows = [group[i] for i in range(1, 4)]
        grid = size == 100000
        yield [
            size, median(r["renderMs"] for r in rows),
            median(r["editMs" if grid else "validateMs"] for r in rows),
            median(t for r in rows for t in r["refreshMs"]) if grid else median(r["revalidateMs"] for r in rows),
            median(r["mounted"] - r["before"] for r in rows),
            median(r["after"] - r["before"] for r in rows),
            max(r["checks"] for r in group.values()),
        ]


def compare_validation(samples):
    groups = {False: {}, True: {}}
    for row in samples:
        if "delay" in row:
            continue
        isolated, index = row["isolated"], row["iteration"]
        if row["size"] != 500 or row["live"] or index in groups[isolated]:
            raise ValueError("Invalid paired sample")
        if row["rebuilt"] != (0 if isolated else 500):
            raise ValueError("Unexpected field list rebuild count")
        for key in ("validateMs", "revalidateMs"):
            if not math.isfinite(row[key]) or row[key] < 0:
                raise ValueError("Invalid validation latency")
        groups[isolated][index] = row
    if any(not set(range(4)).issubset(group) for group in groups.values()):
        raise ValueError("Missing paired validation samples")
    return [(median(groups[False][i][key] for i in range(1, 4)),
             median(groups[True][i][key] for i in range(1, 4)))
            for key in ("validateMs", "revalidateMs")]


def report(directory, version, commit):
    lines = [
        f"## Carga gerenciada · {version} (`{commit}`)", "",
        "Chromium em Release. Medianas de três ciclos após um aquecimento. "
        "Na grade, a atualização cobre 15 eventos. Deltas do heap em bytes contra a leitura inicial de cada ciclo.",
        "", "| Host | Itens | Montagem ms | Validação ou edição ms | Revalidação ou atualização ms | Δ montado | Δ final | Coletas máx. |",
        "|---|---:|---:|---:|---:|---:|---:|---:|",
    ]
    for host in ("server", "wasm"):
        with (directory / f"{host}.jsonl").open(encoding="utf-8-sig") as stream:
            for size, render, first, second, mounted, after, checks in summarize(map(json.loads, stream)):
                lines.append(f"| {host} | {size} | {render:.1f} | {first:.1f} | {second:.1f} | {mounted} | {after} | {checks} |")
    lines.extend(["", "32 ciclos completos, sem referências monitoradas vivas na última coleta de cada ciclo. "
                  "O heap inclui o runtime e pode variar entre execuções.", ""])
    for host in ("server", "wasm"):
        with (directory / f"{host}-extended.jsonl").open(encoding="utf-8-sig") as stream:
            pairs = compare_validation(map(json.loads, stream))
        for name, (control, isolated) in zip(("validação", "revalidação"), pairs):
            lines.append(f"- {host} · {name} de 500 campos · página {control:.1f} ms · ação isolada {isolated:.1f} ms")
            if isolated >= control:
                print(f"::warning::{host} {name} sem ganho frente ao controle local")
    return "\n".join(lines)


if __name__ == "__main__":
    root = Path(sys.argv[1])
    tag = subprocess.check_output(["git", "describe", "--tags", "--always"], text=True).strip()
    sha = subprocess.check_output(["git", "rev-parse", "HEAD"], text=True).strip()
    (root / "report.md").write_text(report(root, tag, sha), encoding="utf-8")
