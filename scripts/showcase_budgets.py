"""Check warmed navigation measurements. Memory readings include uncollected objects."""
from statistics import median


def evaluate(samples, limits):
    if len(samples) < 10:
        raise ValueError("At least ten post-warmup observations are required")
    metrics = {}
    for field in ("managed_bytes", "js_bytes", "nodes", "jsEventListeners"):
        metrics[field] = median(s[field] for s in samples[-5:]) - median(s[field] for s in samples[:5])
    allocations = [s["managed_allocated"] for s in samples]
    if not all(s["managed_bytes"] > 0 for s in samples) or allocations[-1] <= allocations[0]:
        raise ValueError("Missing managed memory samples")
    metrics["allocated_per_cycle"] = (allocations[-1] - allocations[0]) / (len(samples) - 1)
    for field in ("datagrid_ms", "tabs_ms"):
        metrics[field] = sorted(s[field] for s in samples)[(95 * len(samples) - 1) // 100]
    if set(limits) != set(metrics):
        raise ValueError("Incomplete performance budgets")
    return metrics, [name for name, value in metrics.items() if value > limits[name]]
