async ({ cycles, pause }) => {
    if (!Number.isInteger(cycles) || cycles <= 0) throw new Error("Missing cycle count");
    const find = selector => document.querySelector(selector);
    const click = selector => find(selector).click();
    const cell = index => find('tbody tr:nth-child(' + index + ') td')?.textContent.trim();
    const type = (selector, value) => {
        const input = find(selector);
        input.value = value;
        input.dispatchEvent(new Event("input", { bubbles: true }));
    };
    const measure = (name, action, done) => new Promise((resolve, reject) => {
        const observer = new MutationObserver(() => {
            if (!done()) return;
            const elapsed = performance.now() - start;
            observer.disconnect();
            clearTimeout(timeout);
            resolve(elapsed);
        });
        observer.observe(find("#ready"), { childList: true, subtree: true, characterData: true, attributes: true });
        const timeout = setTimeout(() => {
            observer.disconnect();
            reject(new Error(name + " timed out: " + find("#ready").innerText.slice(0, 300)));
        }, 15000);
        const start = performance.now();
        action();
    });

    const mount = () => measure("mount", () => click("#toggle"), () => cell(2) === "7919");
    const unmount = () => measure("unmount", () => click("#toggle"), () => !find("#workload"));
    const search = ".omni-grid-search input";
    const header = ".omni-grid-th-sort";
    const field = "#typing input";
    const samples = {};
    await mount();
    for (let i = -5; i < 25; i++) {
        const run = async (key, action, done) => {
            const duration = await measure(key, action, done);
            if (i >= 0) (samples[key] ??= []).push(duration);
        };
        await run("search", () => type(search, "99999"), () => cell(1) === "99999" && !cell(2));
        await run("clear", () => type(search, ""), () => cell(2) === "7919");
        await run("ascending", () => click(header), () => cell(2) === "1");
        await run("next", () => click(".omni-grid-pager button:last-child"), () => cell(1) === "20");
        await run("filtered", () => type(search, "1"), () => cell(1) === "1" && cell(2) === "10");
        await run("clearSorted", () => type(search, ""), () => cell(1) === "0" && cell(2) === "1");
        await run("descending", () => click(header), () => cell(1) === "99999");
        await run("reset", () => click(header), () => cell(2) === "7919");
        await run("invalid", () => type(field, "bad"), () => find("#typing [role=alert]") && find("#typing .omni-invalid"));
        await run("valid", () => type(field, "ok"), () => !find("#typing [role=alert]") && !find("#typing .omni-invalid"));
    }
    await unmount();

    const heap = [];
    const started = performance.now();
    for (let i = 0; i <= cycles; i++) {
        if (i > 0) {
            await mount();
            if (pause) await new Promise(resolve => setTimeout(resolve, pause));
            await unmount();
        }
        if (i % 25 === 0 || i === cycles) {
            const settled = find("#settled").textContent;
            await measure("settle", () => click("#settle"), () => find("#settled").textContent !== settled);
            const last = find("#sample").textContent;
            await measure("collect", () => click("#collect"), () => find("#sample").textContent !== last);
            heap.push(JSON.parse(find("#sample").textContent));
        }
    }
    const timings = {};
    for (const [name, values] of Object.entries(samples)) {
        values.sort((a, b) => a - b);
        timings[name] = { median: values[12], p95: values[23] };
    }
    return JSON.stringify({ timings, heap, elapsedMs: performance.now() - started });
}
