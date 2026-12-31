// Omni.Blazor overlay and floating UI services — lazily imported ECMAScript module.
import { invokeApi } from './omni-module.js';
import { requestNextPage } from './omni-option-scroll.js';

const ns = {};

// A calendar in the browser top layer outranks every document z-index.
ns.showTooltip = function (tip, x, y, anchor, receiver, revision) {
  if (!tip?.isConnected) return;
  const opening = typeof tip.showPopover === 'function' && !floatingPopoverIsOpen(tip);
  if (!Number.isFinite(x) || !Number.isFinite(y)) {
    if (opening) tip.showPopover();
    return;
  }

  const previous = floatingPopoverRegistry.get(tip);
  if (previous) {
    previous.release?.();
    unobserveFloating(previous);
  }
  const entry = {
    anchor, floating: tip, tooltip: true, alignEnd: false, gap: 10,
    point: anchor ? null : { left: x, right: x, top: y, bottom: y }
  };
  floatingPopoverRegistry.set(tip, entry);
  if (receiver) {
    const lost = () => {
      if (floatingPopoverRegistry.get(tip) !== entry) return;
      ns.floatingPopoverClose(tip);
      receiver.invokeMethodAsync('OnAnchorLost', revision).catch(() => {});
    };
    entry.lost = lost;
    if (!anchor?.isConnected) return lost();
    const key = anchor.dataset.omniTooltipKey;
    const observer = new MutationObserver(() => {
      if (anchor.dataset.omniTooltipKey !== key) lost();
    });
    observer.observe(anchor, { attributes: true, attributeFilter: ['data-omni-tooltip-key'] });
    const describedBy = () => (anchor.getAttribute('aria-describedby') ?? '').split(/\s+/).filter(Boolean);
    const added = tip.id && !describedBy().includes(tip.id);
    if (added) anchor.setAttribute('aria-describedby', [...describedBy(), tip.id].join(' '));
    entry.release = () => {
      observer.disconnect();
      if (!added) return;
      const remaining = describedBy().filter(id => id !== tip.id);
      if (remaining.length) anchor.setAttribute('aria-describedby', remaining.join(' '));
      else anchor.removeAttribute('aria-describedby');
    };
  }
  if (anchor) observeFloating(entry);
  watchDetachedPanels();
  attachFloatingPopoverListeners();
  positionFloatingPopover(entry, { openingTip: opening });
  if (opening) tip.showPopover();
};

ns.viewportHeight = function () {
  return window.innerHeight || document.documentElement.clientHeight || 0;
};

  // Lightweight click-outside dispatcher.
  // The Blazor component registers a DotNet object reference and a CSS selector.
  // Dispatch outside notifications only after the complete click. Closing on
  // mousedown can synchronously re-render WebAssembly components and remove the
  // clicked control before its click handler runs (for example a form Save button).
  const outsideRegistry = new Map();
  document.addEventListener('click', function (e) {
    const pending = [];
    const portal = menuAt(e.target);
    outsideRegistry.forEach(function (entry, key) {
      const target = entry.selector ? document.querySelector(entry.selector) : entry.el;
      if (target && !target.contains(e.target) && !target.contains(portal?.owner ?? null)) {
        pending.push({ key: key, entry: entry });
      }
    });

    if (pending.length === 0) return;
    setTimeout(function () {
      pending.forEach(function (item) {
        if (outsideRegistry.get(item.key) !== item.entry) return;
        item.entry.dotnet.invokeMethodAsync(item.entry.method || 'OnClickOutside').catch(() => {});
      });
    }, 0);
  }, true);

  document.addEventListener('keydown', function (event) {
    if (event.key !== 'Tab') return;
    outsideRegistry.forEach(function (entry, key) {
      if (!entry.closeOnTabExit) return;
      const root = entry.el ?? document.querySelector(entry.selector);
      if (!root?.contains(event.target)) return;
      setTimeout(function () {
        if (outsideRegistry.get(key) !== entry || root.contains(document.activeElement)) return;
        entry.dotnet.invokeMethodAsync(entry.method).catch(() => {});
      }, 0);
    });
  }, true);

  ns.registerClickOutside = function (key, selector, dotnet, method, closeOnTabExit = false) {
    outsideRegistry.set(key, { selector, dotnet, method, closeOnTabExit });
  };
  ns.unregisterClickOutside = function (key, generation) {
    const entry = outsideRegistry.get(key);
    if (!entry || (generation !== undefined && entry.generation !== generation)) return;
    outsideRegistry.delete(key);
    entry.dispose?.();
    if (entry.el) watchDetachedPanels();
  };

  // Register during the opening event. The DOM batch can arrive on either
  // side of this call, so observe only the anchor while the calendar is open.
  ns.mountCalendar = function (key, anchor, dotnet, generation, gap, focusSelector) {
    if (!anchor?.isConnected) return;
    const previous = outsideRegistry.get(key);
    if (previous?.generation >= generation) return;
    ns.unregisterClickOutside(key);
    let current = null;
    function sync() {
      const panel = anchor.querySelector(':scope > .omni-datepicker-popover, :scope > .omni-daterange-popover');
      if (panel === current) return;
      if (current) ns.floatingPopoverClose(current);
      current = panel;
      if (panel?.isConnected) ns.floatingPopoverOpen(anchor, panel, gap, focusSelector);
    }
    const observer = new MutationObserver(sync);
    outsideRegistry.set(key, {
      el: anchor, dotnet, method: 'OnClickOutsideAsync', closeOnTabExit: true, generation,
      dispose() {
        observer.disconnect();
        if (current) ns.floatingPopoverClose(current);
      }
    });
    observer.observe(anchor, { childList: true });
    watchDetachedPanels();
    sync();
  };

  // ESC key dispatcher
  const escRegistry = new Map();

  // The combobox keeps focus while its list is promoted to the top layer.
  // Its own Blazor key handler must receive Escape before an ancestor closes.
  function optionOwnsEscape(event) {
    return event.target?.matches?.(
      ':is([data-omni-scid], [data-omni-acid]) > [role="combobox"][aria-expanded="true"]');
  }
  // Calendar triggers and the calendar grid both handle keys in Blazor.
  // Only a currently expanded picker takes precedence over modal actions.
  function calendarOwnsKey(event) {
    const picker = event.target?.closest?.('[data-omni-dpid], [data-omni-rpid]');
    return !!picker?.querySelector(':scope > [aria-haspopup="dialog"][aria-expanded="true"]');
  }

  // The dialog's capture listener must not dismiss the parent while a
  // registered popup owns the focused control. Pick the innermost owner.
  document.addEventListener('keydown', function (event) {
    if (event.isComposing || event.key !== 'Escape' || event.defaultPrevented) return;
    // An anchored hint keeps focus on its trigger, even inside a menu or dialog.
    for (const entry of floatingPopoverRegistry.values()) {
      if (!entry.tooltip || !entry.lost || !entry.anchor.contains(event.target)) continue;
      event.preventDefault();
      event.stopPropagation();
      if (!event.repeat) entry.lost();
      return;
    }
    if (event.target.closest?.('.omni-menu-branch:popover-open')) return;
    if (!escRegistry.size || optionOwnsEscape(event) || calendarOwnsKey(event) || menuAt(event.target)) return;
    const top = Array.from(overlayStack.values()).at(-1)?.el;
    let selected = null;
    let owner = null;
    for (const [key, entry] of escRegistry) {
      const selector = outsideRegistry.get(key)?.selector;
      const root = selector && document.querySelector(selector);
      // The DOM can close a child before its Server unregister call arrives.
      if (root?.matches('.omni-popover-wrap[data-omni-ppid]:not(.omni-popover-open)')) continue;
      if (top && (!root || !top.contains(root))) continue;
      if (!root?.contains(event.target)) {
        if (!top && !owner) selected = entry;
        continue;
      }
      if (!owner || owner.contains(root)) {
        owner = root;
        selected = entry;
      }
    }
    // While a new popover is registering, its local Escape handler owns this key.
    // A previous (or parent) popup may still have a callback in the registry.
    const popover = event.target.closest?.('.omni-popover-open[data-omni-ppid]');
    if (!selected || (popover && (!owner || !popover.contains(owner)))) return;
    event.preventDefault();
    event.stopPropagation();
    if (event.repeat) return;
    selected.dotnet.invokeMethodAsync(selected.method || 'OnEsc').catch(() => {});
  }, true);
  ns.registerEsc = function (key, dotnet, method) { escRegistry.set(key, { dotnet, method }); };
  ns.unregisterEsc = function (key) { escRegistry.delete(key); };

  // Floating popovers backed by the browser top layer. The element remains in
  // its original DOM position (important because Blazor owns it), while the
  // Popover API lets it escape overflow:hidden/auto ancestors such as dialog
  // and drawer bodies. One shared registry owns resize/scroll/ResizeObserver
  // lifetimes for every date and date-range picker in the current document.
  const floatingPopoverRegistry = new Map();
  let floatingPopoverListenersAttached = false;
  let floatingPopoverFrame = 0;

  function floatingPopoverIsOpen(element) {
    try { return element.matches(':popover-open'); }
    catch { return false; }
  }

  function anchoredTop(anchor, height, viewport, gap, margin) {
    const below = viewport - margin - anchor.bottom - gap;
    const above = anchor.top - gap - margin;
    if (height <= below) return anchor.bottom + gap;
    if (height <= above) return anchor.top - gap - height;

    // Keep at least one usable row, even if the keyboard leaves almost no space.
    const room = Math.floor(Math.max(above, below));
    if (room >= 48) {
      return below >= above ? anchor.bottom + gap : anchor.top - gap - room;
    }
    return Math.max(margin, Math.min(anchor.bottom + gap, viewport - height - margin));
  }

  function effectiveZoom(element) {
    if (element.currentCSSZoom) return element.currentCSSZoom;

    // WebKit can apply zoom without exposing the accumulated currentCSSZoom.
    let zoom = 1;
    for (let node = element; node; node = node.parentElement) {
      zoom *= Number(getComputedStyle(node).zoom) || 1;
    }
    return zoom;
  }

  function positionFloatingPopover(entry, { scrollOnly = false, openingMenu = false, openingTip = false } = {}) {
    const anchor = entry.anchor;
    const floating = entry.floating;
    if ((!entry.point && !anchor?.isConnected) || !floating?.isConnected) return;

    const margin = entry.margin ?? 8;
    const gap = Math.max(0, Number(entry.gap) || 0);
    // Fixed coordinates are relative to the layout viewport. Pinch zoom and
    // the on-screen keyboard can move or shrink the visible rectangle.
    const visual = window.visualViewport;
    const originX = visual?.offsetLeft ?? 0;
    const originY = visual?.offsetTop ?? 0;
    const viewportWidth = Math.min(document.documentElement.clientWidth, visual?.width ?? Infinity);
    const viewportHeight = Math.min(document.documentElement.clientHeight, visual?.height ?? Infinity);
    const maxWidth = Math.max(0, viewportWidth - margin * 2);
    const maxHeight = Math.max(0, viewportHeight - margin * 2);

    // Client rectangles are in viewport pixels, but inline lengths inherit CSS zoom.
    // Chromium reports currentCSSZoom = 1 on a closed native popover.
    // Its visible parent still exposes the inherited scale.
    const zoom = (openingMenu || openingTip) && floating.parentElement
      ? effectiveZoom(floating.parentElement) * (Number(getComputedStyle(floating).zoom) || 1)
      : effectiveZoom(floating);
    const anchorRect = entry.point ?? anchor.getBoundingClientRect();
    if (entry.tooltip) {
      // Percentages resolve against the hint itself, including asynchronous
      // content changes. No second synchronous layout is needed to read its size.
      const above = anchorRect.top - originY > originY + viewportHeight - anchorRect.bottom;
      const x = (anchorRect.left + anchorRect.right) / 2;
      const y = above ? anchorRect.top - gap : anchorRect.bottom + gap;
      // CSS percentages track changes to the tooltip's own size. Only its
      // reference point, scale and viewport can change these constraints.
      const last = entry.placement;
      if (last && last.x === x && last.y === y && last.above === above && last.zoom === zoom &&
          last.originX === originX && last.originY === originY &&
          last.width === viewportWidth && last.height === viewportHeight) return;
      entry.placement = { x, y, above, zoom, originX, originY, width: viewportWidth, height: viewportHeight };
      const minX = (originX + margin - x) / zoom;
      const minY = (originY + margin - y) / zoom;
      const maxX = (originX + viewportWidth - margin - x) / zoom;
      const maxY = (originY + viewportHeight - margin - y) / zoom;
      Object.assign(floating.style, {
        maxWidth: Math.min(240, maxWidth / zoom) + 'px',
        maxHeight: maxHeight / zoom + 'px',
        left: x / zoom + 'px',
        top: y / zoom + 'px',
        transform: `translate(clamp(${minX}px, -50%, ${maxX}px - 100%), ` +
          `clamp(${minY}px, ${above ? '-100%' : '0px'}, ${maxY}px - 100%))`
      });
      return;
    }
    const alignEnd = entry.alignEnd ?? (getComputedStyle(anchor).direction === 'rtl');
    // Scroll events also bubble from lists within the panel. Keep the last
    // measurements only for this open entry. Resizes always remeasure content.
    const previous = entry.position;
    if (scrollOnly && previous && previous.zoom === zoom && previous.alignEnd === alignEnd &&
        previous.originX === originX && previous.originY === originY &&
        previous.viewportWidth === viewportWidth && previous.viewportHeight === viewportHeight &&
        previous.left === anchorRect.left && previous.right === anchorRect.right &&
        previous.top === anchorRect.top && previous.bottom === anchorRect.bottom) return;
    entry.position = {
      zoom, alignEnd, originX, originY, viewportWidth, viewportHeight,
      left: anchorRect.left, right: anchorRect.right, top: anchorRect.top, bottom: anchorRect.bottom
    };
    if (openingMenu) {
      floating.style.visibility = 'visible';
      floating.style.display = 'block';
      floating.style.boxSizing = 'border-box';
    }
    // Measuring at viewport height temporarily expands a constrained menu and
    // clamps its scroll position, even if its final dimensions stay the same.
    const menuScroll = entry.root === floating && !openingMenu ? floating.scrollTop : 0;
    floating.style.maxWidth = maxWidth / zoom + 'px';
    const listbox = floating.getAttribute('role') === 'listbox' ||
      floating.hasAttribute('data-virtual-active') || floating.hasAttribute('data-scroll-active');
    floating.style.maxHeight = (listbox ? Math.min(maxHeight, 280 * zoom) : maxHeight) / zoom + 'px';
    floating.style.overflow = 'auto';
    floating.style.inset = 'auto';
    floating.style.margin = '0';
    floating.style.left = '0px';
    floating.style.top = '0px';

    if (listbox) floating.style.width = Math.min(maxWidth, anchorRect.width) / zoom + 'px';
    // Present the menu with all constraints in place to avoid a layout at its natural size.
    if (openingMenu && entry.promoted) floating.showPopover();
    const floatingRect = floating.getBoundingClientRect();

    let left = alignEnd
      ? anchorRect.right - floatingRect.width
      : anchorRect.left;
    left = originX + Math.max(margin, Math.min(left - originX, viewportWidth - floatingRect.width - margin));

    const relative = { top: anchorRect.top - originY, bottom: anchorRect.bottom - originY };
    const preferred = anchoredTop(relative, floatingRect.height, viewportHeight, gap, margin);
    const room = Math.floor(Math.max(relative.top, viewportHeight - relative.bottom) - gap - margin);
    let height = floatingRect.height;
    if (room >= 48 && height > room) {
      floating.style.maxHeight = room / zoom + 'px';
      height = floating.getBoundingClientRect().height;
    }
    const top = originY + Math.max(margin, Math.min(preferred, viewportHeight - height - margin));

    floating.style.left = Math.round(left) / zoom + 'px';
    floating.style.top = Math.round(top) / zoom + 'px';
    if (menuScroll) floating.scrollTop = menuScroll;
  }

  let floatingResizePending = false;

  function reflowFloatingPopovers() {
    floatingPopoverFrame = 0;
    const scrollOnly = !floatingResizePending;
    floatingResizePending = false;
    for (const entry of floatingPopoverRegistry.values()) positionFloatingPopover(entry, { scrollOnly });
    for (const entry of contextMenuRegistry.values()) positionFloatingPopover(entry, { scrollOnly });
  }

  function scheduleFloatingPopoverReflow(event) {
    if (!floatingPopoverRegistry.size && !contextMenuRegistry.size) return;
    if (event?.type !== 'scroll') floatingResizePending = true;
    if (floatingPopoverFrame) return;
    floatingPopoverFrame = requestAnimationFrame(reflowFloatingPopovers);
  }

  // A menu and a floating panel can share an anchor. Release the element
  // only after both owners have closed, even when removed in the same render.
  const resizeTargets = new Map();
  let floatingObserver = null;

  function observeFloating(entry) {
    if (typeof ResizeObserver !== 'function') return;
    floatingObserver ??= new ResizeObserver(scheduleFloatingPopoverReflow);
    for (const target of [entry.anchor, entry.floating]) {
      if (!target) continue;
      const count = resizeTargets.get(target) ?? 0;
      if (!count) floatingObserver.observe(target);
      resizeTargets.set(target, count + 1);
    }
  }

  function unobserveFloating(entry) {
    if (!floatingObserver || (entry.tooltip && !entry.anchor)) return;
    for (const target of [entry.anchor, entry.floating]) {
      const count = resizeTargets.get(target);
      if (!count) continue;
      if (count > 1) resizeTargets.set(target, count - 1);
      else {
        floatingObserver.unobserve(target);
        resizeTargets.delete(target);
      }
    }
    if (!resizeTargets.size) {
      floatingObserver.disconnect();
      floatingObserver = null;
    }
  }

  const orientationTarget = window.screen?.orientation ?? window;
  const orientationEvent = window.screen?.orientation ? 'change' : 'orientationchange';

  function attachFloatingPopoverListeners() {
    if (floatingPopoverListenersAttached) return;
    orientationTarget.addEventListener(orientationEvent, scheduleFloatingPopoverReflow);
    window.addEventListener('resize', scheduleFloatingPopoverReflow, { passive: true });
    window.addEventListener('scroll', scheduleFloatingPopoverReflow, { passive: true, capture: true });
    window.visualViewport?.addEventListener('resize', scheduleFloatingPopoverReflow);
    window.visualViewport?.addEventListener('scroll', scheduleFloatingPopoverReflow);
    floatingPopoverListenersAttached = true;
  }

  function detachFloatingPopoverListeners() {
    if (!floatingPopoverListenersAttached || floatingPopoverRegistry.size || contextMenuRegistry.size) return;
    orientationTarget.removeEventListener(orientationEvent, scheduleFloatingPopoverReflow);
    window.removeEventListener('resize', scheduleFloatingPopoverReflow);
    window.removeEventListener('scroll', scheduleFloatingPopoverReflow, { capture: true });
    floatingPopoverListenersAttached = false;
    window.visualViewport?.removeEventListener('resize', scheduleFloatingPopoverReflow);
    window.visualViewport?.removeEventListener('scroll', scheduleFloatingPopoverReflow);
    if (floatingPopoverFrame) cancelAnimationFrame(floatingPopoverFrame);
    floatingPopoverFrame = 0;
    floatingResizePending = false;
  }

  ns.floatingPopoverOpen = function (anchor, floating, gap, autofocusSelector) {
    if (!anchor?.isConnected || !floating?.isConnected) return false;
    ns.floatingPopoverClose(floating);

    // An autofocus target must be visible on the first layout. Otherwise
    // inherited visibility can still be hidden when the grid receives focus.
    // Positioning finishes synchronously before the browser can paint.
    floating.style.visibility = autofocusSelector ? 'visible' : 'hidden';
    if (typeof floating.showPopover === 'function' && !floatingPopoverIsOpen(floating)) {
      floating.showPopover();
    }

    const entry = { anchor, floating, gap };
    observeFloating(entry);
    floatingPopoverRegistry.set(floating, entry);
    watchDetachedPanels();
    attachFloatingPopoverListeners();
    positionFloatingPopover(entry);
    floating.style.visibility = 'visible';

    if (autofocusSelector) {
      const focusTarget = floating.querySelector(autofocusSelector);
      if (focusTarget) {
        try { focusTarget.focus({ preventScroll: true }); }
        catch { try { focusTarget.focus(); } catch { } }
      }
    }
    return true;
  };

  ns.floatingPopoverClose = function (floating) {
    if (!floating) return;
    const entry = floatingPopoverRegistry.get(floating);
    entry?.release?.();
    if (entry) unobserveFloating(entry);
    floatingPopoverRegistry.delete(floating);
    watchDetachedPanels();
    if (typeof floating.hidePopover === 'function' && floatingPopoverIsOpen(floating)) {
      try { floating.hidePopover(); } catch { }
    }
    detachFloatingPopoverListeners();
  };

  // Keep focus on the combobox. Scroll the panel only, never the document.
  // The panel listener is attached too late to cancel the opening arrow key.
  // React to the Blazor DOM patch without waiting for a second server round trip.
  // Only direct children can replace the panel. Option changes are handled inside it.
  function watchOptionPanel(trigger, selector) {
    const root = trigger.parentElement;
    let current = null;
    let registration = null;
    function sync() {
      const panel = root.querySelector(selector);
      if (panel === current) return;
      registration?.dispose();
      current = panel;
      registration = panel ? ns.mountOptionPanel(panel) : null;
    }
    const observer = new MutationObserver(sync);
    observer.observe(root, { childList: true });
    sync();
    return {
      dispose() {
        observer.disconnect();
        registration?.dispose();
        registration = current = null;
      }
    };
  }

  ns.mountSelectTrigger = function (trigger) {
    if (!trigger) return null;
    function onKey(event) {
      if (event.altKey || event.ctrlKey || event.metaKey || event.isComposing ||
          trigger.getAttribute('aria-readonly') === 'true') return;
      if (event.key === 'ArrowDown' || event.key === 'ArrowUp') event.preventDefault();
    }
    trigger.addEventListener('keydown', onKey);
    const panels = watchOptionPanel(trigger, ':scope > .omni-select-panel');
    return {
      dispose() {
        trigger.removeEventListener('keydown', onKey);
        panels.dispose();
      }
    };
  };

  ns.mountAutoCompleteTrigger = function (trigger) {
    return trigger ? watchOptionPanel(trigger, ':scope > .omni-autocomplete-panel') : null;
  };

  ns.mountOptionPanel = function (panel) {
    const anchor = panel?.parentElement;
    const trigger = anchor?.querySelector('[role="combobox"]');
    if (!trigger || !panel.isConnected) return null;
    const floating = typeof panel.showPopover === 'function';
    if (floating) {
      panel.setAttribute('popover', 'manual');
      ns.floatingPopoverOpen(anchor, panel, 4);
    }
    let lastIndex;
    let seeking = false;
    function reveal() {
      // Appending a page must not reveal an unchanged keyboard selection,
      // including the page that first crosses the virtualization threshold.
      const index = panel.dataset.virtualActive ?? panel.dataset.scrollActive;
      const active = panel.querySelector('[role="option"].omni-active');
      if (index !== undefined) {
        // Only move the viewport on a keyboard jump, never on wheel/touch recycling.
        if (active) trigger.setAttribute('aria-activedescendant', active.id);
        else trigger.removeAttribute('aria-activedescendant');
        if (index !== lastIndex) {
          lastIndex = index;
          seeking = true;
        }
        if (!seeking) return;
        if (!active) {
          if (panel.dataset.rowHeight && Number(index) >= 0)
            panel.scrollTop = Number(index) * Number(panel.dataset.rowHeight);
          return;
        }
        seeking = false;
      } else if (lastIndex !== undefined) {
        lastIndex = undefined;
        if (!active) trigger.removeAttribute('aria-activedescendant');
      }
      if (!active) return;
      const host = panel.getBoundingClientRect();
      const item = active.getBoundingClientRect();
      if (item.bottom > host.bottom - 4) panel.scrollTop += item.bottom - host.bottom + 4;
      else if (item.top < host.top + 4) panel.scrollTop -= host.top + 4 - item.top;
    }
    function navigate(event) {
      if (event.altKey || event.ctrlKey || event.metaKey || event.isComposing) return;
      if (lastIndex !== undefined && ['Home', 'End'].includes(event.key)) {
        seeking = true;
        reveal();
      }
      if (['ArrowUp', 'ArrowDown', 'Home', 'End'].includes(event.key) ||
          (trigger.tagName === 'INPUT' && event.key === 'Enter')) event.preventDefault();
    }
    const observer = new MutationObserver(reveal);
    observer.observe(panel, { subtree: true, childList: true, attributes: true, attributeFilter: ['class', 'data-virtual-active', 'data-scroll-active'] });
    panel.addEventListener('scroll', requestNextPage, { passive: true });
    trigger.addEventListener('keydown', navigate);
    reveal();
    return {
      dispose() {
        observer.disconnect();
        if (lastIndex !== undefined && !trigger.hasAttribute('aria-controls')) trigger.removeAttribute('aria-activedescendant');
        panel.removeEventListener('scroll', requestNextPage);
        trigger.removeEventListener('keydown', navigate);
        if (floating) ns.floatingPopoverClose(panel);
      }
    };
  };

  // Flyout viewport-flip helper — keeps nested submenus inside the window.
  // Delegated pointerover on a root container: when entering a .omni-menubar-sub,
  // measure its direct-child .omni-menubar-flyout and toggle `.omni-flip-inline` on
  // the wrapper if the panel would overflow the right edge. Mirrors Radzen's
  // data-flyout-flip / Metronic's data-kt-menu-flip with progressive enhancement:
  // the flyout works without it, just may clip near the right edge of the viewport.
  const flipRegistry = new Map(); // key -> { root, handler }
  function flipMeasure(sub) {
    if (!sub || !sub.classList || !sub.classList.contains('omni-menubar-sub')) return;
    const flyout = sub.querySelector(':scope > .omni-menubar-flyout');
    if (!flyout) return;
    // Temporarily clear the flip so we measure the "natural" right-opening position
    const wasFlipped = sub.classList.contains('omni-flip-inline');
    if (wasFlipped) sub.classList.remove('omni-flip-inline');
    const r = flyout.getBoundingClientRect();
    const vw = window.innerWidth;
    const margin = 8;
    const overflowsRight = r.right > vw - margin;
    if (overflowsRight) sub.classList.add('omni-flip-inline');
    else if (wasFlipped) sub.classList.remove('omni-flip-inline');
  }
  ns.registerFlyoutFlip = function (key, rootSelector) {
    const root = typeof rootSelector === 'string' ? document.querySelector(rootSelector) : rootSelector;
    if (!root) return;
    // Avoid duplicate registration
    if (flipRegistry.has(key)) ns.unregisterFlyoutFlip(key);
    const handler = function (e) {
      const sub = e.target && e.target.closest && e.target.closest('.omni-menubar-sub');
      if (sub && root.contains(sub)) flipMeasure(sub);
    };
    root.addEventListener('pointerover', handler, true);
    // Also re-measure on focus-within (keyboard nav)
    const focusHandler = function (e) {
      const sub = e.target && e.target.closest && e.target.closest('.omni-menubar-sub');
      if (sub && root.contains(sub)) flipMeasure(sub);
    };
    root.addEventListener('focusin', focusHandler, true);
    flipRegistry.set(key, { root, handler, focusHandler });
  };
  ns.unregisterFlyoutFlip = function (key) {
    const entry = flipRegistry.get(key);
    if (!entry) return;
    try { entry.root.removeEventListener('pointerover', entry.handler, true); } catch {}
    try { entry.root.removeEventListener('focusin', entry.focusHandler, true); } catch {}
    flipRegistry.delete(key);
  };

  // ─── Panel-menu collapsed-mode flyout ───
  // When a OmniPanelMenu is rendered inside a collapsed (icon-only) OmniSidebar,
  // items with children expose `data-pm-trigger="1"` and ship a sibling
  // `.omni-panel-menu-flyout` element (initially hidden via CSS). This helper:
  //   • Measures the trigger via getBoundingClientRect() and positions the
  //     flyout as `position:fixed` so it escapes the sidebar's overflow:auto.
  //   • Toggles `.omni-flyout-open` on the trigger wrapper to drive the CSS
  //     reveal (visibility + opacity transition).
  //   • Honours a ~220 ms close grace via setTimeout — re-entering the trigger
  //     or its flyout cancels the close (handles the diagonal-traversal gap
  //     mature menu libs solve with their CancellationToken/timer pattern).
  //   • Snaps instantly to a different trigger when the user moves between
  //     siblings (replicates MudBlazor's "transient" behavior).
  //   • Closes on Escape / scroll of the host / window resize.
  const pmRegistry = new Map(); // key -> { root, handlers, timer, open }
  function pmPosition(trigger, flyout) {
    const r = trigger.getBoundingClientRect();
    const margin = 8;
    flyout.style.visibility = 'hidden';     // measure unbiased
    flyout.style.display = 'block';
    const fw = flyout.offsetWidth || 280;
    const fh = flyout.offsetHeight || 240;
    flyout.style.display = '';
    flyout.style.visibility = '';
    const vw = window.innerWidth;
    const vh = window.innerHeight;
    let left = r.right + margin;
    if (left + fw > vw - 8) left = Math.max(8, r.left - margin - fw); // flip
    let top = r.top;
    if (top + fh > vh - 8) top = Math.max(8, vh - fh - 8);
    flyout.style.left = left + 'px';
    flyout.style.top = top + 'px';
  }
  function pmOpen(entry, trigger) {
    const flyout = trigger.querySelector(':scope > .omni-panel-menu-flyout');
    if (!flyout) return;
    if (entry.open && entry.open !== trigger) {
      entry.open.classList.remove('omni-flyout-open');
    }
    clearTimeout(entry.timer);
    entry.timer = null;
    pmPosition(trigger, flyout);
    trigger.classList.add('omni-flyout-open');
    entry.open = trigger;
  }
  function pmScheduleClose(entry) {
    clearTimeout(entry.timer);
    entry.timer = setTimeout(() => {
      if (entry.open) entry.open.classList.remove('omni-flyout-open');
      entry.open = null;
      entry.timer = null;
    }, 220);
  }
  function pmCancelClose(entry) {
    if (entry.timer) { clearTimeout(entry.timer); entry.timer = null; }
  }
  function pmCloseNow(entry) {
    clearTimeout(entry.timer);
    if (entry.open) entry.open.classList.remove('omni-flyout-open');
    entry.open = null;
    entry.timer = null;
  }
  ns.registerPanelMenuFlyout = function (key, rootSelector) {
    const root = typeof rootSelector === 'string' ? document.querySelector(rootSelector) : rootSelector;
    if (!root) return;
    if (pmRegistry.has(key)) ns.unregisterPanelMenuFlyout(key);
    const entry = { root, open: null, timer: null };

    const onOver = function (e) {
      const trigger = e.target.closest && e.target.closest('.omni-panel-menu-item-wrap[data-pm-trigger="1"]');
      if (trigger && root.contains(trigger)) {
        pmOpen(entry, trigger);
        return;
      }
      // Pointer moved over a flyout — cancel any pending close.
      const flyout = e.target.closest && e.target.closest('.omni-panel-menu-flyout');
      if (flyout && root.contains(flyout)) {
        pmCancelClose(entry);
      }
    };
    const onOut = function (e) {
      // Only react when leaving the currently-open trigger subtree (trigger + its flyout)
      if (!entry.open) return;
      const to = e.relatedTarget;
      const within = to && (entry.open.contains(to) ||
                            (entry.open.querySelector(':scope > .omni-panel-menu-flyout') &&
                             entry.open.querySelector(':scope > .omni-panel-menu-flyout').contains(to)));
      if (!within) pmScheduleClose(entry);
    };
    const onKey = function (event) {
      if (event.key !== 'Escape' || event.isComposing || event.defaultPrevented) return;
      if (entry.open) {
        pmCloseNow(entry);
        return;
      }
      // Server can render a drawer before its scroll lock and focus trap arrive.
      // Use the existing backdrop action only while no registered layer owns Escape.
      if (event.repeat || overlayStack.size || escRegistry.size || contextMenuRegistry.size ||
          !root.isConnected || !root.matches('aside[aria-modal="true"][data-open]') ||
          optionOwnsEscape(event) || calendarOwnsKey(event)) return;
      const backdrop = root.nextElementSibling;
      if (!backdrop?.matches('.omni-drawer-backdrop')) return;
      event.preventDefault();
      backdrop.click();
    };
    const onScroll = function () { pmCloseNow(entry); };
    const onResize = function () {
      if (!entry.open) return;
      const flyout = entry.open.querySelector(':scope > .omni-panel-menu-flyout');
      if (flyout) pmPosition(entry.open, flyout);
    };

    root.addEventListener('pointerover', onOver, true);
    root.addEventListener('pointerout', onOut, true);
    document.addEventListener('keydown', onKey);
    root.addEventListener('scroll', onScroll, true);
    window.addEventListener('resize', onResize);

    entry.handlers = { onOver, onOut, onKey, onScroll, onResize };
    pmRegistry.set(key, entry);
  };
  ns.unregisterPanelMenuFlyout = function (key) {
    const entry = pmRegistry.get(key);
    if (!entry) return;
    pmCloseNow(entry);
    try { entry.root.removeEventListener('pointerover', entry.handlers.onOver, true); } catch {}
    try { entry.root.removeEventListener('pointerout', entry.handlers.onOut, true); } catch {}
    try { document.removeEventListener('keydown', entry.handlers.onKey); } catch {}
    try { entry.root.removeEventListener('scroll', entry.handlers.onScroll, true); } catch {}
    try { window.removeEventListener('resize', entry.handlers.onResize); } catch {}
    pmRegistry.delete(key);
  };


  // Smart-position a floating element near (x, y).
  // Measures the element after render and flips/clamps so it stays inside the
  // viewport. Mirrors Radzen's Radzen.openPopup smart-position algorithm:
  //   - if right edge overflows, slide left so it fits
  //   - if bottom edge overflows AND there's room above the click, flip upward
  //   - else clamp to viewport with a small margin
  ns.positionContextMenu = function (selector, x, y) {
    const el = document.querySelector(selector);
    if (!el) return;
    el.style.visibility = 'hidden';
    el.style.display = 'block';
    el.style.left = '0px';
    el.style.top = '0px';
    const rect = el.getBoundingClientRect();
    const vw = window.innerWidth;
    const vh = window.innerHeight;
    const margin = 4;

    let left = x;
    if (left + rect.width > vw - margin) left = Math.max(margin, vw - rect.width - margin);

    let top = y;
    if (top + rect.height > vh - margin) {
      if (y - rect.height > margin) top = y - rect.height;
      else top = Math.max(margin, vh - rect.height - margin);
    }

    el.style.left = left + 'px';
    el.style.top = top + 'px';
    el.style.visibility = 'visible';
  };

  // Context-menu lifecycle owned by one portal host. Unlike the generic
  // outside/Escape registries this also handles trigger anchoring, roving focus,
  // initial focus and focus restoration as one deterministic unit.
  const contextMenuRegistry = new Map();
  // The portal can disappear one render before .NET sends its focus decision.
  // Keep at most the last opener, without retaining the removed tree or callback.
  let detachedMenu = null;

  function menuItemAvailable(item) {
    return !item.matches(':disabled, [aria-disabled="true"]') && !item.closest('[hidden], [inert]')
      && item.getClientRects().length > 0 && getComputedStyle(item).visibility !== 'hidden';
  }

  function contextMenuFocus(root, edgeOrDelta, items = Array.from(root.querySelectorAll('[role="menuitem"]')).filter(menuItemAvailable)) {
    if (!items.length) return;
    const current = items.indexOf(document.activeElement);
    let next;
    if (edgeOrDelta === 'first') next = 0;
    else if (edgeOrDelta === 'last') next = items.length - 1;
    else next = current < 0
      ? (edgeOrDelta > 0 ? 0 : items.length - 1)
      : (current + edgeOrDelta + items.length) % items.length;
    try { items[next].focus({ preventScroll: true }); } catch { items[next].focus(); }
    const scroll = items[next].closest('.omni-menu-branch, .omni-context-menu, .omni-menu-scroll');
    if (scroll && scroll.scrollHeight > scroll.clientHeight) {
      const rect = items[next].getBoundingClientRect();
      const bounds = scroll.getBoundingClientRect();
      const delta = Math.min(0, rect.top - bounds.top) || Math.max(0, rect.bottom - bounds.bottom);
      if (delta) scroll.scrollTop += delta / effectiveZoom(scroll);
    }
  }

  function searchMenu(event, state, candidates) {
    if (event.defaultPrevented || event.isComposing || event.ctrlKey || event.altKey || event.metaKey ||
        event.key.length !== 1 || !event.key.trim() || event.target.isContentEditable ||
        event.target.closest('input, textarea, select, [role="textbox"], [role="combobox"]')) return;
    const normalize = value => value.trim().normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
    const key = normalize(event.key);
    if (!key) return;
    const now = performance.now();
    const prefix = state.prefix && now - state.last < 700 ? state.prefix : '';
    const cycling = prefix === key;
    const text = cycling ? key : prefix + key;
    const items = candidates().filter(menuItemAvailable);
    const current = items.indexOf(document.activeElement);
    // If the next letter cannot extend the current prefix, try it as a new search.
    function find(query, includeCurrent) {
      const start = current < 0 ? 0 : current + (includeCurrent ? 0 : 1);
      for (let offset = 0; offset < items.length; offset++) {
        const item = items[(start + offset) % items.length];
        const label = item.getAttribute('aria-label') ||
          item.querySelector('.omni-menu-item-label')?.textContent || item.textContent;
        if (normalize(label).startsWith(query)) return item;
      }
    }
    let query = text;
    let match = find(query, prefix && !cycling);
    if (!match && text !== key) {
      query = key;
      match = find(query, false);
    }
    if (match) {
      event.preventDefault();
      event.stopPropagation();
      state.prefix = query;
      state.last = now;
      match.focus({ preventScroll: true });
      match.scrollIntoView({ block: 'nearest', inline: 'nearest' });
      return;
    }
    state.prefix = '';
  }

  // Context-menu hosts own their own focus and Escape handling. Other menus
  // need one keyboard entry point, even when their children change.
  const menuBindings = new WeakMap();
  const menuSteps = new Map([['ArrowDown', 1], ['ArrowUp', -1], ['Home', 'first'], ['End', 'last']]);

  // Native popovers keep the nested menu outside clipped or scrolling ancestors.
  const openBranches = new Set();
  function bindMenuBranch(root, items, search) {
    const panel = root.parentElement;
    if (!panel?.matches('.omni-menu-branch[popover]')) return null;
    const trigger = panel.previousElementSibling;
    let active = null;
    let observer = null;
    let frame = 0;

    function position() {
      frame = 0;
      if (!panel.matches(':popover-open') || !trigger.isConnected) return;
      const view = window.visualViewport;
      const left = (view?.offsetLeft || 0) + 6;
      const top = (view?.offsetTop || 0) + 6;
      const right = left + (view?.width || document.documentElement.clientWidth) - 12;
      const bottom = top + (view?.height || document.documentElement.clientHeight) - 12;
      const zoom = effectiveZoom(panel);
      panel.style.maxWidth = Math.max(0, right - left) / zoom + 'px';
      panel.style.maxHeight = Math.max(0, bottom - top) / zoom + 'px';
      const anchor = trigger.getBoundingClientRect();
      const rect = panel.getBoundingClientRect();
      const before = anchor.left - left;
      const after = right - anchor.right;
      const rtl = getComputedStyle(trigger).direction === 'rtl';
      const useLeft = rtl ? before >= rect.width || before > after : after < rect.width && before > after;
      const x = useLeft ? anchor.left - rect.width : anchor.right;
      panel.style.left = Math.max(left, Math.min(x, right - rect.width)) / zoom + 'px';
      panel.style.top = Math.max(top, Math.min(anchor.top, bottom - rect.height)) / zoom + 'px';
    }

    function schedule() {
      if (!frame) frame = requestAnimationFrame(position);
    }
    function stop() {
      if (openBranches.delete(root)) watchDetachedPanels();
      active?.abort();
      active = null;
      observer?.disconnect();
      observer = null;
      cancelAnimationFrame(frame);
      frame = 0;
    }
    function toggle() {
      stop();
      const open = panel.matches(':popover-open');
      trigger.setAttribute('aria-expanded', String(open));
      search.prefix = '';
      if (!open || !root.isConnected) return;
      openBranches.add(root);
      watchDetachedPanels();
      active = new AbortController();
      const options = { signal: active.signal, passive: true };
      window.addEventListener('resize', schedule, options);
      window.addEventListener('scroll', schedule, { ...options, capture: true });
      window.visualViewport?.addEventListener('resize', schedule, options);
      window.visualViewport?.addEventListener('scroll', schedule, options);
      observer = new ResizeObserver(schedule);
      observer.observe(trigger);
      observer.observe(panel);
      position();
      const enabled = items().filter(menuItemAvailable);
      for (const item of enabled) item.tabIndex = -1;
      if (enabled.length) contextMenuFocus(root, 'first', enabled);
      else {
        root.tabIndex = -1;
        root.focus({ preventScroll: true });
      }
    }
    function close() {
      if (panel.matches(':popover-open')) panel.hidePopover();
      if (trigger.isConnected) trigger.focus({ preventScroll: true });
    }
    function activate(event) {
      const command = event.target.closest('[role=menuitem]');
      if (!command || command.hasAttribute('popovertarget') || command.matches(':disabled,[aria-disabled=true]')) return;
      close();
    }
    panel.addEventListener('click', activate);
    panel.addEventListener('toggle', toggle);
    toggle();
    return {
      close,
      dispose() {
        stop();
        panel.removeEventListener('click', activate);
        panel.removeEventListener('toggle', toggle);
      }
    };
  }

  ns.attachMenu = function (root) {
    if (!root?.isConnected || root.closest('.omni-context-menu') || menuBindings.has(root)) return;
    const items = () => Array.from(root.querySelectorAll('[role="menuitem"]'))
      .filter(item => item.closest('[role="menu"]') === root);
    function sync() {
      const all = items();
      const enabled = all.filter(menuItemAvailable);
      const current = enabled.includes(document.activeElement) ? document.activeElement : enabled[0];
      for (const item of all) item.tabIndex = item === current ? 0 : -1;
    }
    const search = {};
    const branch = bindMenuBranch(root, items, search);
    function navigate(event) {
      if (event.target.closest('[role="menu"]') !== root || event.altKey || event.ctrlKey || event.metaKey) return;
      if (event.defaultPrevented || event.isComposing ||
          event.target.closest('input, textarea, select, [contenteditable=true], [role=textbox], [role=combobox]')) return;
      if (event.key === 'ArrowLeft' || event.key === 'ArrowRight' || event.key === 'Escape') {
        const forward = event.key !== 'Escape' &&
          (event.key === 'ArrowRight') !== (getComputedStyle(root).direction === 'rtl');
        const target = event.target.closest('[role=menuitem][popovertarget]');
        if (forward ? !target : !branch) return;
        event.preventDefault();
        event.stopPropagation();
        if (event.repeat) return;
        if (forward) target.click();
        else branch.close();
        return;
      }
      const step = menuSteps.get(event.key);
      if (step === undefined) return searchMenu(event, search, items);
      search.prefix = '';
      event.preventDefault();
      event.stopPropagation();
      contextMenuFocus(root, step, items().filter(menuItemAvailable));
    }
    const observer = new MutationObserver(sync);
    observer.observe(root, { childList: true, subtree: true, attributes: true,
      attributeFilter: ['disabled', 'aria-disabled', 'hidden', 'inert'] });
    root.addEventListener('keydown', navigate);
    root.addEventListener('focusin', sync);
    menuBindings.set(root, { observer, navigate, sync, branch });
    sync();
    if (root.hasAttribute('data-omni-focus-menu')) {
      const enabled = items().filter(menuItemAvailable);
      const current = enabled.find(item => item.getAttribute('aria-current') === 'true');
      if (enabled.length) contextMenuFocus(root, 'first', current ? [current] : enabled);
    }
  };

  ns.detachMenu = function (root) {
    const binding = menuBindings.get(root);
    if (!binding) return;
    binding.branch?.dispose();
    binding.observer.disconnect();
    root.removeEventListener('keydown', binding.navigate);
    root.removeEventListener('focusin', binding.sync);
    menuBindings.delete(root);
  };

  // The portal lives outside its owner in the DOM. Only the overlay containing
  // the original trigger may delegate focus and keyboard handling to this menu.
  function menuAt(target) {
    for (const entry of contextMenuRegistry.values()) {
      if (entry.root.contains(target)) return entry;
    }
    return null;
  }

  function contextMenuOpener(entry) {
    if (entry.opener && entry.opener.isConnected) return entry.opener;
    if (!entry.key) return null;
    try { return document.querySelector('[aria-controls="' + CSS.escape(entry.key) + '"]'); }
    catch { return null; }
  }

  ns.contextMenuClose = function (key, restoreFocus) {
    const entry = contextMenuRegistry.get(key);
    if (!entry) {
      if (detachedMenu?.key === key) {
        const opener = detachedMenu.opener.deref();
        detachedMenu = null;
        if (restoreFocus && opener?.isConnected && availableForFocus(opener))
          opener.focus({ preventScroll: true });
      }
      return;
    }
    document.removeEventListener('mousedown', entry.onPointerDown, true);
    entry.root.removeEventListener('keydown', entry.onKeyDown, true);
    entry.root.removeEventListener('focusin', entry.onFocus);
    entry.levelObserver?.disconnect();
    if (entry.focusTimers) entry.focusTimers.forEach(clearTimeout);
    contextMenuRegistry.delete(key);
    watchDetachedPanels();
    if (entry.promoted) {
      if (floatingPopoverIsOpen(entry.root)) entry.root.hidePopover();
      entry.root.removeAttribute('popover');
    }
    unobserveFloating(entry);
    detachFloatingPopoverListeners();
    Object.assign(entry.root.style, entry.original);
    const opener = contextMenuOpener(entry);
    if (opener) opener.setAttribute('aria-expanded', 'false');
    if (restoreFocus && opener && typeof opener.focus === 'function') {
      try { opener.focus({ preventScroll: true }); } catch { opener.focus(); }
    }
  };

  function focusMenuLevel(entry, revision) {
    const root = entry.root;
    if (!root.isConnected || contextMenuRegistry.get(entry.key) !== entry ||
        root.dataset.omniMenuRevision !== revision) return;
    entry.search.prefix = '';
    const index = Number(root.dataset.omniMenuFocus);
    positionFloatingPopover(entry);
    const items = Array.from(root.querySelectorAll('[role="menuitem"]:not([data-omni-back])'));
    const next = items[index];
    const target = (next && menuItemAvailable(next) ? next : items.find(menuItemAvailable)) ??
      root.querySelector('[data-omni-back]');
    target?.focus({ preventScroll: true });
    target?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
  }

  ns.contextMenuOpen = function (key, root, x, y, anchored, alignEnd, dotnet) {
    if (!key || !root?.isConnected) return;
    ns.contextMenuClose(key, false);

    const active = document.activeElement;
    // Pointer activation in WebKit can leave focus on the body or another control.
    // Capture the actual trigger before closing removes its aria-controls attribute.
    const trigger = anchored ? contextMenuOpener({ key }) : null;
    const pointer = trigger ? null : document.elementFromPoint(x, y);
    const clicked = anchored && (x || y) ? pointer?.closest('button, a[href], [role="button"]') : null;
    const opener = trigger || clicked ||
      (anchored && active && active !== document.body && !root.contains(active) ? active : null);
    const owner = opener ?? pointer;
    if (opener) opener.setAttribute('aria-expanded', 'true');
    const original = {};
    for (const property of ['display', 'visibility', 'top', 'right', 'bottom', 'left', 'margin',
      'maxWidth', 'maxHeight', 'overflowX', 'overflowY', 'boxSizing']) {
      original[property] = root.style[property];
    }
    // Portal menus must paint above their opener, even inside a native popover.
    const promoted = root.isConnected && typeof root.showPopover === 'function' && !root.hasAttribute('popover');
    if (promoted) root.setAttribute('popover', 'manual');
    // Snapshot the opening revision. The same DOM node may later host another menu.
    const revision = root.dataset.omniMenuRevision;
    const invoke = function (method) {
      if (!dotnet) return;
      const args = revision === undefined ? [method] : ['OnDismiss', Number(revision), method === 'OnEsc'];
      dotnet.invokeMethodAsync(...args).catch(() => {});
    };
    const entry = {
      key, root, opener, owner, promoted, original,
      anchor: opener, floating: root, gap: opener ? 4 : 0, margin: 4,
      point: opener ? null : { left: x, right: x, top: y, bottom: y },
      alignEnd: !!opener && alignEnd,
      onPointerDown: null, onKeyDown: null, focusTimers: [], search: {}
    };
    positionFloatingPopover(entry, { openingMenu: true });
    const onPointerDown = function (event) {
      if (!root.contains(event.target)) entry.focusTimers.forEach(clearTimeout);
      const currentOpener = contextMenuOpener(entry);
      if (!root.contains(event.target) && (!currentOpener || !currentOpener.contains(event.target))) invoke('OnClickOutside');
    };
    const onKeyDown = function (event) {
      if (event.isComposing || event.defaultPrevented) return;
      if (event.key === 'ArrowLeft' || event.key === 'ArrowRight' || event.key === 'Escape') {
        const back = root.querySelector('[data-omni-back]');
        const forward = event.key === 'Escape' ? false :
          (event.key === 'ArrowRight') !== (getComputedStyle(root).direction === 'rtl');
        const target = forward ? event.target.closest('[role="menuitem"][aria-haspopup="menu"]') : back;
        if (target) {
          event.preventDefault();
          event.stopPropagation();
          if (!event.repeat) target.click();
          return;
        }
      }
      if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
        event.preventDefault();
        event.stopPropagation();
        contextMenuFocus(root, event.key === 'ArrowDown' ? 1 : -1);
      } else if (event.key === 'Home' || event.key === 'End') {
        event.preventDefault();
        event.stopPropagation();
        contextMenuFocus(root, event.key === 'Home' ? 'first' : 'last');
      } else if (event.key === 'Escape') {
        event.preventDefault();
        event.stopPropagation();
        if (event.repeat) return;
        if (anchored) entry.opener = contextMenuOpener({ key }) || entry.opener;
        invoke('OnEsc');
      } else if (event.key === 'Tab') {
        entry.focusTimers.forEach(clearTimeout);
        invoke('OnTab');
      } else {
        searchMenu(event, entry.search, () => Array.from(root.querySelectorAll('[role="menuitem"]')));
        return;
      }
      entry.search.prefix = '';
    };

    document.addEventListener('mousedown', onPointerDown, true);
    root.addEventListener('keydown', onKeyDown, true);
    entry.onFocus = event => {
      const target = event.target.closest('[role=menuitem]');
      if (!target || !root.contains(target)) return;
      const previous = root.querySelector('[role=menuitem][tabindex="0"]');
      if (previous && previous !== target) previous.tabIndex = -1;
      target.tabIndex = 0;
    };
    root.addEventListener('focusin', entry.onFocus);
    entry.onPointerDown = onPointerDown;
    entry.onKeyDown = onKeyDown;
    contextMenuRegistry.set(key, entry);
    if (root.querySelector('[role="menuitem"][aria-haspopup="menu"]')) {
      // Restore focus in the same DOM update, before a second key can be
      // directed at document.body during a Blazor Server round trip.
      entry.levelObserver = new MutationObserver(() => focusMenuLevel(entry, revision));
      entry.levelObserver.observe(root, { attributes: true, attributeFilter: ['data-omni-menu-level'] });
    }
    watchDetachedPanels();
    attachFloatingPopoverListeners();
    observeFloating(entry);
    const focusInitial = function () {
      // A delayed retry must not reclaim focus from a newer overlay or field.
      const current = document.activeElement;
      if (current && current !== document.body && current !== active && current !== opener) return;
      if (contextMenuRegistry.get(key) === entry
          && root.isConnected
          && !root.contains(document.activeElement)) {
        for (const item of root.querySelectorAll('[role="menuitem"]')) {
          if (!menuItemAvailable(item)) continue;
          contextMenuFocus(root, 'first', [item]);
          break;
        }
      }
    };
    focusInitial();
    if (root.contains(document.activeElement)) return;
    entry.focusTimers.push(setTimeout(focusInitial, 0));
    entry.focusTimers.push(setTimeout(focusInitial, 75));
    entry.focusTimers.push(setTimeout(focusInitial, 250));
  };

  // Registry de popovers abertos pra reposicionar em resize/scroll.
  // (subscribeViewport só dispara em mudança de breakpoint, que é
  // granular demais — popovers precisam reagir a QUALQUER resize.)
  const popoverRegistry = new Map(); // wrap element → optional size observer
  let popoverResizeFrame = null;
  // A disposed Blazor ElementReference may already resolve to null on the client.
  // Observe only while panels are registered and keep nodes moved within the document.
  let popoverRemovalObserver = null;
  function watchDetachedPanels() {
    const active = openBranches.size || popoverRegistry.size || floatingPopoverRegistry.size || contextMenuRegistry.size ||
      Array.from(outsideRegistry.values()).some(entry => entry.el);
    if (active && !popoverRemovalObserver) {
      popoverRemovalObserver = new MutationObserver(releaseDetachedPopovers);
      popoverRemovalObserver.observe(document.documentElement, { childList: true, subtree: true });
    } else if (!active && popoverRemovalObserver) {
      popoverRemovalObserver.disconnect();
      popoverRemovalObserver = null;
    }
  }

  function releaseDetachedPopovers(records) {
    if (!records.some(record => record.removedNodes.length)) return;
    for (const [key, entry] of outsideRegistry) {
      if (entry.el && !entry.el.isConnected) ns.unregisterClickOutside(key, entry.generation);
    }
    for (const [panel, entry] of floatingPopoverRegistry) {
      if (!panel.isConnected) ns.floatingPopoverClose(panel);
      else if (entry.anchor && !entry.anchor.isConnected) {
        if (entry.lost) entry.lost();
        else ns.floatingPopoverClose(panel);
      }
    }
    for (const [key, entry] of contextMenuRegistry) {
      if (entry.root.isConnected) continue;
      if (entry.opener?.isConnected && typeof WeakRef === 'function')
        detachedMenu = { key, opener: new WeakRef(entry.opener) };
      ns.contextMenuClose(key, false);
    }
    for (const menu of openBranches) {
      if (!menu.isConnected) ns.detachMenu(menu);
    }
    for (const wrap of popoverRegistry.keys()) {
      if (!wrap.isConnected) ns.popoverUnregister(wrap);
    }
  }
  let popoverListenerAttached = false;

  function popoverReflowAll() {
    popoverResizeFrame = null;
    popoverRegistry.forEach((_, wrap) => {
      if (document.body.contains(wrap)) ns.popoverAutoFlip(wrap);
    });
  }

  function popoverOnResize() {
    if (!popoverResizeFrame && popoverRegistry.size) popoverResizeFrame = requestAnimationFrame(popoverReflowAll);
  }

  ns.restorePopoverTrigger = function (wrap) {
    const panel = wrap?.querySelector(':scope > .omni-popover');
    if (!panel?.contains(document.activeElement)) return;
    const trigger = wrap.querySelector(':scope > .omni-popover-trigger');
    trigger?.querySelector('button:not(:disabled), a[href], input:not(:disabled), [tabindex]:not([tabindex="-1"])')
      ?.focus({ preventScroll: true });
  };

  ns.popoverRegister = function (wrap) {
    if (!wrap?.isConnected || popoverRegistry.has(wrap)) return;
    let observer = null;
    if (typeof ResizeObserver === 'function') {
      // Child components can finish loading without rerendering the wrapper.
      const panel = wrap.querySelector(':scope > .omni-popover');
      observer = new ResizeObserver(popoverOnResize);
      observer.observe(wrap);
      if (panel) observer.observe(panel);
    }
    popoverRegistry.set(wrap, observer);
    if (!popoverListenerAttached) {
      watchDetachedPanels();
      orientationTarget.addEventListener(orientationEvent, popoverOnResize);
      window.addEventListener('resize', popoverOnResize, { passive: true });
      window.visualViewport?.addEventListener('resize', popoverOnResize, { passive: true });
      window.visualViewport?.addEventListener('scroll', popoverOnResize, { passive: true });
      window.addEventListener('scroll', popoverOnResize, { passive: true, capture: true });
      popoverListenerAttached = true;
    }
  };

  ns.popoverUnregister = function (wrap) {
    if (!wrap) return;
    popoverRegistry.get(wrap)?.disconnect();
    popoverRegistry.delete(wrap);
    if (popoverRegistry.size === 0 && popoverListenerAttached) {
      orientationTarget.removeEventListener(orientationEvent, popoverOnResize);
      window.removeEventListener('resize', popoverOnResize);
      window.visualViewport?.removeEventListener('resize', popoverOnResize);
      window.visualViewport?.removeEventListener('scroll', popoverOnResize);
      window.removeEventListener('scroll', popoverOnResize, { capture: true });
      watchDetachedPanels();
      popoverListenerAttached = false;
      if (popoverResizeFrame) { cancelAnimationFrame(popoverResizeFrame); popoverResizeFrame = null; }
    }
  };

  // Only the intersection of the viewport and all clipping ancestors is visible.
  function popoverClippingRect(el) {
    const view = window.visualViewport;
    const left = view?.offsetLeft ?? 0;
    const top = view?.offsetTop ?? 0;
    const bounds = { left, top,
      right: left + Math.min(document.documentElement.clientWidth, view?.width ?? Infinity),
      bottom: top + Math.min(document.documentElement.clientHeight, view?.height ?? Infinity) };
    for (let p = el.parentElement; p && p !== document.body; p = p.parentElement) {
      const style = getComputedStyle(p);
      if (style.overflowX === 'visible' && style.overflowY === 'visible') continue;
      const rect = p.getBoundingClientRect();
      const zoom = effectiveZoom(p);
      if (style.overflowX !== 'visible') {
        const left = rect.left + p.clientLeft * zoom;
        bounds.left = Math.max(bounds.left, left);
        bounds.right = Math.min(bounds.right, left + p.clientWidth * zoom);
      }
      if (style.overflowY !== 'visible') {
        const top = rect.top + p.clientTop * zoom;
        bounds.top = Math.max(bounds.top, top);
        bounds.bottom = Math.min(bounds.bottom, top + p.clientHeight * zoom);
      }
    }
    return bounds;
  }

  // Auto-flip + clamp para popovers já abertos. Estratégia (inspirada
  // em MudBlazor + Radzen, mas via toggle de classes — sem teleport):
  //   1. Mede o popover na posição/alinhamento pedidos pelo dev.
  //   2. Se transborda horizontalmente, inverte align-end (right↔left).
  //   3. Se transborda verticalmente, swap bottom↔top (ou left↔right).
  //   4. Re-mede. Se AINDA transborda (popover maior que viewport ou
  //      trigger encostado em 2 bordas), faz translate final como
  //      rede de segurança.
  //
  // Os limites NÃO são a viewport — são o 1º ancestral com
  // overflow!=visible (sub-sidebars, drawers). Isso evita popover ser
  // escondido por outros elementos da página.
  //
  // Chamado de OmniPopover.OnAfterRenderAsync após o popover entrar
  // no DOM. Idempotente: a primeira chamada cacheia a intenção
  // original em data-* attrs, chamadas seguintes restauram antes de
  // re-decidir (essencial para reposicionar em resize).
  ns.popoverAutoFlip = function (wrap) {
    if (!wrap) return;
    const pop = wrap.querySelector(':scope > .omni-popover');
    if (!pop) return;

    // Reset transform de chamada anterior (se houve)
    // Sticky table cells can intercept pointer events across stacking contexts in WebKit.
    // Keep the panel under its trigger in the DOM and reuse this registry for resize and scroll.
    if (wrap.parentElement?.dataset.omniTopLayer && typeof pop.showPopover === 'function') {
      if (!pop.hasAttribute('popover')) pop.setAttribute('popover', 'manual');
      pop.style.position = 'fixed';
      pop.style.transform = 'none';
      if (!floatingPopoverIsOpen(pop)) pop.showPopover();
      if (wrap.parentElement.dataset.omniTopLayer === 'choices') {
        if (window.matchMedia('(max-width: 600px)').matches) {
          const view = window.visualViewport;
          const zoom = effectiveZoom(pop);
          const width = (view?.width ?? document.documentElement.clientWidth) / zoom;
          const height = view?.height ?? window.innerHeight;
          if (!pop.hasAttribute('data-sheet-width')) pop.dataset.sheetWidth = pop.style.width;
          Object.assign(pop.style, {
            inset: 'auto', margin: '0', overflow: 'auto',
            left: (view?.offsetLeft ?? 0) / zoom + 'px',
            bottom: Math.max(0, window.innerHeight - height - (view?.offsetTop ?? 0)) / zoom + 'px',
            maxHeight: Math.floor(height * 0.9) / zoom + 'px',
            width: width + 'px', maxWidth: width + 'px'
          });
          return;
        }
        if (pop.hasAttribute('data-sheet-width')) {
          pop.style.width = pop.dataset.sheetWidth;
          delete pop.dataset.sheetWidth;
        }
      }
      positionFloatingPopover({ anchor: wrap, floating: pop, gap: 4 });
      pop.dataset.tvsPosInit = 'floating';
      return;
    }

    pop.style.transform = '';

    // Cacheia a intenção do dev na 1ª chamada
    if (pop.dataset.tvsAlignEndInit === undefined) {
      pop.dataset.tvsAlignEndInit = pop.classList.contains('omni-popover-align-end') ? 'true' : 'false';
    }
    if (!pop.dataset.tvsPosInit) {
      pop.dataset.tvsPosInit = pop.classList.contains('omni-popover-top') ? 'top'
        : pop.classList.contains('omni-popover-left') ? 'left'
        : pop.classList.contains('omni-popover-right') ? 'right'
        : 'bottom';
    }
    const initialAlignEnd = pop.dataset.tvsAlignEndInit === 'true';
    const initialPos = pop.dataset.tvsPosInit;

    // Restaura intenção pra medir do baseline correto
    pop.classList.toggle('omni-popover-align-end', initialAlignEnd);
    ['omni-popover-bottom','omni-popover-top','omni-popover-left','omni-popover-right']
      .forEach(c => pop.classList.remove(c));
    pop.classList.add('omni-popover-' + initialPos);

    const PAD = 8;
    const bounds = popoverClippingRect(pop);
    // Measure without the previous constraint so a resized panel can grow again.
    pop.style.minWidth = pop.style.maxWidth = pop.style.maxHeight = pop.style.overflow = '';
    const zoom = effectiveZoom(pop);
    const width = Math.max(0, bounds.right - bounds.left - PAD * 2) / zoom;
    const height = Math.max(0, bounds.bottom - bounds.top - PAD * 2) / zoom;
    if (pop.offsetWidth > width) {
      pop.style.minWidth = '0';
      pop.style.maxWidth = width + 'px';
      pop.style.overflow = 'auto';
    }
    if (pop.offsetHeight > height) {
      pop.style.maxHeight = height + 'px';
      pop.style.overflow = 'auto';
    }

    // ── Horizontal flip (bottom/top → flip align-end) ──────────────
    if (initialPos === 'bottom' || initialPos === 'top') {
      const rect = pop.getBoundingClientRect();
      if (initialAlignEnd && rect.left < bounds.left + PAD) {
        pop.classList.remove('omni-popover-align-end');
      } else if (!initialAlignEnd && rect.right > bounds.right - PAD) {
        pop.classList.add('omni-popover-align-end');
      }
    } else {
      // left/right positions → align-end controla vertical
      const rect = pop.getBoundingClientRect();
      if (initialAlignEnd && rect.top < bounds.top + PAD) {
        pop.classList.remove('omni-popover-align-end');
      } else if (!initialAlignEnd && rect.bottom > bounds.bottom - PAD) {
        pop.classList.add('omni-popover-align-end');
      }
    }

    // ── Vertical flip (bottom↔top, left↔right) ────────────────────
    let rect = pop.getBoundingClientRect();
    if (initialPos === 'bottom' && rect.bottom > bounds.bottom - PAD) {
      pop.classList.remove('omni-popover-bottom');
      pop.classList.add('omni-popover-top');
    } else if (initialPos === 'top' && rect.top < bounds.top + PAD) {
      pop.classList.remove('omni-popover-top');
      pop.classList.add('omni-popover-bottom');
    } else if (initialPos === 'right' && rect.right > bounds.right - PAD) {
      pop.classList.remove('omni-popover-right');
      pop.classList.add('omni-popover-left');
    } else if (initialPos === 'left' && rect.left < bounds.left + PAD) {
      pop.classList.remove('omni-popover-left');
      pop.classList.add('omni-popover-right');
    }

    // If both preferred sides overflow, clamping can cover the trigger.
    // Try the other axis first, retaining the original intent for the next reflow.
    const vertical = initialPos === 'bottom' || initialPos === 'top';
    const fitsAxis = (r, y) => y
      ? r.top >= bounds.top + PAD && r.bottom <= bounds.bottom - PAD
      : r.left >= bounds.left + PAD && r.right <= bounds.right - PAD;
    if (!fitsAxis(pop.getBoundingClientRect(), vertical)) {
      const previous = pop.className;
      const sides = vertical ? ['right', 'left'] : ['bottom', 'top'];
      pop.classList.remove('omni-popover-bottom', 'omni-popover-top', 'omni-popover-left', 'omni-popover-right');
      pop.classList.toggle('omni-popover-align-end', initialAlignEnd);
      if (!sides.some(side => {
        const name = 'omni-popover-' + side;
        pop.classList.add(name);
        if (fitsAxis(pop.getBoundingClientRect(), !vertical)) return true;
        pop.classList.remove(name);
        return false;
      })) pop.className = previous;
    }

    // ── Clamp final via translate (rede de segurança) ──────────────
    rect = pop.getBoundingClientRect();
    let tx = 0, ty = 0;
    if (rect.left < bounds.left + PAD) tx = (bounds.left + PAD) - rect.left;
    else if (rect.right > bounds.right - PAD) tx = (bounds.right - PAD) - rect.right;
    if (rect.top < bounds.top + PAD) ty = (bounds.top + PAD) - rect.top;
    else if (rect.bottom > bounds.bottom - PAD) ty = (bounds.bottom - PAD) - rect.bottom;
    if (tx || ty) pop.style.transform = `translate(${tx / zoom}px, ${ty / zoom}px)`;
  };

  // ——— OmniTour — spotlight (recorte via box-shadow) + posicao do coachmark ———
  // Mede o alvo, escreve as CSS vars do recorte (--omni-tour-x/y/w/h) no .omni-tour-cutout,
  // e posiciona o .omni-tour-coachmark (position:fixed) no lado pedido (ou o de maior folga),
  // com clamp a viewport. `scroll`=true traz o alvo a tela antes de medir. tourRegister liga
  // listeners debounced de resize/scroll que re-medem (sem re-scrollar) seguindo o alvo.
  let _tourArgs = null;
  let _tourTimer = null;
  let _tourListening = false;

  function _tourReflow() { if (_tourArgs) ns.tourPosition(_tourArgs[0], _tourArgs[1], _tourArgs[2], false); }
  function _tourOnScrollResize() {
    if (_tourTimer) clearTimeout(_tourTimer);
    _tourTimer = setTimeout(_tourReflow, 40);
  }

  ns.tourPosition = function (target, position, pad, scroll) {
    const coach = document.querySelector('.omni-tour-coachmark');
    const cutout = document.querySelector('.omni-tour-cutout');
    const el = typeof target === 'string' ? (target ? document.querySelector(target) : null) : target;
    _tourArgs = [target, position, pad];
    pad = (pad == null) ? 6 : pad;
    const vw = window.innerWidth, vh = window.innerHeight, M = 8, GAP = 12;

    if (!el) {
      // Sem alvo: escurece tudo (recorte 0 no centro) e centraliza o coachmark.
      if (cutout) {
        cutout.style.setProperty('--omni-tour-x', (vw / 2) + 'px');
        cutout.style.setProperty('--omni-tour-y', (vh / 2) + 'px');
        cutout.style.setProperty('--omni-tour-w', '0px');
        cutout.style.setProperty('--omni-tour-h', '0px');
      }
      if (coach) {
        const cr = coach.getBoundingClientRect();
        coach.style.left = Math.max(M, vw / 2 - cr.width / 2) + 'px';
        coach.style.top = Math.max(M, vh / 2 - cr.height / 2) + 'px';
        coach.style.visibility = 'visible';
        coach.setAttribute('data-omni-tour-side', 'center');
      }
      return 'center';
    }

    if (scroll) { try { el.scrollIntoView({ block: 'center', inline: 'nearest' }); } catch (e) { /* ignore */ } }
    const r = el.getBoundingClientRect();

    if (cutout) {
      cutout.style.setProperty('--omni-tour-x', (r.left - pad) + 'px');
      cutout.style.setProperty('--omni-tour-y', (r.top - pad) + 'px');
      cutout.style.setProperty('--omni-tour-w', (r.width + pad * 2) + 'px');
      cutout.style.setProperty('--omni-tour-h', (r.height + pad * 2) + 'px');
    }

    if (!coach) return 'bottom';
    const cr = coach.getBoundingClientRect();

    let side = position || 'auto';
    if (side === 'auto') {
      const room = { top: r.top, bottom: vh - r.bottom, left: r.left, right: vw - r.right };
      side = Object.keys(room).reduce((a, b) => (room[a] >= room[b] ? a : b));
    }

    let left, top;
    if (side === 'bottom') { top = r.bottom + GAP; left = r.left + r.width / 2 - cr.width / 2; }
    else if (side === 'top') { top = r.top - GAP - cr.height; left = r.left + r.width / 2 - cr.width / 2; }
    else if (side === 'right') { left = r.right + GAP; top = r.top + r.height / 2 - cr.height / 2; }
    else { left = r.left - GAP - cr.width; top = r.top + r.height / 2 - cr.height / 2; }

    left = Math.max(M, Math.min(left, vw - cr.width - M));
    top = Math.max(M, Math.min(top, vh - cr.height - M));
    coach.style.left = left + 'px';
    coach.style.top = top + 'px';
    coach.style.visibility = 'visible';
    coach.setAttribute('data-omni-tour-side', side);
    return side;
  };

  ns.tourRegister = function () {
    if (_tourListening) return;
    window.addEventListener('resize', _tourOnScrollResize, { passive: true });
    window.addEventListener('scroll', _tourOnScrollResize, { passive: true, capture: true });
    _tourListening = true;
  };
  ns.tourUnregister = function () {
    if (!_tourListening) return;
    window.removeEventListener('resize', _tourOnScrollResize);
    window.removeEventListener('scroll', _tourOnScrollResize, { capture: true });
    _tourListening = false;
    _tourArgs = null;
    if (_tourTimer) { clearTimeout(_tourTimer); _tourTimer = null; }
  };

  // ——— Focus trap + Escape handler ————————————————————————————————————
  // Used by overlay components (OmniDrawer Temporary/Responsive-mobile, modals).
  // setupOverlay returns a token (id) you must pass back to teardownOverlay
  // when the overlay closes. Stack: multiple overlays compose — the innermost
  // owns focus, all parents have their focus state preserved for restoration.
  // Rendering aria-modal can move accessibility focus before setupOverlay runs.
  const pendingFocus = new Map();
  let focusObservers = 0;
  let activatingControl = null;
  let activationTimer;
  function forgetActivation() {
    activatingControl = null;
    clearTimeout(activationTimer);
  }
  function rememberActivation(event) {
    forgetActivation();
    activatingControl = event.composedPath().find(node => node instanceof HTMLElement &&
      node.matches('button, a[href], input, select, textarea, [tabindex], [role="button"]'));
    // On Server, focus capture arrives after the SignalR round trip. Keep the
    // opener across that turn, but never reuse it for the next user gesture.
    activationTimer = setTimeout(forgetActivation, 2000);
  }
  ns.observeDialogActivation = function () {
    if (++focusObservers === 1) {
      document.addEventListener('click', rememberActivation, true);
      document.addEventListener('pointerdown', forgetActivation, true);
      document.addEventListener('keydown', forgetActivation, true);
    }
    return true;
  };
  ns.unobserveDialogActivation = function () {
    if (focusObservers > 0 && --focusObservers === 0) {
      document.removeEventListener('click', rememberActivation, true);
      document.removeEventListener('pointerdown', forgetActivation, true);
      document.removeEventListener('keydown', forgetActivation, true);
      forgetActivation();
    }
    return true;
  };
  ns.captureOverlayFocus = function (id, opener) {
    if (!pendingFocus.has(id)) {
      // The initial click can precede installation of the capture listener.
      const origin = activatingControl?.isConnected ? activatingControl : opener;
      pendingFocus.set(id, origin?.isConnected ? origin : document.activeElement);
      forgetActivation();
    }
    return true;
  };
  ns.forgetOverlayFocus = id => pendingFocus.delete(id);

  const overlayStack = new Map(); // id -> { el, prevFocus, keyHandler, focusHandler, onEsc }

  function availableForFocus(node) {
    return !node.matches(':disabled, [disabled]') && !node.closest('[inert]') &&
      node.getClientRects().length > 0 && getComputedStyle(node).visibility === 'visible';
  }

  function focusableWithin(el) {
    if (!el) return [];
    const sel = 'a[href], area[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), ' +
                'select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"]), ' +
                'audio[controls], video[controls], iframe, object, embed, [contenteditable]:not([contenteditable="false"])';
    return Array.from(el.querySelectorAll(sel))
      .filter(n => (!n.hasAttribute('tabindex') || n.tabIndex >= 0) && availableForFocus(n));
  }

  // Picks the best initial focus target inside the overlay. Priority:
  //   1. Element with .omni-autofocus class (consumer's explicit pick)
  //   2. First text input / textarea / select that is not disabled/readonly
  //   3. Element with [data-omni-default] (typically the OK button)
  //   4. First focusable of any kind
  //   5. The overlay itself (so focus is contained even with no controls)
  function availableAction(el, selector) {
    for (const item of el.querySelectorAll(selector)) {
      if (item.getAttribute('aria-disabled') !== 'true' && availableForFocus(item)) return item;
    }
    return null;
  }

  function preferredAutofocus(el) {
    const explicit = availableAction(el, '.omni-autofocus');
    if (explicit) return explicit;
    for (const input of el.querySelectorAll('input, textarea, select')) {
      if (!input.readOnly && input.type !== 'hidden' && input.tabIndex >= 0 && availableForFocus(input)) return input;
    }
    const def = availableAction(el, '[data-omni-default]');
    if (def && def.tabIndex >= 0) return def;
    const items = focusableWithin(el);
    return items[0] || el;
  }

  function bindDialogWindow(el, signal) {
    const head = el.querySelector(':scope > .omni-dialog-head');
    const move = head?.querySelector(':scope > [data-dialog-move]');
    const maximize = head?.querySelector(':scope > [data-dialog-maximize]');
    const resize = el.querySelector(':scope > [data-dialog-resize]');
    if (!move && !maximize && !resize) return null;

    const wrap = el.parentElement;
    let gesture = null;
    let dragFrame = 0;
    let maximized = false;
    let bounds = null;
    const clamp = (value, min, max) => Math.min(max, Math.max(min, value));

    function measure() {
      const zoom = effectiveZoom(el);
      const box = el.getBoundingClientRect();
      const area = wrap.getBoundingClientRect();
      return {
        x: (box.left - area.left) / zoom, y: (box.top - area.top) / zoom,
        width: box.width / zoom, height: box.height / zoom, zoom
      };
    }

    function apply(box) {
      const maxWidth = Math.max(0, wrap.clientWidth - 16);
      const maxHeight = Math.max(0, wrap.clientHeight - 16);
      const width = clamp(box.width, 240, maxWidth);
      const height = clamp(box.height, 120, maxHeight);
      const x = clamp(box.x, 8, maxWidth + 8 - width);
      const y = clamp(box.y, 8, maxHeight + 8 - height);
      bounds = { x, y, width, height };
      el.setAttribute('data-window-bounds', '');
      for (const [name, value] of Object.entries(bounds))
        el.style.setProperty('--omni-dialog-' + name, value + 'px');
    }

    function adjust(start, sizing, dx, dy) {
      if (sizing) {
        apply({ ...start, width: Math.min(start.width + dx, wrap.clientWidth - start.x - 8),
          height: Math.min(start.height + dy, wrap.clientHeight - start.y - 8) });
      } else {
        apply({ ...start, x: start.x + dx, y: start.y + dy });
      }
    }

    function begin(event) {
      if (maximized || gesture || !event.isPrimary || event.button !== 0) return;
      const sizing = resize?.contains(event.target);
      if (!sizing && (!move || !head.contains(event.target) ||
          (!move.contains(event.target) && event.target.closest('button,a,input,select,textarea,[contenteditable]')))) return;
      const handle = sizing ? resize : head;
      handle.setPointerCapture(event.pointerId);
      gesture = { id: event.pointerId, start: measure(), sizing, x: event.clientX, y: event.clientY };
    }

    function flushDrag() {
      dragFrame = 0;
      if (!gesture || !el.isConnected) return;
      const { start, sizing, dx, dy } = gesture;
      adjust(start, sizing, dx, dy);
    }

    function drag(event) {
      if (gesture?.id !== event.pointerId) return;
      gesture.dx = (event.clientX - gesture.x) / gesture.start.zoom;
      gesture.dy = (event.clientY - gesture.y) / gesture.start.zoom;
      if (!dragFrame) dragFrame = requestAnimationFrame(flushDrag);
    }

    function end(event) {
      if (event && gesture?.id !== event.pointerId) return;
      if (dragFrame) {
        cancelAnimationFrame(dragFrame);
        if (event?.type === 'pointerup') flushDrag();
        dragFrame = 0;
      }
      gesture = null;
    }

    function key(event) {
      if (maximized || event.isComposing || event.altKey || event.ctrlKey || event.metaKey) return;
      const step = event.shiftKey ? 1 : 12;
      const dx = event.key === 'ArrowLeft' ? -step : event.key === 'ArrowRight' ? step : 0;
      const dy = event.key === 'ArrowUp' ? -step : event.key === 'ArrowDown' ? step : 0;
      if (!dx && !dy) return;
      event.preventDefault();
      event.stopPropagation();
      adjust(measure(), event.currentTarget === resize, dx, dy);
    }

    move?.addEventListener('keydown', key, { signal });
    resize?.addEventListener('keydown', key, { signal });
    el.addEventListener('pointerdown', begin, { signal });
    el.addEventListener('pointermove', drag, { signal });
    signal.addEventListener('abort', () => end(), { once: true });
    el.addEventListener('pointerup', end, { signal });
    el.addEventListener('lostpointercapture', end, { signal });
    el.addEventListener('pointercancel', end, { signal });
    maximize?.addEventListener('click', () => {
      end();
      maximized = !maximized;
      maximize.setAttribute('aria-pressed', String(maximized));
      el.toggleAttribute('data-window-maximized', maximized);
      if (move) move.disabled = maximized;
      if (resize) resize.disabled = maximized;
      if (!maximized && bounds) apply(bounds);
    }, { signal });
    return () => { if (bounds && !maximized) apply(bounds); };
  }

  const dialogUpdates = new Set();
  let dialogFrame = 0;

  function scheduleDialogs() {
    if (dialogFrame || !dialogUpdates.size) return;
    dialogFrame = requestAnimationFrame(() => {
      dialogFrame = 0;
      for (const update of dialogUpdates) update();
    });
  }

  function watchDialogViewport(el) {
    const wrap = el.parentElement;
    if (!wrap?.matches('.omni-dialog-wrap, .omni-side-dialog-wrap')) return null;
    const controller = new AbortController();
    const signal = controller.signal;
    const reposition = bindDialogWindow(el, signal);
    const viewport = window.visualViewport;
    let constrained = false;

    function clearConstraints() {
      if (!constrained) return;
      for (const name of ['left', 'top', 'width', 'height']) wrap.style.removeProperty(name);
      constrained = false;
    }

    function update() {
      if (!wrap.isConnected) return;
      // The fixed wrapper already fills the layout viewport. Only override
      // CSS when a keyboard or pinch zoom restricts the visible rectangle.
      const root = document.documentElement;
      const clipped = viewport && (viewport.offsetLeft || viewport.offsetTop ||
        viewport.width < root.clientWidth - 0.5 || viewport.height < root.clientHeight - 0.5);
      if (clipped) {
        const zoom = effectiveZoom(wrap);
        constrained = true;
        Object.assign(wrap.style, {
          left: viewport.offsetLeft / zoom + 'px',
          top: viewport.offsetTop / zoom + 'px',
          width: Math.min(root.clientWidth, viewport.width) / zoom + 'px',
          height: Math.min(root.clientHeight, viewport.height) / zoom + 'px'
        });
      } else clearConstraints();
      reposition?.();
      const active = document.activeElement;
      if (el.contains(active) && active !== el) {
        const body = active.closest('.omni-dialog-body');
        if (!body) return;
        const zoom = effectiveZoom(wrap);
        const rect = active.getBoundingClientRect();
        const visible = body.getBoundingClientRect();
        if (rect.bottom > visible.bottom) body.scrollTop += (rect.bottom - visible.bottom) / zoom;
        else if (rect.top < visible.top) body.scrollTop -= (visible.top - rect.top) / zoom;
      }
    }

    update();
    if (!dialogUpdates.size) {
      window.addEventListener('resize', scheduleDialogs);
      viewport?.addEventListener('resize', scheduleDialogs);
      viewport?.addEventListener('scroll', scheduleDialogs);
    }
    dialogUpdates.add(update);
    return () => {
      controller.abort();
      dialogUpdates.delete(update);
      if (!dialogUpdates.size) {
        window.removeEventListener('resize', scheduleDialogs);
        viewport?.removeEventListener('resize', scheduleDialogs);
        viewport?.removeEventListener('scroll', scheduleDialogs);
        if (dialogFrame) cancelAnimationFrame(dialogFrame);
        dialogFrame = 0;
      }
      clearConstraints();
    };
  }

  /// Setup an overlay with focus trap + Esc handler + smart autofocus.
  ///
  /// id      — unique token (caller-generated; component's stable Id is fine)
  /// elSel   — selector of the overlay element (drawer aside, dialog, etc.)
  /// onEsc   — optional { dotnet, method } to invoke when Esc is pressed AND
  ///           no [data-omni-cancel] button is present inside the overlay.
  ///
  /// MARKUP CONVENTIONS the overlay respects (all opt-in, all backward-compat):
  ///   • <input class="omni-autofocus" /> — element to receive initial focus
  ///   • <button data-omni-default> — Enter (outside textarea/select) clicks it
  ///   • <button data-omni-cancel>  — Esc clicks it (preferred over onEsc handler)
  ns.setupOverlay = function (id, elSel, onEsc) {
    if (!id || !elSel) return false;
    const el = (typeof elSel === 'string') ? document.querySelector(elSel) : elSel;
    if (!el) return false;
    // Already set up? tear down first (defensive).
    if (overlayStack.has(id)) ns.teardownOverlay(id);

    const prevFocus = pendingFocus.get(id) ?? document.activeElement;
    pendingFocus.delete(id);

    // A standard sheet shares the page with its opener and must not trap focus.
    const standardSheet = () => el.matches('[data-omni-sheet][aria-modal="false"]');
    // Publish the new owner before focusin fires synchronously. Otherwise the
    // previous modal immediately pulls focus back to itself.
    const releaseViewport = watchDialogViewport(el);
    overlayStack.set(id, { el, prevFocus: standardSheet() ? null : prevFocus, keyHandler, focusHandler, releaseViewport });
    // With server interop the user can already be editing a later field.
    // Do not redirect that input or replace an existing selection.
    const active = document.activeElement;
    const editing = active && el.contains(active) && active.matches('input, textarea, select, [contenteditable]') &&
      availableForFocus(active);
    const initial = standardSheet() || editing ? null : preferredAutofocus(el);
    try { initial?.focus({ preventScroll: true }); } catch {}
    // If we focused an <input>, position caret at end (better UX than select-all).
    try {
      if (initial && (initial.tagName === 'INPUT' || initial.tagName === 'TEXTAREA') && typeof initial.value === 'string') {
        const len = initial.value.length;
        initial.setSelectionRange(len, len);
      }
    } catch { /* readonly select range types throw */ }

    function trapKey(e) {
      if (e.key !== 'Tab') return;
      const items = focusableWithin(el);
      if (items.length === 0) { e.preventDefault(); return; }
      const first = items[0];
      const last  = items[items.length - 1];
      if (e.shiftKey) {
        if (document.activeElement === first || !el.contains(document.activeElement)) {
          e.preventDefault();
          last.focus();
        }
      } else {
        if (document.activeElement === last) {
          e.preventDefault();
          first.focus();
        }
      }
    }

    // Enter inside the overlay → click [data-omni-default] button.
    // Skipped inside <textarea> (newline) or <select> (browser dropdown nav).
    // Skipped if the focused element is itself a <button> (browser will click it
    // natively — we don't want to fire twice and clobber custom buttons).
    function enterKey(e) {
      if (e.key !== 'Enter' && e.keyCode !== 13) return;
      if (calendarOwnsKey(e)) return;
      const target = e.target;
      const tag = target && target.tagName;
      if (tag === 'TEXTAREA' || tag === 'SELECT' || tag === 'BUTTON') return;
      // contenteditable is also user-typing context.
      if (target && target.isContentEditable) return;
      // Skip when modifier keys are held (Ctrl+Enter, Shift+Enter etc. have
      // their own conventions — e.g. Ctrl+Enter to submit form).
      if (e.altKey || e.ctrlKey || e.metaKey) return;
      // Bow out if there's a [data-omni-enter-as-tab] ancestor between the
      // target and the overlay — the global handler at the bottom of this
      // file will advance focus instead. Without this, capture-phase
      // stopPropagation() would block the global Enter-as-Tab handler.
      if (target && target.closest &&
          target.closest('[data-omni-enter-as-tab]:not([data-omni-enter-as-tab="false"])')) return;
      // A combobox with an active descendant owns Enter: its component handler accepts
      // that option. Prevent the browser's native action, but keep propagation intact so
      // Blazor still receives the keydown. Without this, a fast local/WASM render can
      // close the overlay and restore focus before the keydown default runs; the browser
      // then activates the newly-focused opener and immediately reopens the overlay.
      if (target && target.matches &&
          target.matches('[role="combobox"][aria-activedescendant]')) {
        e.preventDefault();
        return;
      }
      const btn = availableAction(el, '[data-omni-default]');
      if (!btn) return;
      e.preventDefault();
      e.stopPropagation();
      if (!e.repeat) {
        try { btn.click(); } catch {}
      }
    }

    // Esc → prefer clicking [data-omni-cancel] if present (richer semantic
    // than just "close"); otherwise invoke the onEsc callback. Without either,
    // Esc bubbles up so other listeners can handle it.
    function escKey(e) {
      if (e.key !== 'Escape' && e.key !== 'Esc') return;
      if (onEsc === false || optionOwnsEscape(e) || calendarOwnsKey(e)) return;
      // A held Escape must not dismiss the parent after its child closes.
      if (e.repeat) {
        e.preventDefault();
        return;
      }
      const cancelBtn = availableAction(el, '[data-omni-cancel]');
      if (cancelBtn) {
        e.preventDefault();
        e.stopPropagation();
        try { cancelBtn.click(); } catch {}
        return;
      }
      if (!onEsc || !onEsc.dotnet) return;
      e.preventDefault();
      e.stopPropagation();
      try {
        const args = onEsc.includeId ? [id] : [];
        onEsc.dotnet.invokeMethodAsync(onEsc.method || 'OnEscape', ...args)
          .catch(() => { /* circuit gone */ });
      }
      catch { /* circuit gone */ }
    }

    // Stack-aware: quando há múltiplos overlays empilhados (ex.: Dialog em cima
    // de Drawer, confirm em cima de Dialog), TODOS receberiam o keydown na ordem
    // que foram registrados no document — e cada um chamaria seu OnEscape, fechando
    // tudo de uma vez. Solução: só o TOPMOST processa keys. overlayStack é Map e
    // mantém ordem de inserção — último adicionado é o topo. Quando o topmost
    // fecha (teardownOverlay remove), o próximo Esc é processado pelo que ficou.
    function isTopmost() {
      const keys = Array.from(overlayStack.keys());
      return keys.length > 0 && keys[keys.length - 1] === id;
    }

    // Combine into one keydown handler on document.
    function keyHandler(e) {
      if (e.isComposing || !isTopmost() || e.defaultPrevented) return;
      if (el.contains(menuAt(e.target)?.owner ?? null)) return;
      if (standardSheet()) {
        if (el.contains(e.target)) escKey(e);
        return;
      }
      trapKey(e); enterKey(e); escKey(e);
    }
    document.addEventListener('keydown', keyHandler, true);

    // If focus tries to escape (e.g. via programmatic focus elsewhere),
    // pull it back into the overlay. Topmost-only — overlays underneath
    // ficam "frozen" focus-wise, focus trap é exclusivo do topo.
    function focusHandler(e) {
      if (!isTopmost() || standardSheet()) return;
      if (!el.contains(e.target) && !el.contains(menuAt(e.target)?.owner ?? null)) {
        const items = focusableWithin(el);
        const target = items[0] || el;
        try { target.focus({ preventScroll: true }); } catch {}
      }
    }
    document.addEventListener('focusin', focusHandler, true);

    return true;
  };

  /// Teardown the overlay set up via setupOverlay. Restores focus to the
  /// element that had it before the overlay opened (typically the hamburger).
  ns.teardownOverlay = function (id) {
    const ctx = overlayStack.get(id);
    if (!ctx) return false;
    const wasTop = Array.from(overlayStack.keys()).at(-1) === id;
    overlayStack.delete(id);
    ctx.releaseViewport?.();
    // A parent may close before its child, including during navigation.
    for (const remaining of overlayStack.values()) {
      if (remaining.prevFocus && ctx.el.contains(remaining.prevFocus)) remaining.prevFocus = ctx.prevFocus;
    }
    document.removeEventListener('keydown', ctx.keyHandler, true);
    document.removeEventListener('focusin', ctx.focusHandler, true);
    if (wasTop && ctx.prevFocus) {
      const parent = Array.from(overlayStack.values()).at(-1)?.el;
      if (ctx.prevFocus.isConnected && availableForFocus(ctx.prevFocus)) {
        try { ctx.prevFocus.focus({ preventScroll: true }); } catch {}
      }
      // An edit may have disabled or removed the opener while the child was open.
      // A non-modal sheet must still allow focus to remain on the page.
      if (parent?.isConnected && !parent.matches('[data-omni-sheet][aria-modal="false"]') &&
          !parent.contains(document.activeElement)) {
        preferredAutofocus(parent).focus({ preventScroll: true });
      }
    }
    return true;
  };


  // ——— Enter-as-Tab convention ————————————————————————————————————————————
  // Global keydown listener (attached once at script load). Looks for the
  // marker `[data-omni-enter-as-tab="true"]` on the focused element or any
  // ancestor; when present, Enter acts like Tab (advances focus to the next
  // focusable element inside the marker's container). On the LAST field,
  // if there's a `[data-omni-default]` button, it gets clicked (submit on
  // last-field Enter — classic ERP/PDV pattern).
  //
  // Skipped automatically:
  //   • Shift/Ctrl/Meta/Alt + Enter (modifier preserves Enter's other roles)
  //   • Inside <textarea>          (Enter inserts a newline)
  //   • Inside contenteditable     (Enter inserts a line break)
  //   • On buttons/links/options   (Enter triggers click/select)
  //
  // Usage (consumer markup):
  //   <div data-omni-enter-as-tab="true">  <!-- container: form / dialog / etc. -->
  //     <input ... />                      <!-- Enter → next field -->
  //     <input ... />                      <!-- Enter → next field -->
  //     <button data-omni-default>Save</button> <!-- Enter on last field → click -->
  //   </div>
  //
  // Works EVERYWHERE — inside dialogs, drawers, and regular page forms.
  // Coexists with [data-omni-default] on overlay Enter handler: the marker
  // takes priority (advances), and only on the last field does default fire.
  document.addEventListener('keydown', function (e) {
    if (e.isComposing || e.key !== 'Enter') return;
    if (e.shiftKey || e.ctrlKey || e.metaKey || e.altKey) return;

    const target = e.target;
    if (!target || target.nodeType !== 1) return;
    const tag = target.tagName;

    // Don't intercept where Enter has a stronger native meaning
    if (tag === 'TEXTAREA') return;
    if (tag === 'BUTTON' || tag === 'A') return;
    if (target.isContentEditable) return;
    // <select> with a popup open should still receive Enter for selection.
    // (We only intercept inputs and similar form fields.)

    // Walk up looking for the marker
    const container = target.closest('[data-omni-enter-as-tab]');
    if (!container) return;
    const val = container.getAttribute('data-omni-enter-as-tab');
    if (val === 'false') return;

    const focusables = focusableWithin(container);
    const idx = focusables.indexOf(target);
    if (idx === -1) return;

    e.preventDefault();

    // Walk forward through the focusables looking for what should happen on
    // Enter. Rules (in order):
    //   • Skip [data-omni-cancel] buttons — they're for Esc/click, NOT for
    //     the Enter chain (otherwise Enter on the last input would land on
    //     "Cancel" which sits before the default in DOM order).
    //   • If we hit [data-omni-default] → click it (submit / "Enter on last
    //     field submits").
    //   • Otherwise → focus the next regular field.
    for (let i = idx + 1; i < focusables.length; i++) {
      const cand = focusables[i];
      if (!cand) continue;
      if (cand.matches && cand.matches('[data-omni-cancel]')) continue;
      if (cand.matches && cand.matches('[data-omni-default]:not([disabled])')) {
        cand.click();
        return;
      }
      if (typeof cand.focus === 'function') {
        cand.focus();
        if (cand.tagName === 'INPUT' && typeof cand.select === 'function') {
          try { cand.select(); } catch { /* not all input types support select */ }
        }
        return;
      }
    }

    // No next non-cancel focusable. Fallback: click [data-omni-default]
    // anywhere in the container if present (covers cases where the default
    // is outside the normal tab order).
    const def = container.querySelector('[data-omni-default]:not([disabled])');
    if (def) def.click();
  });

  // ——— Focus-trap convention ——————————————————————————————————————————————
  // Global keydown listener — when Tab/Shift+Tab is pressed and the focused
  // element has an ancestor with [data-omni-focus-trap="true"], the cycle is
  // contained inside that container (Tab on last → first, Shift+Tab on first
  // → last). Same Tab/cycling behavior dialogs get via `setupOverlay`, now
  // available declaratively for inline forms / page sections.
  //
  // Coexists with the dialog overlay trap: when a dialog is open the overlay's
  // own trap is more restrictive (it cycles inside the dialog regardless of
  // this marker). Outside overlays, this marker takes over.
  //
  // Usage:
  //   <div data-omni-focus-trap="true">
  //     <input ... />            <!-- Shift+Tab here cycles to last -->
  //     <input ... />
  //     <button>OK</button>      <!-- Tab here cycles back to first -->
  //   </div>
  //
  // Coexists with [data-omni-enter-as-tab]: the same container can have both,
  // giving "Enter advances field + Tab cycles in" — a classic PDV experience.
  document.addEventListener('keydown', function (e) {
    if (e.key !== 'Tab') return;

    const target = e.target;
    if (!target || target.nodeType !== 1) return;

    // Skip if dialog/drawer overlay trap is already handling this — its
    // capture-phase handler runs first; if it called preventDefault the
    // event would be marked. We still cooperate: check if there's any
    // overlay in the stack; if so, defer to it.
    if (overlayStack && overlayStack.size > 0) return;

    const container = target.closest('[data-omni-focus-trap]');
    if (!container) return;
    const val = container.getAttribute('data-omni-focus-trap');
    if (val === 'false') return;

    const focusables = focusableWithin(container);
    if (focusables.length === 0) return;

    const first = focusables[0];
    const last = focusables[focusables.length - 1];

    if (e.shiftKey && document.activeElement === first) {
      e.preventDefault();
      last.focus();
    } else if (!e.shiftKey && document.activeElement === last) {
      e.preventDefault();
      first.focus();
    }
  });

  // ─── OmniBottomSheet — live pointer drag ─────────────────────────────────
  // Manipula drag handle do bottom sheet — pointer events nativos, atualiza
  // CSS variable --omni-bs-drag (px) sem round-trip Blazor (60fps). Quando
  // soltar, chama dotnet com delta final pra C# decidir snap/dismiss.
  //
  // POR QUE NÃO OmniSwipeArea: ele dispara só no swipe-END (delta final).
  // Pra bottom sheet a UX exige translateY acompanhando o dedo EM TEMPO REAL.
  //
  // POR QUE CSS VAR EM VEZ DE STATE: setar element.style.transform a 60fps
  // é instantâneo; trocar state C# + render pra cada frame de drag mataria
  // perf em mobile.
  ns.bottomSheetAttachDrag = function (element, dotnet, opts) {
    if (!element || !dotnet) return;
    ns.bottomSheetDetachDrag(element);

    const onSnapMethod = (opts && opts.onSnap) || 'OnDragEnd';
    let startY = 0;
    let lastY = 0;
    let dragging = false;
    let pointerId = -1;

    const onDown = (e) => {
      // Só pointer primário; ignora múltiplos toques simultâneos.
      if (e.isPrimary === false) return;
      startY = e.clientY;
      lastY = 0;
      dragging = true;
      pointerId = e.pointerId;
      try { element.setPointerCapture(pointerId); } catch { }
      // Desabilita transition durante drag pra ficar grudado no dedo.
      element.style.setProperty('--omni-bs-dragging', '1');
      e.preventDefault();
    };

    const onMove = (e) => {
      if (!dragging || e.pointerId !== pointerId) return;
      lastY = e.clientY - startY;
      // Resistência subir além do snap máximo (efeito borracha clássico iOS).
      // Pra baixo (positivo) deixa livre — drag-to-dismiss precisa ser ágil.
      const offset = lastY < 0 ? -Math.pow(-lastY, 0.7) : lastY;
      element.style.setProperty('--omni-bs-drag', offset + 'px');
      e.preventDefault();
    };

    const onUp = (e) => {
      if (!dragging || e.pointerId !== pointerId) return;
      dragging = false;
      try { element.releasePointerCapture(pointerId); } catch { }
      element.style.removeProperty('--omni-bs-dragging');
      element.style.removeProperty('--omni-bs-drag');
      // Notifica C# com delta em PIXELS — C# decide snap/dismiss baseado
      // em SnapPoints e threshold.
      try { dotnet.invokeMethodAsync(onSnapMethod, lastY); } catch { }
    };

    element.addEventListener('pointerdown', onDown);
    element.addEventListener('pointermove', onMove);
    element.addEventListener('pointerup', onUp);
    element.addEventListener('pointercancel', onUp);
    element.__tvsBSDrag = { onDown, onMove, onUp };
  };

  ns.bottomSheetDetachDrag = function (element) {
    if (!element || !element.__tvsBSDrag) return;
    const h = element.__tvsBSDrag;
    element.removeEventListener('pointerdown', h.onDown);
    element.removeEventListener('pointermove', h.onMove);
    element.removeEventListener('pointerup', h.onUp);
    element.removeEventListener('pointercancel', h.onUp);
    delete element.__tvsBSDrag;
  };

export function invoke(identifier, args) {
  return invokeApi(ns, identifier, args);
}
