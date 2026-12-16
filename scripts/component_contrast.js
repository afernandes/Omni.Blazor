theme => {
    document.documentElement.dataset.theme = theme;
    const canvas = document.createElement("canvas");
    const ctx = canvas.getContext("2d", {willReadFrequently: true});
    const root = document.querySelector(".omni-showcase-body") || document.querySelector("main") || document.body;
    const levels = new Map();
    const findings = new Map();
    let measured = 0, excluded = 0, complex = 0;
    function ratio(fg, layers) {
        const key = [fg, ...layers].join("|");
        if (levels.has(key)) return levels.get(key);
        function paint(color) {
            ctx.fillStyle = color;
            ctx.fillRect(0, 0, 1, 1);
            const [r, g, b] = ctx.getImageData(0, 0, 1, 1).data;
            const linear = n => n / 255 <= .04045 ? n / 3294.6 : ((n / 255 + .055) / 1.055) ** 2.4;
            return .2126 * linear(r) + .7152 * linear(g) + .0722 * linear(b);
        }
        let bg = paint("white");
        for (const c of layers) bg = paint(c);
        const text = paint(fg);
        const result = (Math.max(bg, text) + .05) / (Math.min(bg, text) + .05);
        levels.set(key, result);
        return result;
    }
    for (const el of root.querySelectorAll("*")) {
        if (!(el instanceof HTMLElement) || !el.offsetHeight || !el.offsetWidth) continue;
        if (el.matches('input:is([type=checkbox],[type=radio],[type=color],[type=range])')) continue;
        if (el.closest(".omni-parallax")) { complex++; continue; } // Background is painted by sibling layers.
        const placeholder = el.matches(":placeholder-shown") && !!el.placeholder.trim();
        if (el.matches("input,textarea") && !placeholder && !el.value.trim()) continue;
        if (!placeholder && !el.matches("input,textarea") &&
            !Array.from(el.childNodes).some(n => n.nodeType === 3 && n.textContent.trim())) continue;
        if (el.closest(":disabled,[aria-disabled=true],[aria-hidden=true],.omni-sr-only")) {
            excluded++;
            continue;
        }
        const style = getComputedStyle(el);
        if (style.visibility !== "visible" || parseFloat(style.fontSize) === 0) continue;
        const layers = [];
        let uncertain = false;
        for (let a = el; a; a = a.parentElement) {
            const s = getComputedStyle(a);
            if (s.opacity !== "1" || s.backgroundImage !== "none" || s.filter !== "none") uncertain = true;
            if (s.backgroundColor !== "rgba(0, 0, 0, 0)") layers.unshift(s.backgroundColor);
        }
        if (uncertain) { complex++; continue; }
        const fg = placeholder ? getComputedStyle(el, "::placeholder").color : style.color;
        const limit = parseFloat(style.fontSize) >= (Number(style.fontWeight) >= 700 ? 18.67 : 24) ? 3 : 4.5;
        const value = ratio(fg, layers);
        measured++;
        if (value >= limit) continue;
        const name = (el.className || el.parentElement.className || el.tagName).slice(0, 95);
        const id = name + (placeholder ? "::placeholder" : "");
        if (!findings.has(id) || findings.get(id).ratio > value)
            findings.set(id, {ratio: +value.toFixed(3), limit, fg, bg: layers.at(-1)});
    }
    return {measured, excluded, complex, findings: Object.fromEntries(findings)};
}
