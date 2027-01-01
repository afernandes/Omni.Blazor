// Omni.Blazor input and gesture services — lazily imported ECMAScript module.
import { invokeApi } from './omni-module.js';
import { requestNextPage } from './omni-option-scroll.js';
import { createMention, destroyMention, setMentionOpen, replaceMention } from './omni-mention.js';

import { mountVirtualKeyboard } from './omni-virtual-keyboard.js';

const ns = { mountVirtualKeyboard };
ns.mentionInputCreate = createMention;
ns.mentionInputDestroy = destroyMention;
ns.mentionInputSetOpen = setMentionOpen;
ns.mentionInputReplace = replaceMention;

// Some IMEs end with a composing input and compositionend. Others also send
// a final input. Give that native event priority, then publish once if missing.
function listenCommittedInput(el, format) {
  let pending = false;
  let timer;
  function reset() {
    clearTimeout(timer);
    pending = false;
  }
  function input(event) {
    reset();
    if (event.isComposing) {
      pending = true;
      event.stopPropagation();
      return;
    }
    format?.(event);
  }
  function finish() {
    if (!pending) return;
    const value = el.value;
    reset();
    timer = setTimeout(() => {
      if (el.isConnected && !el.disabled && !el.readOnly && el.value === value)
        el.dispatchEvent(new Event('input', { bubbles: true }));
    }, 0);
  }
  el.addEventListener('compositionstart', reset);
  el.addEventListener('input', input);
  el.addEventListener('compositionend', finish);
  return () => {
    reset();
    el.removeEventListener('compositionstart', reset);
    el.removeEventListener('input', input);
    el.removeEventListener('compositionend', finish);
  };
}

  // Mask helper — ported in spirit from Radzen.mask. Mask chars:
  //   9 = digit, A = letter, * = alphanumeric. Anything else is a literal.
  // Filters el.value to keep only chars that could fit any slot, then walks the
  // mask emitting either the next valid char or a literal separator. Writes
  // back to the DOM and preserves caret like Radzen does: if the cursor sat at
  // the end of the old value, leave it at the end of the new one; otherwise
  // try to restore the original selection range (clamped).
  function isMaskSlot(m) { return m === '9' || m === 'A' || m === '*'; }
  function maskSlotAccepts(slot, c) {
    // Keep the common ASCII path inexpensive while matching .NET Char categories.
    if (c.charCodeAt(0) < 128) {
      const digit = c >= '0' && c <= '9';
      if (slot === '9') return digit;
      const letter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
      return slot === 'A' ? letter : slot === '*' && (digit || letter);
    }
    if (slot === '9') return /\p{Nd}/u.test(c);
    if (slot === 'A') return /\p{L}/u.test(c);
    if (slot === '*') return /[\p{L}\p{Nd}]/u.test(c);
    return false;
  }
  function maskAcceptsAny(c, mask) {
    for (var i = 0; i < mask.length; i++) {
      if (maskSlotAccepts(mask[i], c)) return true;
    }
    return false;
  }
  function formatWithMask(value, mask) {
    if (!mask) return value;
    const chars = [];
    for (const c of value.normalize('NFC')) {
      if (maskAcceptsAny(c, mask)) chars.push(c);
    }
    if (/[\uD800-\uDBFF]/.test(mask)) mask = Array.from(mask);
    var out = '';
    var count = 0;
    for (var i = 0; i < mask.length; i++) {
      var m = mask[i];
      if (count >= chars.length) break;
      if (isMaskSlot(m)) {
        if (maskSlotAccepts(m, chars[count])) {
          out += chars[count];
          count++;
        } else {
          count++; i--; // skip char that can't fill this slot
        }
      } else {
        out += m;
        // user typed the literal — consume so it doesn't shift
        if (chars[count] === m) count++;
      }
    }
    return out;
  }

  // Rewriting .value clears the browser's undo stack. Only formatted editors
  // need a fallback, scoped to the active edit and bounded in size.
  function trackFormattedEdits(el) {
    const undo = [];
    const redo = [];
    let pending;
    let current;
    let replay;
    const snapshot = () => ({
      value: el.value, start: el.selectionStart, end: el.selectionEnd,
      direction: el.selectionDirection, mask: el.dataset.omniMask
    });
    const reset = () => {
      undo.length = redo.length = 0;
      current = pending = null;
    };
    const editable = () => el.isConnected && el.type !== 'password' &&
      !el.matches(':disabled,[readonly]') && el.value.length <= 4096;
    function restore(event, type) {
      const backwards = type === 'historyUndo';
      const from = backwards ? undo : redo;
      if (!editable() || current?.value !== el.value || current.mask !== el.dataset.omniMask) {
        reset();
        return;
      }
      if (!from.length) return;
      event.preventDefault();
      if (event.type === 'keydown') {
        replay = new InputEvent('beforeinput', { bubbles: true, cancelable: true, inputType: type });
        const allowed = el.dispatchEvent(replay);
        replay = null;
        if (!allowed || !editable() || current?.value !== el.value) return;
      }
      (backwards ? redo : undo).push(snapshot());
      pending = null;
      current = from.pop();
      el.value = current.value;
      el.setSelectionRange(current.start, current.end, current.direction);
      el.dispatchEvent(new InputEvent('input', { bubbles: true, inputType: type }));
    }
    function before(event) {
      if (event === replay || event.defaultPrevented || !event.cancelable || event.isComposing) return;
      if (!editable()) return reset();
      if (event.inputType === 'historyUndo' || event.inputType === 'historyRedo')
        return restore(event, event.inputType);
      if (current && (current.value !== el.value || current.mask !== el.dataset.omniMask)) reset();
      pending = snapshot();
    }
    function after(event) {
      if (event.isComposing) return;
      if (!editable()) return reset();
      if (pending && pending.value !== el.value) {
        undo.push(pending);
        if (undo.length > 50) undo.shift();
        redo.length = 0;
      } else if (!pending && current && current.value !== el.value) {
        reset();
      }
      pending = null;
      current = snapshot();
    }
    function shortcut(event) {
      if (event.defaultPrevented || event.isComposing || event.altKey ||
          !(event.ctrlKey || event.metaKey)) return;
      const key = event.key.toLowerCase();
      if (key === 'z' || key === 'y')
        restore(event, key === 'y' || event.shiftKey ? 'historyRedo' : 'historyUndo');
    }
    el.addEventListener('beforeinput', before, true);
    el.addEventListener('input', after);
    el.addEventListener('keydown', shortcut);
    el.addEventListener('blur', reset);
    return () => {
      reset();
      el.removeEventListener('beforeinput', before, true);
      el.removeEventListener('input', after);
      el.removeEventListener('keydown', shortcut);
      el.removeEventListener('blur', reset);
    };
  }

  ns.mountMask = function (el) {
    if (!el) return null;
    function format() {
      const mask = el.dataset.omniMask;
      if (!mask || el.disabled || el.readOnly) return;
      const value = el.value;
      const formatted = formatWithMask(value, mask);
      if (formatted === value) return;

      // The prefix determines the logical position after inserting separators
      // or rejecting invalid characters in the middle of a value.
      const position = offset => formatWithMask(value.slice(0, offset), mask).length;
      const start = position(el.selectionStart);
      const end = position(el.selectionEnd);
      const direction = el.selectionDirection;
      el.value = formatted;
      el.setSelectionRange(start, end, direction);
    }

    function paste(event) {
      if (el.disabled || el.readOnly || !el.dataset.omniMask || event.defaultPrevented) return;
      const text = event.clipboardData?.getData('text/plain');
      if (!text || (el.maxLength >= 0 &&
          text.length + el.value.length - (el.selectionEnd - el.selectionStart) <= el.maxLength)) return;
      // Native maxlength truncates decorated clipboard text before input fires.
      event.preventDefault();
      const init = { bubbles: true, inputType: 'insertFromPaste', data: text };
      const value = el.value;
      if (!el.dispatchEvent(new InputEvent('beforeinput', { ...init, cancelable: true }))) return;
      if (!el.isConnected || el.disabled || el.readOnly || el.value !== value) return;
      el.setRangeText(text, el.selectionStart, el.selectionEnd, 'end');
      el.dispatchEvent(new InputEvent('input', init));
    }

    function deleteAcrossLiteral(event) {
      const mask = el.dataset.omniMask;
      if (!mask || !event.cancelable || event.defaultPrevented || event.isComposing ||
          el.disabled || el.readOnly || el.selectionStart !== el.selectionEnd) return;
      const backward = event.inputType === 'deleteContentBackward';
      if (!backward && event.inputType !== 'deleteContentForward') return;

      const caret = el.selectionStart;
      const offset = Array.from(el.value.slice(0, caret)).length;
      const slots = Array.from(mask);
      let index = backward ? offset - 1 : offset;
      if (isMaskSlot(slots[index])) return;
      // Removing a separator alone would simply restore it and trap the caret.
      const chars = Array.from(el.value);
      while (index >= 0 && index < chars.length && !isMaskSlot(slots[index]))
        index += backward ? -1 : 1;
      if (index < 0 || index >= chars.length) return;
      event.preventDefault();
      const start = chars.slice(0, index).join('').length;
      el.setRangeText('', Math.min(start, caret), Math.max(start + chars[index].length, caret), 'start');
      el.dispatchEvent(new InputEvent('input', { bubbles: true, inputType: event.inputType }));
    }

    const releaseInput = listenCommittedInput(el, format);
    const releaseHistory = trackFormattedEdits(el);
    el.addEventListener('beforeinput', deleteAcrossLiteral);
    el.dataset.omniMaskReady = 'true';
    el.addEventListener('paste', paste);
    return {
      dispose() {
        releaseHistory();
        releaseInput();
        delete el.dataset.omniMaskReady;
        el.removeEventListener('beforeinput', deleteAcrossLiteral);
        el.removeEventListener('paste', paste);
      }
    };
  };

  ns.getInputValue = function (el) { return el ? el.value : ''; };

  // Force-set an input's value (and optionally the caret). Used after blur-time
  // reformatting where Blazor's diff would skip the DOM update because the
  // bound string matches its previous render.
  ns.setInputValue = function (el, value, caret) {
    if (!el) return;
    if (el.value !== value) el.value = value;
    if (typeof caret === 'number' && el.setSelectionRange) {
      var p = Math.min(Math.max(caret, 0), value.length);
      try { el.setSelectionRange(p, p); } catch {}
    }
  };

  const decimalDigitMap = (function () {
    const map = new Map();
    for (let digit = 0; digit <= 9; digit++) map.set(String(digit), String(digit));

    // Build mappings for every decimal numbering system supported by the
    // browser (arab, arabext, deva, fullwide, mathematical digits, etc.).
    // Intl is the source of truth for each glyph's numeric value; this avoids
    // maintaining a brittle table of Unicode code-point ranges.
    let numberingSystems = [];
    try {
      if (typeof Intl.supportedValuesOf === 'function') {
        numberingSystems = Intl.supportedValuesOf('numberingSystem');
      }
    } catch { }

    // Older engines may not expose supportedValuesOf, but their active locale
    // still needs to work.
    numberingSystems.push(undefined);
    for (const numberingSystem of numberingSystems) {
      try {
        const formatter = new Intl.NumberFormat(
          navigator.language,
          { useGrouping: false, numberingSystem });
        for (let digit = 0; digit <= 9; digit++) {
          const glyph = Array.from(formatter.format(digit))
            .find(character => /\p{Nd}/u.test(character));
          if (glyph) map.set(glyph, String(digit));
        }
      } catch { }
    }
    return map;
  })();

  function normalizeDecimalDigits(value) {
    return Array.from(String(value ?? ''))
      .map(character => decimalDigitMap.get(character) ?? character)
      .join('');
  }

  // Numeric input key filter — ported from Radzen.numericKeyPress.
  // Blocks any character that isn't a Unicode digit, minus sign, or (when the
  // bound type isn't integer) the culture's decimal separator. Translates the
  // numpad decimal key into the culture's separator. Control keys and meta/
  // ctrl/alt combinations pass through so copy/paste/select-all still work.
  function numericKeyPress(e, isInteger, decimalSeparator, autoDecimalSeparator) {
    if (e.isComposing || e.metaKey || e.ctrlKey || e.altKey) return;
    var k = e.key;
    if (k === 'Tab' || k === 'Backspace' || k === 'Delete' || k === 'Enter' ||
        k === 'ArrowLeft' || k === 'ArrowRight' || k === 'ArrowUp' || k === 'ArrowDown' ||
        k === 'Home' || k === 'End') return;

    if (e.code === 'NumpadDecimal' && !isInteger) {
      if (e.defaultPrevented) return;
      e.preventDefault();
      const input = e.target;
      if (input.disabled || input.readOnly || autoDecimalSeparator) return;
      const start = input.selectionStart;
      const end = input.selectionEnd;
      const value = input.value;
      if ((value.slice(0, start) + value.slice(end)).includes(decimalSeparator)) return;
      const init = { bubbles: true, data: decimalSeparator, inputType: 'insertText' };
      if (!input.dispatchEvent(new InputEvent('beforeinput', { ...init, cancelable: true }))) return;
      if (!input.isConnected || input.disabled || input.readOnly || input.value !== value) return;
      input.setRangeText(decimalSeparator, start, end, 'end');
      input.dispatchEvent(new InputEvent('input', init));
      return;
    }

    if (autoDecimalSeparator) {
      if (decimalDigitMap.has(k) || k === '-') return;
      e.preventDefault();
      return;
    }

    if (/\p{Nd}/u.test(k) || k === '-' || (!isInteger && k === decimalSeparator)) return;
    e.preventDefault();
  }

  function formatFixedDecimalInput(value, decimalSeparator, scale) {
    const source = normalizeDecimalDigits(value);
    const negative = source.trimStart().startsWith('-');
    let digits = source.replace(/[^0-9]/g, '');
    digits = digits.replace(/^0+(?=\d)/, '');

    if (scale === 0) return (negative ? '-' : '') + (digits || '0');

    const padded = (digits || '0').padStart(scale + 1, '0');
    const whole = padded.slice(0, -scale);
    const fraction = padded.slice(-scale);
    return (negative ? '-' : '') + whole + decimalSeparator + fraction;
  }

  // Numeric paste validator — rejects pastes that can't be parsed as a number
  // under the user's locale or that fall outside Min/Max.
  // Reset a <input type="file"> value by id so that dropping/selecting the
  // same file again still fires the change event. Browsers suppress the event
  // when the FileList is identical to the previous one — this is the standard
  // Radzen-style workaround (see Radzen.removeFileFromUpload).
  ns.clearFileInput = function (id) {
    var el = document.getElementById(id);
    if (el && el.tagName === 'INPUT' && el.type === 'file') {
      try { el.value = ''; } catch {}
    }
  };

  function parseLocalizedDigits(value, point, group, sizes) {
    const sign = /^[+-]/.test(value) ? value[0] : '';
    const parts = value.slice(sign.length).split(point);
    if (parts.length > 2 || (parts.length === 2 && !/^\d*$/.test(parts[1]))) return null;
    let whole = parts[0];
    if (group === '\u00a0' || group === '\u202f') whole = whole.replaceAll(' ', group);
    if (group && whole.includes(group)) {
      const groups = whole.split(group);
      for (let i = groups.length - 1; i >= 0; --i) {
        const size = sizes[Math.min(groups.length - 1 - i, sizes.length - 1)];
        if (!/^\d+$/.test(groups[i])) return null;
        if (i ? groups[i].length !== size : size && groups[i].length > size) return null;
      }
      whole = groups.join('');
    }
    if (!/^\d*$/.test(whole) || (!whole && !parts[1])) return null;
    return sign + whole + (parts.length === 2 ? '.' + parts[1] : '');
  }

  function validFixedAmount(text, point, group, sizes, scale) {
    if (/^-?\d+$/.test(text)) return true;
    const parsed = parseLocalizedDigits(text, point, group, sizes);
    if (parsed === null || parsed.startsWith('+')) return false;
    return scale === 0 ? !parsed.includes('.') : parsed.split('.')[1]?.length === scale;
  }

  function numericOnPaste(e, min, max, autoDecimalSeparator, decimalSeparator, scale, groupSeparator, groupSizes) {
    if (!e.clipboardData) return;
    const text = e.clipboardData.getData('text');
    if (!text) { e.preventDefault(); return; }
    const input = e.target;
    let value = (input.value.slice(0, input.selectionStart) + text +
      input.value.slice(input.selectionEnd)).trim();

    if (autoDecimalSeparator) {
      // Bare digits are minor units. Decorated amounts must already match
      // the active scale: never turn "12,3" into 1,23 or discard a sign.
      const pasted = normalizeDecimalDigits(text.trim());
      const group = groupSeparator ?? (decimalSeparator === ',' ? '.' : ',');
      if (!/^-?\d+$/.test(pasted)) {
        if (!validFixedAmount(pasted, decimalSeparator, group, groupSizes, scale) ||
            input.selectionStart !== 0 || input.selectionEnd !== input.value.length) {
          e.preventDefault();
          return;
        }
      }
      if (value.slice(1).includes('-')) { e.preventDefault(); return; }
      value = formatFixedDecimalInput(value, decimalSeparator, scale)
        .replace(decimalSeparator, '.');
    } else {
      const group = groupSeparator ?? (decimalSeparator === ',' ? '.' : ',');
      const normalized = parseLocalizedDigits(value, decimalSeparator, group, groupSizes);
      if (normalized === null) { e.preventDefault(); return; }
      value = normalized;
    }
    if (!/^[+-]?(\d+(\.\d*)?|\.\d+)$/.test(value)) { e.preventDefault(); return; }
    var n = Number(value);
    if (!isFinite(n)) { e.preventDefault(); return; }
    if (min != null && n < min) { e.preventDefault(); return; }
    if (max != null && n > max) { e.preventDefault(); return; }
  }

  // A Server round trip can finish after the user has already started a new edit.
  // Check and write in one browser turn, including for rejected or clamped input.
  ns.numericCommit = function (el, raw, formatted) {
    if (el && el.value === raw && raw !== formatted) el.value = formatted;
  };

  const numericRegistry = new WeakMap();

  ns.numericAttach = function (el, isInteger, decimalSeparator, min, max, autoDecimalSeparator, scale, groupSeparator, groupSizes = [3]) {
    if (!el) return;
    ns.numericDetach(el);

    const onKeyDown = function (e) {
      numericKeyPress(e, isInteger, decimalSeparator, autoDecimalSeparator);
    };
    const onPaste = function (e) {
      numericOnPaste(e, min, max, autoDecimalSeparator, decimalSeparator, scale, groupSeparator, groupSizes);
    };
    let focusObserver;
    const stopWatching = () => {
      focusObserver?.disconnect();
      focusObserver = null;
    };
    const onFocus = () => {
      stopWatching();
      // Native focus scrolling can finish after the first frame on WebKit.
      // Respect intentionally offscreen focus and correct partial clipping only.
      focusObserver = new IntersectionObserver(([entry], observer) => {
        if (observer !== focusObserver || !entry.isIntersecting) return;
        stopWatching();
        if (entry.intersectionRatio < 0.99 && el.matches(':focus-visible'))
          el.scrollIntoView({ block: 'center', inline: 'nearest', behavior: 'instant' });
      }, { threshold: [0, 0.99] });
      focusObserver.observe(el);
    };
    el.addEventListener('focus', onFocus);
    el.addEventListener('blur', stopWatching);
    const beforeFixedEdit = function (event) {
      if (event.defaultPrevented || event.isComposing || el.disabled || el.readOnly) return;
      const start = el.selectionStart;
      const end = el.selectionEnd;
      if (event.inputType === 'insertFromDrop' || event.inputType === 'insertReplacementText') {
        const data = event.data ?? event.dataTransfer?.getData('text/plain');
        if (data != null) {
          const text = normalizeDecimalDigits(data.trim());
          const full = start === 0 && end === el.value.length;
          if (full ? !validFixedAmount(text, decimalSeparator, groupSeparator, groupSizes, scale)
                   : !/^\d+$/.test(text)) event.preventDefault();
        }
        return;
      }
      if (event.inputType === 'insertText' && event.data) {
        const digits = normalizeDecimalDigits(event.data);
        if (!/^\d+$/.test(digits) && !(digits === '-' && start === 0 && !el.value.slice(end).includes('-')))
          event.preventDefault();
        return;
      }
      if (!event.cancelable || start !== end || scale === 0) return;
      const point = el.value.indexOf(decimalSeparator);
      if (point < 0) return;
      const after = point + decimalSeparator.length;
      // WebKit computes the native deletion range before beforeinput.
      const backward = event.inputType === 'deleteContentBackward' && start === after && point > 0;
      const forward = event.inputType === 'deleteContentForward' && start === point && after < el.value.length;
      if (!backward && !forward) return;
      event.preventDefault();
      el.setRangeText('', backward ? point - 1 : point, forward ? after + 1 : after, 'start');
      el.dispatchEvent(new InputEvent('input', { bubbles: true, inputType: event.inputType }));
    };
    const onInput = function (event) {
      if (!autoDecimalSeparator || event.inputType === 'historyUndo' || event.inputType === 'historyRedo') return;
      // Non-cancelable autofill/drop can bypass beforeinput. Keep invalid
      // text intact for the .NET validator instead of extracting arbitrary digits.
      if ((event.inputType === 'insertFromDrop' || event.inputType === 'insertReplacementText') &&
          !validFixedAmount(normalizeDecimalDigits(el.value.trim()), decimalSeparator, groupSeparator, groupSizes, scale))
        return;
      const formatted = formatFixedDecimalInput(el.value, decimalSeparator, scale);
      if (el.value === formatted) return;
      // Preserve the number of digits to the right when the separator moves.
      const suffix = normalizeDecimalDigits(el.value.slice(el.selectionStart)).replace(/[^0-9]/g, '');
      let caret = formatted.length;
      for (let left = suffix.length; left > 0 && caret > 0;) {
        if (/[0-9]/.test(formatted[--caret])) left--;
      }
      el.value = formatted;
      try { el.setSelectionRange(caret, caret); } catch {}
    };

    el.addEventListener('keydown', onKeyDown);
    el.addEventListener('paste', onPaste);
    const releaseInput = listenCommittedInput(el, onInput);
    if (autoDecimalSeparator) el.addEventListener('beforeinput', beforeFixedEdit);
    const releaseHistory = autoDecimalSeparator ? trackFormattedEdits(el) : null;
    numericRegistry.set(el, { onKeyDown, onPaste, releaseInput, beforeFixedEdit, releaseHistory, onFocus, stopWatching });
    el.dataset.omniNumericReady = "true";
  };

  ns.numericDetach = function (el) {
    if (!el) return;
    const entry = numericRegistry.get(el);
    if (!entry) return;

    el.removeEventListener('keydown', entry.onKeyDown);
    el.removeEventListener('paste', entry.onPaste);
    el.removeEventListener('beforeinput', entry.beforeFixedEdit);
    el.removeEventListener('focus', entry.onFocus);
    el.removeEventListener('blur', entry.stopWatching);
    entry.stopWatching();
    entry.releaseHistory?.();
    entry.releaseInput();
    numericRegistry.delete(el);
    delete el.dataset.omniNumericReady;
  };


  // ——— Splitter ————————————————————————————————————————————————————————
  // Tiny helpers used by OmniSplitter for resize math + pointer capture.
  // We capture the pointer on the bar element on pointerdown so the bar
  // continues to receive pointermove events even after the cursor leaves
  // its bounding box — otherwise drag would feel "sticky" near pane edges.

  // Returns the splitter's inner dimension (px) for the active axis.
  // horizontal=true → width; false → height.
  ns.splitterMeasure = function (el, horizontal) {
    if (!el) return 0;
    try {
      const r = el.getBoundingClientRect();
      return horizontal ? r.width : r.height;
    } catch { return 0; }
  };

  // setPointerCapture on a specific bar (by id) so pointermove keeps firing
  // even when the cursor leaves the bar's bounding box during drag.
  ns.splitterCapture = function (barId, pointerId) {
    const el = document.getElementById(barId);
    if (el && el.setPointerCapture) {
      try { el.setPointerCapture(pointerId); } catch { /* ignore */ }
    }
  };

  ns.splitterRelease = function (barId, pointerId) {
    const el = document.getElementById(barId);
    if (el && el.releasePointerCapture) {
      try { el.releasePointerCapture(pointerId); } catch { /* ignore */ }
    }
  };

  // ——— Slider ——————————————————————————————————————————————————————————
  // Returns [left, width] of the slider track element so the C# drag handler
  // can convert clientX → percentage. The track is horizontal (width-based);
  // vertical sliders would need a height variant.
  ns.sliderMeasure = function (el) {
    if (!el) return [0, 0];
    try {
      const r = el.getBoundingClientRect();
      return [r.left, r.width];
    } catch { return [0, 0]; }
  };

  // ——— SwipeArea ———————————————————————————————————————————————————————
  // Blazor wires @onpointer* events via passive listeners by default, which
  // means preventDefault() inside the Blazor handler is silently ignored by
  // the browser (per the Passive Event Listeners spec). To actually block
  // page scroll during a vertical swipe, we need to attach NATIVE listeners
  // with { passive: false } that call preventDefault() unconditionally.
  // We keep them in a registry keyed by element id so detach is symmetric.
  const swipeAreaRegistry = new Map();

  ns.swipeAreaAttachPreventDefault = function (elId) {
    const el = document.getElementById(elId);
    if (!el) return;
    if (swipeAreaRegistry.has(elId)) return;        // already attached
    const stop = function (e) { e.preventDefault(); };
    const opts = { passive: false, capture: false };
    const events = ['pointerdown', 'pointerup', 'pointermove', 'pointercancel', 'pointerleave', 'touchmove'];
    for (const name of events) el.addEventListener(name, stop, opts);
    swipeAreaRegistry.set(elId, { stop, events });
  };

  ns.swipeAreaDetachPreventDefault = function (elId) {
    const entry = swipeAreaRegistry.get(elId);
    if (!entry) return;
    const el = document.getElementById(elId);
    if (el) {
      const opts = { passive: false, capture: false };
      for (const name of entry.events) el.removeEventListener(name, entry.stop, opts);
    }
    swipeAreaRegistry.delete(elId);
  };

  // ─── SwipeArea LiveTransform — 60fps drag bypassando Blazor SignalR ───────
  // Em Blazor Server, cada pointermove via Blazor faz round-trip SignalR — fica
  // laggy em redes lentas. Esse modo anexa listeners JS nativos que atualizam
  // transform:translate(x,y) DIRETO no DOM via CSS variable, sem invocar C#
  // por frame. O OnSwipeEnd do C# continua disparando normalmente no pointerup.
  //
  // Axes: 'x' | 'y' | 'both'. Direção/translate é POSITIVO no sentido natural
  // do arraste (dragging right = +X, dragging down = +Y) — diferente do
  // delta interno do MudBlazor que usa xDown - currentX (invertido).
  const liveTransformRegistry = new Map();

  ns.swipeAreaAttachLiveTransform = function (elId, axes) {
    const el = document.getElementById(elId);
    if (!el) return;
    if (liveTransformRegistry.has(elId)) ns.swipeAreaDetachLiveTransform(elId);

    let startX = 0, startY = 0;
    let dragging = false;
    let pointerId = -1;
    const wantX = axes === 'x' || axes === 'both';
    const wantY = axes === 'y' || axes === 'both';

    const onDown = (e) => {
      if (e.isPrimary === false) return;
      startX = e.clientX;
      startY = e.clientY;
      dragging = true;
      pointerId = e.pointerId;
      try { el.setPointerCapture(pointerId); } catch { }
      el.style.setProperty('--omni-sa-dragging', '1');
    };
    const onMove = (e) => {
      if (!dragging || e.pointerId !== pointerId) return;
      const dx = wantX ? (e.clientX - startX) : 0;
      const dy = wantY ? (e.clientY - startY) : 0;
      // Atualiza CSS var no próprio elemento — o CSS aplica transform via
      // var(--omni-sa-dx, 0px) / var(--omni-sa-dy, 0px).
      if (wantX) el.style.setProperty('--omni-sa-dx', dx + 'px');
      if (wantY) el.style.setProperty('--omni-sa-dy', dy + 'px');
    };
    const onUp = (e) => {
      if (!dragging || e.pointerId !== pointerId) return;
      dragging = false;
      try { el.releasePointerCapture(pointerId); } catch { }
      // Reseta transform — o consumidor C# vai receber OnSwipeEnd com delta
      // total e pode decidir manter posição (snap) atualizando seu próprio state.
      el.style.removeProperty('--omni-sa-dragging');
      el.style.removeProperty('--omni-sa-dx');
      el.style.removeProperty('--omni-sa-dy');
    };

    el.addEventListener('pointerdown', onDown);
    el.addEventListener('pointermove', onMove);
    el.addEventListener('pointerup', onUp);
    el.addEventListener('pointercancel', onUp);
    liveTransformRegistry.set(elId, { onDown, onMove, onUp });
  };

  ns.swipeAreaDetachLiveTransform = function (elId) {
    const entry = liveTransformRegistry.get(elId);
    if (!entry) return;
    const el = document.getElementById(elId);
    if (el) {
      el.removeEventListener('pointerdown', entry.onDown);
      el.removeEventListener('pointermove', entry.onMove);
      el.removeEventListener('pointerup', entry.onUp);
      el.removeEventListener('pointercancel', entry.onUp);
      el.style.removeProperty('--omni-sa-dragging');
      el.style.removeProperty('--omni-sa-dx');
      el.style.removeProperty('--omni-sa-dy');
    }
    liveTransformRegistry.delete(elId);
  };

  // ─── Security code (OTP/PIN cells) ────────────────────────────────────
  ns.securityCodeInit = function (container, dotnetRef, isNumeric) {
    if (!container) return;
    var inputs = [].slice.call(container.querySelectorAll('.omni-seccode-input'));
    function report() {
      var v = inputs.map(function (i) { return i.value; }).join('');
      try { dotnetRef.invokeMethodAsync('OnCodeChanged', v); } catch (e) { }
    }
    inputs.forEach(function (inp, idx) {
      inp.__omniInput = function () {
        var v = inp.value;
        if (v.length > 1) v = v.slice(-1);           // keep only the last typed char
        if (isNumeric && v && !/[0-9]/.test(v)) v = ''; // reject non-digits
        inp.value = v;
        report();
        if (v && idx < inputs.length - 1) inputs[idx + 1].focus();
      };
      inp.__omniKeydown = function (e) {
        if (e.key === 'Backspace' && inp.value === '' && idx > 0) {
          e.preventDefault();
          inputs[idx - 1].focus();
          inputs[idx - 1].value = '';
          report();
        } else if (e.key === 'ArrowLeft' && idx > 0) {
          e.preventDefault(); inputs[idx - 1].focus();
        } else if (e.key === 'ArrowRight' && idx < inputs.length - 1) {
          e.preventDefault(); inputs[idx + 1].focus();
        }
      };
      inp.__omniPaste = function (e) {
        e.preventDefault();
        var data = ((e.clipboardData || window.clipboardData).getData('text') || '');
        for (var i = 0; i < inputs.length && i < data.length; i++) {
          var ch = data[i];
          inputs[i].value = (isNumeric && !/[0-9]/.test(ch)) ? '' : ch;
        }
        report();
        var last = Math.min(data.length, inputs.length) - 1;
        if (last >= 0) inputs[Math.min(last, inputs.length - 1)].focus();
      };
      inp.addEventListener('input', inp.__omniInput);
      inp.addEventListener('keydown', inp.__omniKeydown);
      inp.addEventListener('paste', inp.__omniPaste);
    });
  };
  ns.securityCodeSet = function (container, value) {
    if (!container) return;
    value = value || '';
    [].slice.call(container.querySelectorAll('.omni-seccode-input'))
      .forEach(function (inp, i) { inp.value = value[i] || ''; });
  };
  ns.securityCodeFocus = function (container) {
    if (!container) return;
    var first = container.querySelector('.omni-seccode-input:not([disabled])');
    if (first) first.focus();
  };
  ns.securityCodeDestroy = function (container) {
    if (!container) return;
    [].slice.call(container.querySelectorAll('.omni-seccode-input')).forEach(function (inp) {
      if (inp.__omniInput) inp.removeEventListener('input', inp.__omniInput);
      if (inp.__omniKeydown) inp.removeEventListener('keydown', inp.__omniKeydown);
      if (inp.__omniPaste) inp.removeEventListener('paste', inp.__omniPaste);
    });
  };

ns.mountDateEditor = function (input) {
  const release = listenCommittedInput(input);
  const onKeyDown = event => {
    if (event.defaultPrevented || event.isComposing || input.disabled || input.readOnly ||
        input.getAttribute('aria-expanded') !== 'true') return;
    if (event.key === 'Enter') event.preventDefault();
    if (event.key !== 'ArrowDown' || event.ctrlKey || event.metaKey || event.shiftKey) return;
    const popup = document.getElementById(input.getAttribute('aria-controls'));
    const grid = popup?.querySelector('.omni-calendar-grid');
    if (grid) {
      event.preventDefault();
      grid.focus({ preventScroll: true });
    }
  };
  input.addEventListener('keydown', onKeyDown);
  input.dataset.omniDateReady = 'true';
  return {
    dispose() {
      release();
      input.removeEventListener('keydown', onKeyDown);
      delete input.dataset.omniDateReady;
    }
  };
};

// Decide on the current key before Blazor dispatch. A render after ArrowDown must never block Tab.
ns.mountCalendarKeys = function (grid) {
  if (!grid) return null;
  const keys = new Set(['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'Home', 'End',
    'PageUp', 'PageDown', 'Enter', ' ', 'Spacebar']);
  const onKey = e => {
    if (!e.isComposing && !e.altKey && !e.ctrlKey && !e.metaKey && keys.has(e.key)) e.preventDefault();
  };
  grid.addEventListener('keydown', onKey);
  return { dispose: () => grid.removeEventListener('keydown', onKey) };
};

// Native scrolling must be suppressed on the current key, before the server round trip.
ns.mountChoiceKeys = function (root) {
  if (!root) return null;
  const list = root.getAttribute('role') === 'listbox';
  const ownsShortcut = list && root.matches('[aria-multiselectable=true]:not([aria-keyshortcuts])');
  const canToggleAll = () => list &&
    root.matches('[aria-multiselectable=true]:not([aria-disabled=true]):not([aria-readonly=true])');
  const trigger = () => root.querySelector('.omni-multiselect-trigger');
  // The server may have already received a key before this module attached.
  let awaitingFocus = !list && document.activeElement === trigger();

  let virtualIndex;
  let seeking = false;
  function syncFocus() {
    if (list) {
      if (ownsShortcut) {
        if (canToggleAll()) root.setAttribute('aria-keyshortcuts', 'Control+A Meta+A');
        else root.removeAttribute('aria-keyshortcuts');
      }
      const index = root.dataset.virtualActive;
      if (index !== undefined) {
        const row = Number(index);
        const option = row < 0 ? null : root.querySelector('[aria-posinset="' + (row + 1) + '"]');
        if (option) {
          if (root.getAttribute('aria-activedescendant') !== option.id)
            root.setAttribute('aria-activedescendant', option.id);
        } else root.removeAttribute('aria-activedescendant');
        if (index !== virtualIndex) {
          virtualIndex = index;
          seeking = row >= 0;
        }
        if (!seeking) return;
        if (!option) {
          root.scrollTop = row * Number(root.dataset.rowHeight);
          return;
        }
        seeking = false;
      } else if (virtualIndex !== undefined) {
        virtualIndex = undefined;
        if (!root.querySelector('.omni-listbox-item-focused')) root.removeAttribute('aria-activedescendant');
      }
      const id = root.getAttribute('aria-activedescendant');
      const active = id && document.getElementById(id);
      if (!active || !root.contains(active)) return;
      const item = active.getBoundingClientRect();
      const box = root.getBoundingClientRect();
      const style = getComputedStyle(root);
      const top = box.top + root.clientTop + parseFloat(style.paddingTop);
      const bottom = box.top + root.clientTop + root.clientHeight - parseFloat(style.paddingBottom);
      if (item.top < top) root.scrollTop -= Math.ceil(top - item.top);
      else if (item.bottom > bottom) root.scrollTop += Math.ceil(item.bottom - bottom);
      return;
    }
    if (!awaitingFocus) return;
    const next = root.querySelector('.omni-multiselect-search input, [role="listbox"], [role="alert"] button');
    if (!next) return;
    // The panel can arrive before its top-layer registration on Blazor Server.
    // Keep the keyboard request pending until the popover attribute mutation.
    if (root.hasAttribute('data-omni-top-layer') && CSS.supports('selector(:popover-open)') &&
        !next.closest(':popover-open')) return;
    awaitingFocus = false;
    if (document.activeElement === trigger()) next.focus({ preventScroll: true });
  }

  function onKey(event) {
    if (event.altKey || event.isComposing) return;
    const key = event.key;
    if (event.ctrlKey || event.metaKey) {
      if (event.target === root && !event.shiftKey && (key === 'a' || key === 'A') && canToggleAll()) {
        event.preventDefault();
      }
      return;
    }
    if (list) {
      if (event.target === root && ['ArrowUp', 'ArrowDown', 'Home', 'End', ' ', 'Enter'].includes(key)) {
        event.preventDefault();
        // Repeating a boundary key after scrolling may leave the active ID unchanged.
        if (key !== ' ' && key !== 'Enter') {
          if (virtualIndex !== undefined) seeking = true;
          syncFocus();
        }
      }
      return;
    }
    if (key === 'Escape' || key === 'Tab') awaitingFocus = false;
    if (event.target === trigger() && ['Enter', ' ', 'ArrowDown'].includes(key)) {
      if (event.target.matches('[aria-disabled=true], [aria-readonly=true]')) return;
      event.preventDefault();
      // This handler synthesizes the click. Do not also send the fallback key to Blazor.
      event.stopPropagation();
      if (event.repeat) return;
      awaitingFocus = true;
      if (event.target.getAttribute('aria-expanded') !== 'true') event.target.click();
      else syncFocus();
    } else if (key === 'ArrowDown' && event.target.matches('.omni-multiselect-search input')) {
      const options = root.querySelector('[role="listbox"]');
      if (options) {
        event.preventDefault();
        options.focus({ preventScroll: true });
      }
    }
  }

  const observer = new MutationObserver(syncFocus);
  observer.observe(root, list
    ? { childList: true, attributes: true, attributeFilter: ['aria-activedescendant', 'aria-disabled', 'aria-readonly', 'data-virtual-active'] }
    : { childList: true, subtree: true, attributes: true, attributeFilter: ['popover'] });
  root.addEventListener('keydown', onKey);
  if (list) root.addEventListener('scroll', requestNextPage, { passive: true });
  if (list || awaitingFocus) syncFocus();
  return {
    dispose() {
      observer.disconnect();
      if (list) root.removeEventListener('scroll', requestNextPage);
      if (ownsShortcut) root.removeAttribute('aria-keyshortcuts');
      root.removeEventListener('keydown', onKey);
    }
  };
};

export function invoke(identifier, args) {
  return invokeApi(ns, identifier, args);
}
