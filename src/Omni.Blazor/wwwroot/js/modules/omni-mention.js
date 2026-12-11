const states = new WeakMap();

export function createMention(input, receiver) {
  destroyMention(input);
  if (!input) return;
  const controller = new AbortController();
  const state = { controller, open: false, disposed: false };
  states.set(input, state);
  const notify = (method, ...args) => {
    if (state.disposed) return;
    try {
      Promise.resolve(receiver.invokeMethodAsync(method, ...args)).catch(error => {
        if (!state.disposed) console.error('OmniMentionInput callback failed:', error);
      });
    } catch (error) { if (!state.disposed) console.error('OmniMentionInput callback failed:', error); }
  };
  input.addEventListener('input', event => {
    state.open = false;
    if (!event.isComposing) notify('OnMentionTextChanged', input.value, input.selectionStart);
  }, { signal: controller.signal });
  input.addEventListener('compositionend', () => notify('OnMentionTextChanged', input.value, input.selectionStart), { signal: controller.signal });
  input.addEventListener('keydown', event => {
    if (input.getAttribute('aria-expanded') !== 'true' || input.value !== input.getAttribute('data-omni-mention-query')
      || event.isComposing || event.ctrlKey || event.metaKey || event.altKey) return;
    if (['ArrowDown', 'ArrowUp', 'Enter', 'Tab', 'Escape'].includes(event.key)) {
      event.preventDefault();
      notify('OnMentionKey', event.key);
    }
  }, { signal: controller.signal });
  input.addEventListener('blur', () => { state.open = false; notify('OnMentionKey', 'Escape'); }, { signal: controller.signal });
}

export function setMentionOpen(input, open) { const state = states.get(input); if (state) state.open = open; }
export function replaceMention(input, expected, value, caret) {
  if (!input || input.value !== expected || input.disabled || input.readOnly) return false;
  input.value = value;
  input.focus();
  input.setSelectionRange(caret, caret);
  return true;
}
export function destroyMention(input) {
  const state = states.get(input);
  if (!state) return;
  state.disposed = true;
  state.controller.abort();
  states.delete(input);
}
