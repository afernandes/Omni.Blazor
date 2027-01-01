const scope = '.omni-vkb-scope';

const graphemes = typeof Intl.Segmenter === 'function'
  ? new Intl.Segmenter(undefined, { granularity: 'grapheme' })
  : null;

function edit(field, text, action, beginEdit) {
  const value = field.value;
  let start = field.selectionStart ?? value.length;
  let end = field.selectionEnd ?? start;
  const deleting = action === 'Backspace' || action === 'Clear';
  if (action === 'Clear') {
    start = 0;
    end = value.length;
  } else if (action === 'Backspace' && start === end) {
    if (!start) return;
    start = graphemes
      ? graphemes.segment(value).containing(start - 1).index
      : start - Array.from(value.slice(0, start)).pop().length;
  }
  if (graphemes && start === end && start < value.length) {
    const segment = graphemes.segment(value).containing(start);
    if (segment.index < start) start = end = segment.index + segment.segment.length;
  }
  if (graphemes && start !== end) {
    const segments = graphemes.segment(value);
    start = segments.containing(start).index;
    const last = segments.containing(end - 1);
    end = last.index + last.segment.length;
  }
  if (deleting && !value) return;
  const next = value.slice(0, start) + text + value.slice(end);
  if (!deleting && field.maxLength >= 0 && next.length > field.maxLength) return;
  const init = {
    bubbles: true, composed: true, data: deleting ? null : text,
    inputType: deleting ? 'deleteContentBackward' : text === '\n' ? 'insertLineBreak' : 'insertText'
  };
  if (!field.dispatchEvent(new InputEvent('beforeinput', { ...init, cancelable: true }))) return;
  if (field.value !== value || !beginEdit(field)) return;
  field.value = next;
  if (field.selectionStart !== null) field.setSelectionRange(start + text.length, start + text.length);
  field.dispatchEvent(new InputEvent('input', init));
}

function effectiveZoom(element) {
  if (element.currentCSSZoom) return element.currentCSSZoom;
  let zoom = 1;
  for (let node = element; node; node = node.parentElement) {
    zoom *= Number(getComputedStyle(node).zoom) || 1;
  }
  return zoom;
}

export function mountVirtualKeyboard(root) {
  const panel = root.querySelector(':scope > .omni-vkb-panel');
  const listeners = new AbortController();
  const options = { signal: listeners.signal };
  let field;
  let hadTarget = false;
  let dirty = false;

  let floating;
  let restoring = false;

  function position() {
    if (!eligible(field)) return close();
    const view = window.visualViewport;
    const width = view?.width ?? window.innerWidth;
    const height = view?.height ?? window.innerHeight;
    const x = view?.offsetLeft ?? 0;
    const y = view?.offsetTop ?? 0;
    const rect = field.getBoundingClientRect();
    const placement = panel.dataset.placement;
    const auto = placement === 'Auto';
    const above = placement === 'Bottom' || (auto && rect.top - y > y + height - rect.bottom);
    const w = Math.min(720, width - 12);
    const max = Math.max(80, auto
      ? (above ? rect.top - y : y + height - rect.bottom) - 12
      : height * 0.48);
    // DOMRect and visualViewport use viewport pixels, styles use local CSS pixels.
    const zoom = effectiveZoom(panel);
    panel.style.width = w / zoom + 'px';
    panel.style.maxHeight = Math.min(max, height - 12) / zoom + 'px';
    const h = panel.getBoundingClientRect().height;
    const left = auto ? Math.min(Math.max(rect.left, x + 6), x + width - w - 6) : x + (width - w) / 2;
    const top = auto ? (above ? rect.top - h - 6 : rect.bottom + 6) : (above ? y + height - h - 6 : y + 6);
    panel.style.left = left / zoom + 'px';
    panel.style.top = Math.max(y + 6, Math.min(top, y + height - h - 6)) / zoom + 'px';
  }

  let hold;
  let repeatedKey;

  function stopRepeat() {
    if (!hold) return;
    clearTimeout(hold.timer);
    hold.events.abort();
    hold = null;
  }

  function startRepeat(e, key) {
    stopRepeat();
    repeatedKey = null;
    if (root.dataset.vkRepeat !== 'true' || e.button !== 0 || !e.isPrimary ||
        !['Character', 'Space', 'Backspace', 'Left', 'Right'].includes(key.dataset.vkAction)) return;
    const events = new AbortController();
    const opts = { signal: events.signal, capture: true };
    if (!hadTarget && panel.dataset.placement === 'Inline')
      activate(Array.from(root.querySelectorAll('input,textarea')).find(eligible));
    const target = field;
    if (!eligible(target)) return;
    const tick = () => {
      if (field !== target || !eligible(target) || !panel.contains(key) || key.disabled ||
          !key.getClientRects().length || root.dataset.vkRepeat !== 'true') return stopRepeat();
      repeatedKey = key;
      press({ target: key, detail: 1 });
      if (!events.signal.aborted) hold.timer = setTimeout(tick, 90);
    };
    hold = { events, timer: setTimeout(tick, 500) };
    const released = event => {
      if (event.pointerId === e.pointerId) stopRepeat();
    };
    window.addEventListener('pointerup', released, opts);
    window.addEventListener('pointercancel', released, opts);
    window.addEventListener('blur', stopRepeat, opts);
    document.addEventListener('visibilitychange', stopRepeat, opts);
    window.addEventListener('pointermove', event => {
      if (event.pointerId === e.pointerId && !key.contains(document.elementFromPoint(event.clientX, event.clientY)))
        stopRepeat();
    }, opts);
  }

  function close(restore = false) {
    if (!floating) return;
    stopRepeat();
    floating.abort();
    floating = null;
    commit();
    if (panel.matches('[popover]') && panel.hidePopover) panel.hidePopover();
    panel.removeAttribute('popover');
    panel.removeAttribute('data-open');
    panel.removeAttribute('style');
    if (restore && eligible(field)) {
      restoring = true;
      field.focus({ preventScroll: true });
      restoring = false;
    }
  }

  // Re-expose the field on viewport changes only. Doing this on scroll would
  // fight manual scrolling in nested dialogs and scrollable grids.
  function fitViewport() {
    position();
    if (!floating || !field) return;
    const box = panel.getBoundingClientRect();
    const top = window.visualViewport?.offsetTop ?? 0;
    const bottom = top + (window.visualViewport?.height ?? window.innerHeight);
    const edge = panel.dataset.placement;
    // During responsive layout Firefox may expose the previous top offset
    // even after the panel has reached its new height.
    const panelTop = edge === 'Bottom' ? bottom - box.height - 6 : box.top;
    const panelBottom = edge === 'Top' ? top + box.height + 6 : box.bottom;
    // Keep the submit button reachable when a short form fits beside the panel.
    const form = field.closest('form');
    const room = edge === 'Bottom' ? panelTop - top : bottom - panelBottom;
    const target = edge !== 'Auto' && form && root.contains(form) &&
      form.getBoundingClientRect().height + 12 <= room ? form : field;
    const rect = target.getBoundingClientRect();
    if (rect.top >= top && rect.bottom <= bottom &&
        ((edge !== 'Top' && rect.bottom <= panelTop) ||
         (edge !== 'Bottom' && rect.top >= panelBottom))) return;

    const block = edge === 'Bottom' ? 'start' : edge === 'Top' ? 'end' : 'center';
    const options = { block, inline: 'nearest', behavior: 'instant' };
    target.scrollIntoView(options);
    if (target !== field) {
      const input = field.getBoundingClientRect();
      if (edge === 'Bottom' ? input.bottom > panelTop : input.top < panelBottom)
        field.scrollIntoView(options);
    }
    position();
  }

  function show() {
    if (panel.dataset.placement === 'Inline') return close();
    if (!floating) {
      floating = new AbortController();
      const opts = { signal: floating.signal };
      panel.setAttribute('data-open', '');
      if (panel.showPopover) {
        panel.setAttribute('popover', 'manual');
        panel.showPopover();
      }
      // The docked panel can reach its new height after the viewport event.
      const size = new ResizeObserver(() => {
        if (panel.dataset.placement !== 'Auto') fitViewport();
      });
      size.observe(panel);
      floating.signal.addEventListener('abort', () => size.disconnect(), { once: true });
      window.addEventListener('resize', fitViewport, opts);
      window.visualViewport?.addEventListener('resize', fitViewport, opts);
      window.visualViewport?.addEventListener('scroll', position, opts);
      document.addEventListener('scroll', position, { ...opts, capture: true });
      const outside = e => {
        if (!panel.contains(e.target) && !eligible(e.target)) close();
      };
      document.addEventListener('pointerdown', outside, { ...opts, capture: true });
      document.addEventListener('focusin', outside, opts);
      // Handle the innermost panel before the document-level overlay registry.
      window.addEventListener('keydown', e => {
        if (e.key !== 'Escape' || e.isComposing || e.defaultPrevented ||
            (e.target !== field && !panel.contains(e.target))) return;
        e.preventDefault();
        e.stopPropagation();
        close(true);
      }, { ...opts, capture: true });
    }
    fitViewport();
  }

  function beginEdit(target) {
    // A beforeinput handler may switch fields, remove the editor or open a dialog.
    if (field !== target || !acceptsInput(target)) return false;
    // A synchronous focusout during input must commit this field, not its successor.
    dirty = true;
    return true;
  }

  function commit() {
    if (!dirty || !eligible(field)) return;
    dirty = false;
    field.dispatchEvent(new Event('change', { bubbles: true }));
  }

  // Set inputmode before focus. Keep the author's mode for pad selection and disposal.
  const originalModes = new Map();

  function restoreMode(el, mode) {
    if (el.getAttribute('inputmode') !== 'none') return;
    if (mode === null) el.removeAttribute('inputmode');
    else el.setAttribute('inputmode', mode);
  }

  function syncModes() {
    const suppress = root.dataset.vkSuppress === 'true';
    for (const [el, mode] of originalModes) {
      if (!suppress || !acceptsInput(el) || !root.contains(el)) {
        restoreMode(el, mode);
        originalModes.delete(el);
      }
    }
    if (!suppress) return;
    for (const el of root.querySelectorAll('input,textarea')) {
      if (!acceptsInput(el) || el.inputMode === 'none') continue;
      originalModes.set(el, el.getAttribute('inputmode'));
      el.inputMode = 'none';
    }
  }

  function acceptsInput(el) {
    return el?.matches('textarea,input') && el.closest(scope) === root &&
      !el.matches(':disabled,[readonly]') && !el.closest('[inert],[hidden],[data-vk-ignore]') &&
      (el.tagName === 'TEXTAREA' || ['text', 'password', 'search', 'email', 'tel', 'url'].includes(el.type)) &&
      el.isConnected;
  }

  function eligible(el) {
    return acceptsInput(el) && el.getClientRects().length > 0;
  }

  let caps = false;
  let shift = false;
  let symbols = false;

  function resolve(key) {
    const data = key.dataset;
    if (symbols && data.vkSymbol) return data.vkSymbol;
    if (caps && data.vkText.toUpperCase() !== data.vkText.toLowerCase())
      return shift ? data.vkText.toLowerCase() : data.vkText.toUpperCase();
    return shift && data.vkShift ? data.vkShift : data.vkText;
  }

  function modifiers(nextShift, nextSymbols) {
    shift = nextShift;
    symbols = nextSymbols;
    for (const key of panel.querySelectorAll('[data-vk-action]')) {
      const action = key.dataset.vkAction;
      if (action === 'Character') {
        key.dataset.baseLabel ??= key.textContent;
        const text = resolve(key);
        if (key.dataset.baseLabel === key.dataset.vkText) {
          key.textContent = text;
          key.dataset.baseAria ??= key.getAttribute('aria-label');
          if (key.dataset.baseAria === key.dataset.vkText) key.setAttribute('aria-label', text);
        }
      } else if (action === 'Shift' || action === 'Symbols' || action === 'Caps') {
        const active = action === 'Caps' ? caps : action === 'Shift' ? shift : symbols;
        key.setAttribute('aria-pressed', String(active));
        key.classList.toggle('omni-vkb-key-active', active);
      }
    }
  }

  function moveCursor(right) {
    const { selectionStart: start, selectionEnd: end, value } = field;
    if (start === null) return;
    const forward = getComputedStyle(field).direction === 'rtl' ? !right : right;
    let index = forward ? end : start;
    if (start === end) {
      if (forward && index < value.length) {
        const next = graphemes?.segment(value).containing(index);
        index = next ? next.index + next.segment.length : index + Array.from(value.slice(index))[0].length;
      } else if (!forward && index > 0) {
        index = graphemes?.segment(value).containing(index - 1).index ??
          index - Array.from(value.slice(0, index)).pop().length;
      }
    }
    field.setSelectionRange(index, index);
  }

  function moveField(next) {
    const fields = Array.from(root.querySelectorAll('input,textarea'))
      .filter(el => eligible(el) && el.tabIndex >= 0)
      // Positive tabindex precedes the natural order. Stable sort preserves
      // DOM order for equal values, including the default zero.
      .sort((a, b) => (a.tabIndex || Infinity) - (b.tabIndex || Infinity));
    if (!fields.length) return;
    const index = fields.indexOf(field);
    const target = index < 0 ? (next ? 0 : fields.length - 1)
      : (index + (next ? 1 : -1) + fields.length) % fields.length;
    fields[target].focus();
  }

  function press(e) {
    const key = e.target.closest('[data-vk-action]');
    if (!key || key.disabled) return;
    if (key.dataset.vkAction === 'Close') return close(true);
    if (!hadTarget && !field && panel.dataset.placement === 'Inline') {
      activate(Array.from(root.querySelectorAll('input,textarea')).find(eligible));
    }
    if (!eligible(field)) return;
    if (e.detail && document.activeElement !== field) {
      const target = field;
      target.focus({ preventScroll: true });
      if (field !== target || document.activeElement !== target) return;
    }
    if (key.dataset.vkAction === 'Enter') {
      if (field.tagName === 'TEXTAREA') {
        edit(field, '\n', 'Enter', beginEdit);
      } else {
        const target = field;
        if (field.classList.contains('omni-numeric-input')) dirty = false;
        else commit();
        if (field !== target || !eligible(target)) return;
        target.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', code: 'Enter', bubbles: true }));
      }
      return;
    }
    const action = key.dataset.vkAction;
    if (action === 'Left' || action === 'Right') return moveCursor(action === 'Right');
    if (action === 'Previous' || action === 'Next') return moveField(action === 'Next');
    if (action === 'Caps') {
      caps = !caps;
      return modifiers(false, symbols);
    }
    if (action === 'Shift') return modifiers(!shift, symbols);
    if (action === 'Symbols') return modifiers(shift, !symbols);
    if (action === 'Character') {
      edit(field, resolve(key), action, beginEdit);
      if (shift) modifiers(false, symbols);
    } else if (action === 'Space') {
      edit(field, ' ', action, beginEdit);
    } else if (action === 'Backspace' || action === 'Clear') {
      edit(field, '', action, beginEdit);
    }
  }

  function activate(el) {
    if (restoring || !eligible(el)) return;
    const hint = (originalModes.get(el) ?? el.inputMode).toLowerCase();
    const mode = ['numeric', 'decimal'].includes(hint) ? hint : 'text';
    const selected = panel.querySelector('[data-vk-pad="' + mode + '"]') || panel.querySelector('[data-vk-pad="text"]');
    for (const pad of panel.querySelectorAll('[data-vk-pad]')) pad.hidden = pad !== selected;
    if (field !== el && (shift || symbols || caps)) {
      caps = false;
      modifiers(false, false);
    }
    if (field !== el) {
      stopRepeat();
      commit();
      dirty = false;
      field = el;
      hadTarget = true;
    }
    show();
  }

  root.addEventListener('change', e => {
    if (e.target === field) dirty = false;
  }, options);
  root.addEventListener('focusout', e => {
    if (e.target === field) {
      stopRepeat();
      commit();
    }
  }, options);
  root.addEventListener('click', e => activate(e.target), options);
  root.addEventListener('focusin', e => activate(e.target), options);
  panel.addEventListener('click', e => {
    const consumed = e.detail && repeatedKey === e.target.closest('[data-vk-action]');
    repeatedKey = null;
    if (!consumed) press(e);
  }, options);
  panel.addEventListener('pointerdown', e => {
    const key = e.target.closest('[data-vk-action]');
    if (!key) return;
    e.preventDefault();
    startRepeat(e, key);
  }, options);
  const observer = new MutationObserver(records => {
    if (records.some(r => !panel.contains(r.target))) syncModes();
    if (hold && root.dataset.vkRepeat !== 'true') stopRepeat();
    if ((shift || symbols || caps) && records.some(record =>
      Array.from(record.removedNodes).some(node => node.classList?.contains('omni-vkb') || node.classList?.contains('omni-vkb-editing')))) {
      caps = false;
      modifiers(false, false);
    }
    if (field && !eligible(field)) {
      stopRepeat();
      close();
      field = null;
      dirty = false;
    } else if (field && (floating || panel.dataset.placement === 'Inline')) {
      // Rendering a sibling after Escape must not reopen a dismissed panel.
      // Only a user click or a fresh focus event may reopen it.
      activate(field);
    }
  });
  observer.observe(root, {
    subtree: true, childList: true, attributes: true,
    attributeFilter: ['disabled', 'readonly', 'inputmode', 'data-placement', 'data-vk-suppress', 'data-vk-repeat', 'type', 'inert', 'data-vk-ignore']
  });
  syncModes();
  // Keep prerendered keys out of hit testing until all handlers are attached.
  panel.inert = false;
  panel.removeAttribute('aria-busy');
  activate(document.activeElement);
  return {
    dispose() {
      stopRepeat();
      panel.inert = true;
      panel.setAttribute('aria-busy', 'true');
      observer.disconnect();
      for (const [el, mode] of originalModes) restoreMode(el, mode);
      originalModes.clear();
      listeners.abort();
      dirty = false;
      close();
      field = null;
    }
  };
}
