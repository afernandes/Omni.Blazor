const scope = '.omni-vkb-scope';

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

  function activate(el) {
    if (!eligible(el)) return;
    field = el;
  }

  root.addEventListener('focusin', e => activate(e.target), options);
  panel.addEventListener('pointerdown', e => e.preventDefault(), options);
  activate(document.activeElement);
  return {
    dispose() {
      listeners.abort();
      field = null;
    }
  };
}
