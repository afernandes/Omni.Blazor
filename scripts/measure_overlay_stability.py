"""Compare OV36 and current overlays. Run from the repository root with Playwright Chromium."""
from measure_overlay_edges import assets, compare

SCROLL = """
async count => {
    const {invoke} = await import('/overlay.js');
    const tip = document.body.appendChild(document.createElement('div'));
    tip.className = 'omni-tooltip';
    tip.setAttribute('popover', 'manual');
    tip.textContent = 'Delivery details';
    invoke('showTooltip', [tip, 250, 100]);
    const originalFrame = window.requestAnimationFrame;
    const originalAssign = Object.assign;
    let writes = 0;
    let pending;
    try {
        window.requestAnimationFrame = callback => { pending = callback; return 1; };
        Object.assign = (target, ...values) => {
            if (target === tip.style) writes++;
            return originalAssign(target, ...values);
        };
        const event = new Event('scroll');
        const start = performance.now();
        for (let i = 0; i < count; i++) {
            pending = null;
            window.dispatchEvent(event);
            if (!pending) throw new Error('Missing reflow');
            pending();
        }
        return [performance.now() - start, writes];
    } finally {
        window.requestAnimationFrame = originalFrame;
        Object.assign = originalAssign;
        invoke('floatingPopoverClose', [tip]);
        tip.remove();
    }
}
"""


if __name__ == "__main__":
    compare({"OV36": assets(True, "22e8ffdc"), "OV42": assets(False)}, "OV42", 5000, SCROLL)
