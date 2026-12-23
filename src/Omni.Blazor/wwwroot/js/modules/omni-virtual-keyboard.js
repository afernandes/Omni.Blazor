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
}

export function mountVirtualKeyboard(root) {
  const panel = root.querySelector(':scope > .omni-vkb-panel');
  const listeners = new AbortController();
  const options = { signal: listeners.signal };
  let field;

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
    if (!key || key.disabled || !eligible(field)) return;
    const action = key.dataset.vkAction;
    if (action === 'Shift') return modifiers(!shift, symbols);
    if (action === 'Symbols') return modifiers(shift, !symbols);
    if (action === 'Character') {
      edit(field, resolve(key), action);
      if (shift) modifiers(false, symbols);
    } else if (action === 'Space') {
      edit(field, ' ', action);
    } else if (action === 'Backspace' || action === 'Clear') {
      edit(field, '', action);
    }
  }

  function activate(el) {
    if (!eligible(el)) return;
    if (field !== el && (shift || symbols)) modifiers(false, false);
    field = el;
  }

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
