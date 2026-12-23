const scope = '.omni-vkb-scope';

const graphemes = typeof Intl.Segmenter === 'function'
  ? new Intl.Segmenter(undefined, { granularity: 'grapheme' })
  : null;

function edit(field, text, action) {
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
  if (graphemes && start !== end) {
    const segments = graphemes.segment(value);
    start = segments.containing(start).index;
    const last = segments.containing(end - 1);
    end = last.index + last.segment.length;
  }
  const next = value.slice(0, start) + text + value.slice(end);
  if (!deleting && field.maxLength >= 0 && next.length > field.maxLength) return;
  const init = {
    bubbles: true, composed: true, data: deleting ? null : text,
    inputType: deleting ? 'deleteContentBackward' : text === '\n' ? 'insertLineBreak' : 'insertText'
  };
  if (!field.dispatchEvent(new InputEvent('beforeinput', { ...init, cancelable: true }))) return;
  if (!field.isConnected || field.matches(':disabled,[readonly]') || field.value !== value) return;
  field.value = next;
  if (field.selectionStart !== null) field.setSelectionRange(start + text.length, start + text.length);
  field.dispatchEvent(new InputEvent('input', init));
  return true;
}

export function mountVirtualKeyboard(root) {
  const panel = root.querySelector(':scope > .omni-vkb-panel');
  const listeners = new AbortController();
  const options = { signal: listeners.signal };
  let field;
  let dirty = false;

  function commit() {
    if (!dirty || !eligible(field)) return;
    dirty = false;
    field.dispatchEvent(new Event('change', { bubbles: true }));
  }

  function eligible(el) {
    return el?.matches('textarea,input') && el.closest(scope) === root &&
      !el.matches(':disabled,[readonly]') && !el.closest('[inert],[hidden],[data-vk-ignore]') &&
      (el.tagName === 'TEXTAREA' || ['text', 'password', 'search', 'email', 'tel', 'url'].includes(el.type)) &&
      el.getClientRects().length > 0;
  }

  let shift = false;
  let symbols = false;

  function resolve(key) {
    const data = key.dataset;
    if (symbols && data.vkSymbol) return data.vkSymbol;
    return shift ? data.vkShift : data.vkText;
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
          key.setAttribute('aria-label', text);
        }
      } else if (action === 'Shift' || action === 'Symbols') {
        const active = action === 'Shift' ? shift : symbols;
        key.setAttribute('aria-pressed', String(active));
        key.classList.toggle('omni-vkb-key-active', active);
      }
    }
  }

  function press(e) {
    const key = e.target.closest('[data-vk-action]');
    if (!key || key.disabled) return;
    if (!field) activate(Array.from(root.querySelectorAll('input,textarea')).find(eligible));
    if (!eligible(field)) return;
    if (e.detail && document.activeElement !== field) field.focus({ preventScroll: true });
    if (key.dataset.vkAction === 'Enter') {
      if (field.tagName === 'TEXTAREA') {
        dirty = edit(field, '\n', 'Enter') || dirty;
      } else {
        if (field.classList.contains('omni-numeric-input')) dirty = false;
        else commit();
        field.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', code: 'Enter', bubbles: true }));
      }
      return;
    }
    const action = key.dataset.vkAction;
    if (action === 'Shift') return modifiers(!shift, symbols);
    if (action === 'Symbols') return modifiers(shift, !symbols);
    if (action === 'Character') {
      dirty = edit(field, resolve(key), action) || dirty;
      if (shift) modifiers(false, symbols);
    } else if (action === 'Space') {
      dirty = edit(field, ' ', action) || dirty;
    } else if (action === 'Backspace' || action === 'Clear') {
      dirty = edit(field, '', action) || dirty;
    }
  }

  function activate(el) {
    if (!eligible(el)) return;
    const mode = ['numeric', 'decimal'].includes(el.inputMode) ? el.inputMode : 'text';
    const selected = panel.querySelector('[data-vk-pad="' + mode + '"]') || panel.querySelector('[data-vk-pad="text"]');
    for (const pad of panel.querySelectorAll('[data-vk-pad]')) pad.hidden = pad !== selected;
    if (field !== el && (shift || symbols)) modifiers(false, false);
    if (field !== el) {
      commit();
      dirty = false;
      field = el;
    }
  }

  root.addEventListener('change', e => {
    if (e.target === field) dirty = false;
  }, options);
  root.addEventListener('focusout', e => {
    if (e.target === field) commit();
  }, options);
  root.addEventListener('focusin', e => activate(e.target), options);
  panel.addEventListener('click', press, options);
  panel.addEventListener('pointerdown', e => e.preventDefault(), options);
  activate(document.activeElement);
  return {
    dispose() {
      listeners.abort();
      field = null;
    }
  };
}
