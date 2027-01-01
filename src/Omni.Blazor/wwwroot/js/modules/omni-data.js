import { sanitizeHtml as omniSanitizeEditorHtml, sanitizeUrl } from './omni-html-sanitizer.js';
// Omni.Blazor data component and rich editor services — lazily imported ECMAScript module.
import { invokeApi } from './omni-module.js';

const ns = {};
let cancelGesture = null;

// Cancel only the current navigation key. A render after ArrowDown is too late
// to suppress scrolling and must never prevent the next Tab.
ns.mountTreeKeys = function (root) {
  const onKey = event => {
    if (event.altKey || event.ctrlKey || event.metaKey || event.isComposing ||
        event.target.getAttribute('role') !== 'treeitem') return;
    if (['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End', ' ', 'Enter'].includes(event.key))
      event.preventDefault();
  };
  root.addEventListener('keydown', onKey);
  return { dispose: () => root.removeEventListener('keydown', onKey) };
};

ns.resetTreeScroll = function (root) {
  const viewport = root.querySelector('.omni-tree-grid-scroller');
  if (viewport) viewport.scrollTop = 0;
};

ns.measureTreeColumn = function (root, id) {
  const header = Array.from(root.querySelectorAll('th[data-tree-title]'))
    .find(cell => cell.dataset.treeTitle === id);
  return measureGridColumn(root, header);
};

const pendingIssueFocus = new WeakMap();

ns.gridFocusIssue = function (host, row, column, offset, height) {
  if (!host?.isConnected) return;
  const selector = 'td[data-range-row="' + row + '"][data-range-column="' + column + '"]';
  pendingIssueFocus.delete(host);
  const target = host.querySelector(selector);
  if (!target) {
    pendingIssueFocus.set(host, selector);
    host.scrollLeft = getComputedStyle(host).direction === 'rtl' ? -offset : offset;
    if (height > 0) host.scrollTop = row * height;
    host.focus({ preventScroll: true });
    return;
  }
  target.scrollIntoView({ block: 'center', inline: 'center' });
  target.focus({ preventScroll: true });
};

ns.measureDataColumn = function (root, index) {
  const header = root.querySelector('th[data-grid-index="' + index + '"]');
  return measureGridColumn(root, header);
};

function measureGridColumn(root, header) {
  if (!header) return 0;
  const cells = [header, ...Array.from(header.closest('table').tBodies[0].rows)
    .map(row => row.cells[header.cellIndex]).filter(cell => cell && cell.colSpan === 1)];
  const probe = document.createElement('div');
  probe.style.cssText = 'position:fixed;visibility:hidden;pointer-events:none;width:max-content;white-space:nowrap';
  root.append(probe);
  try {
    let width = 0;
    for (const cell of cells) {
      const style = getComputedStyle(cell);
      probe.style.font = style.font;
      probe.textContent = cell.textContent.trim();
      const indent = parseFloat(style.paddingLeft) + parseFloat(style.paddingRight);
      width = Math.max(width, probe.offsetWidth + indent + 36);
    }
    return Math.ceil(width);
  } finally {
    probe.remove();
  }
}

ns.focusTreeRow = function (root, index) {
  const row = root.querySelector(`tr[data-tree-index="${index}"]`);
  if (!row) return;
  row.scrollIntoView({ block: 'nearest', behavior: 'instant' });
  row.focus({ preventScroll: true });
};

function mountTreeGestures(root, receiver) {
  let active = null;
  const events = new AbortController();
  const options = { signal: events.signal };
  const reset = () => {
    const drag = active;
    if (!drag) return;
    active = null;
    drag.target?.removeAttribute('data-tree-target');
    drag.handle.removeAttribute('data-dragging');
    drag.handle.style.removeProperty('transform');
    if (root.hasPointerCapture(drag.id)) root.releasePointerCapture(drag.id);
    document.removeEventListener('keydown', escape, true);
  };
  const escape = event => { if (event.key === 'Escape') reset(); };
  const hit = (drag, event) => {
    const target = document.elementFromPoint(event.clientX, event.clientY)?.closest(drag.selector);
    return target?.closest('.omni-tree-grid') === root ? target : null;
  };
  root.addEventListener('pointerdown', event => {
    const handle = event.target.closest('[data-tree-drag]');
    if (!handle || active || !event.isPrimary || event.button !== 0 || handle.closest('.omni-tree-grid') !== root) return;
    const mode = handle.dataset.treeDrag;
    const selector = mode === 'parent' ? 'tr[data-tree-version]' : 'th[data-tree-title]';
    const source = handle.closest(selector);
    if (!source) return;
    event.preventDefault();
    root.setPointerCapture(event.pointerId);
    active = { id: event.pointerId, mode, handle, selector, source, x: event.clientX,
      version: source.dataset.treeVersion, index: source.dataset.treeIndex,
      title: source.dataset.treeTitle, width: source.getBoundingClientRect().width,
      direction: getComputedStyle(source).direction === 'rtl' ? -1 : 1 };
    document.addEventListener('keydown', escape, true);
  }, options);
  root.addEventListener('pointermove', event => {
    const drag = active;
    if (!drag || event.pointerId !== drag.id) return;
    if (!drag.source.isConnected) return reset();
    const dx = event.clientX - drag.x;
    drag.handle.setAttribute('data-dragging', '');
    if (drag.mode === 'width') {
      drag.handle.style.transform = `translateX(${dx}px)`;
      return;
    }
    drag.target?.removeAttribute('data-tree-target');
    drag.target = hit(drag, event);
    if (drag.target !== drag.source) drag.target?.setAttribute('data-tree-target', '');
  }, options);
  root.addEventListener('pointerup', event => {
    const drag = active;
    if (!drag || event.pointerId !== drag.id) return;
    const target = hit(drag, event);
    reset();
    if (!drag.source.isConnected || drag.source.dataset.treeTitle !== drag.title) return;
    const dx = event.clientX - drag.x;
    if (drag.mode === 'width') {
      if (Math.abs(dx) >= 3)
        notifyReceiver(receiver, 'ApplyTreeColumnGesture', drag.title, null, Math.round(drag.width + dx * drag.direction));
    } else if (target && target !== drag.source) {
      if (drag.mode === 'order')
        notifyReceiver(receiver, 'ApplyTreeColumnGesture', drag.title, target.dataset.treeTitle, 0);
      else if (drag.version === target.dataset.treeVersion && drag.index === drag.source.dataset.treeIndex)
        notifyReceiver(receiver, 'DropTreeRowAsync', Number(drag.index), Number(target.dataset.treeIndex), Number(drag.version));
    }
  }, options);
  for (const type of ['pointercancel', 'lostpointercapture'])
    root.addEventListener(type, event => { if (event.pointerId === active?.id) reset(); }, options);
  return () => { reset(); events.abort(); };
}

ns.mountTreeGridKeys = function (root, receiver) {
  const disposeGestures = mountTreeGestures(root, receiver);
  const viewport = root.querySelector('.omni-tree-grid-scroller');
  let frame = 0;
  let pendingRevision;
  let sentRevision;
  let sentFirst;
  const onScroll = () => {
    if (!viewport.dataset.rowHeight) return;
    // A keyboard move may replace the window between two scrolls in one frame.
    pendingRevision = viewport.dataset.treeWindow;
    if (frame) return;
    frame = requestAnimationFrame(() => {
      frame = 0;
      const height = Number(viewport.dataset.rowHeight);
      if (!height || pendingRevision !== viewport.dataset.treeWindow) return;
      const first = Math.max(0, Math.floor(viewport.scrollTop / height));
      if (sentRevision === pendingRevision && sentFirst === first) return;
      sentRevision = pendingRevision;
      sentFirst = first;
      notifyReceiver(receiver, 'ApplyTreeScroll', first, Number(pendingRevision));
    });
  };
  viewport?.addEventListener('scroll', onScroll, { passive: true });
  const onKey = event => {
    const row = event.target;
    if (event.altKey || event.ctrlKey || event.metaKey || event.isComposing ||
        !row.matches('tr.omni-tree-grid-row') || row.closest('.omni-tree-grid') !== root) return;
    const key = event.key;
    if (!['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End', ' ', 'Enter'].includes(key)) return;
    event.preventDefault();
    if (viewport?.dataset.rowHeight || key === ' ' || key === 'Enter') return;
    const level = Number(row.getAttribute('aria-level'));
    const expanded = row.getAttribute('aria-expanded') === 'true';
    if ((key === 'ArrowRight' && !expanded) || (key === 'ArrowLeft' && expanded)) return;
    event.stopPropagation();
    const next = key === 'ArrowDown' || key === 'ArrowRight';
    let target = key === 'Home' ? row.parentElement.firstElementChild :
      key === 'End' ? row.parentElement.lastElementChild : next ? row.nextElementSibling : row.previousElementSibling;
    while (target) {
      if (target.matches('tr.omni-tree-grid-row') &&
          (key !== 'ArrowLeft' || Number(target.getAttribute('aria-level')) < level)) break;
      target = next || key === 'Home' ? target.nextElementSibling : target.previousElementSibling;
    }
    if (!target || (key === 'ArrowRight' && Number(target.getAttribute('aria-level')) !== level + 1)) return;
    target.focus();
  };
  root.addEventListener('keydown', onKey);
  return { dispose: () => {
    root.removeEventListener('keydown', onKey);
    disposeGestures();
    viewport?.removeEventListener('scroll', onScroll);
    cancelAnimationFrame(frame);
  } };
};

function notifyReceiver(receiver, method, ...args) {
  try {
    Promise.resolve(receiver.invokeMethodAsync(method, ...args)).catch(error => console.error('Omni data callback failed:', method, error));
  } catch (error) { console.error('Omni data callback failed:', method, error); }
}


  // ─── DataGrid column resize ───────────────────────────────────────────
  // Mirrors Radzen's mechanism: the header handle's mousedown calls into C#,
  // which calls this. We grab the <col> for the column, then live-update its
  // width on mousemove and report the final width back on mouseup. Width lives
  // on a single <col> element (via <colgroup>), so one node changes per frame
  // instead of every cell.
  ns.gridStartColumnResize = function (colId, dotnetRef, index, startClientX, minWidth) {
    cancelGesture?.();
    const col = document.getElementById(colId);
    if (!col) return;
    const originalWidth = col.style.width;
    const startWidth = col.getBoundingClientRect().width;
    const min = minWidth || 40;
    let lastWidth = startWidth;
    let finished = false;
    const originalCursor = document.body.style.cursor;
    const observer = new MutationObserver(() => { if (!col.isConnected) finish(false); });

    const move = (e) => {
      lastWidth = Math.max(min, startWidth + (e.clientX - startClientX));
      col.style.width = lastWidth + 'px';
    };
    const finish = (commit) => {
      if (finished) return;
      finished = true;
      observer.disconnect();
      document.removeEventListener('mousemove', move);
      document.removeEventListener('mouseup', up);
      window.removeEventListener('blur', cancel);
      document.body.style.cursor = originalCursor;
      document.body.classList.remove('omni-grid-resizing');
      cancelGesture = null;
      if (!commit) col.style.width = originalWidth;
      else if (col.isConnected) notifyReceiver(dotnetRef, 'OnColumnResized', index, Math.round(lastWidth));
    };
    const up = () => finish(true);
    const cancel = () => finish(false);
    cancelGesture = cancel;

    document.body.style.cursor = 'col-resize';
    document.body.classList.add('omni-grid-resizing');
    document.addEventListener('mousemove', move);
    document.addEventListener('mouseup', up);
    window.addEventListener('blur', cancel);
    observer.observe(document.body, { childList: true, subtree: true });
  };

  // ─── DataGrid drag-to-group ───────────────────────────────────────────
  // Replaces the HTML5 Drag and Drop this gesture used before. Inside WebView2
  // hosts (MAUI and Photino on Windows) the native drag is routed through the
  // host's OLE drag loop and the page never receives the drop, so dragging a
  // header onto the group panel silently did nothing. Pointer events are plain
  // DOM events and behave the same in every host — and, unlike HTML5 DnD, they
  // also work with touch (the grip opts out of scrolling via touch-action).
  //
  // Same browser-owned shape as gridStartColumnResize above: JS owns the whole
  // gesture (ghost chip, panel highlight, hit-test) and .NET only hears about
  // the final drop. No per-move Blazor traffic — that matters on Server.
  ns.gridStartGroupDrag = function (panelId, dotnetRef, title) {
    cancelGesture?.();
    const panel = document.getElementById(panelId);
    if (!panel) return;

    // The panel cannot move while the pointer is held down (pointer scrolling
    // is suppressed by the gesture), so one rect up front is enough.
    const rect = panel.getBoundingClientRect();
    let over = false;
    let finished = false;
    const observer = new MutationObserver(() => { if (!panel.isConnected) finish(false); });

    // Ghost chip under the cursor so the user sees what they are carrying.
    const ghost = document.createElement('div');
    ghost.className = 'omni-grid-group-ghost';
    ghost.textContent = title || '';
    document.body.appendChild(ghost);

    const place = (e) => {
      ghost.style.transform = 'translate(' + (e.clientX + 14) + 'px,' + (e.clientY + 14) + 'px)';
      const hit = e.clientX >= rect.left && e.clientX <= rect.right &&
                  e.clientY >= rect.top && e.clientY <= rect.bottom;
      if (hit !== over) {
        over = hit;
        panel.classList.toggle('omni-grid-group-drop-over', hit);
      }
    };

    const finish = (commit) => {
      if (finished) return;
      finished = true;
      observer.disconnect();
      document.removeEventListener('pointermove', place);
      document.removeEventListener('pointerup', up);
      document.removeEventListener('pointercancel', cancel);
      window.removeEventListener('blur', cancel);
      ghost.remove();
      panel.classList.remove('omni-grid-group-drop-armed', 'omni-grid-group-drop-over');
      document.body.classList.remove('omni-grid-group-dragging');
      cancelGesture = null;
      if (commit && panel.isConnected) notifyReceiver(dotnetRef, 'OnGroupGripDropped');
    };
    const up = (e) => { place(e); finish(over); };
    const cancel = () => finish(false);
    cancelGesture = cancel;

    panel.classList.add('omni-grid-group-drop-armed');
    document.body.classList.add('omni-grid-group-dragging');
    document.addEventListener('pointermove', place);
    document.addEventListener('pointerup', up);
    document.addEventListener('pointercancel', cancel);
    window.addEventListener('blur', cancel);
    observer.observe(document.body, { childList: true, subtree: true });
  };

  // ─── DataGrid row keyboard navigation ────────────────────────────────
  // Blazor's preventDefault modifier is static for an event handler. The
  // grid must suppress only navigation keys (never Tab), so this small DOM
  // listener owns that browser-specific detail while .NET owns selection.
  ns.gridConfigureKeyboardNavigation = function (gridId, enabled) {
    const grid = document.getElementById(gridId);
    if (!grid) return;

    if (grid.__omniGridKeyboard) {
      grid.removeEventListener('keydown', grid.__omniGridKeyboard);
      delete grid.__omniGridKeyboard;
    }
    if (!enabled) return;

    grid.__omniGridKeyboard = function (event) {
      if (!(event.target instanceof Element) || event.isComposing || event.altKey || event.metaKey || event.ctrlKey) return;
      if (event.target.closest('input, textarea, select, button, a[href], [contenteditable]:not([contenteditable="false"]), [role="textbox"], [role="combobox"], [role="slider"], [role="spinbutton"]')) return;
      if (!event.target.closest('[data-omni-grid-row-index]')) return;
      if (event.key === 'ArrowDown' || event.key === 'ArrowUp'
          || event.key === 'Home' || event.key === 'End' || event.key === ' ') {
        event.preventDefault();
      }
    };
    grid.addEventListener('keydown', grid.__omniGridKeyboard);
  };

  const keyboardPositions = new WeakMap();
  ns.gridFocusRow = function (gridId, rowIndex) {
    const grid = document.getElementById(gridId);
    if (!grid) return;
    const row = grid.querySelector('[data-omni-grid-row-index="' + rowIndex + '"]');
    if (!row) return;
    row.focus({ preventScroll: true });
    row.scrollIntoView({ block: 'nearest', inline: 'nearest' });
    const host = row.closest('[data-remote-revision]');
    if (host) {
      const heading = host.querySelector(':scope > table > thead > tr:last-child > th');
      const overlap = heading?.getBoundingClientRect().bottom - row.getBoundingClientRect().top;
      if (overlap > 0) host.scrollTop -= Math.ceil(overlap);
      // Focus has already navigated to the exact logical record. Mapping the
      // resulting scroll through compressed spacers could skip several rows.
      keyboardPositions.set(host, { top: host.scrollTop, height: host.clientHeight });
    }
  };

  // ─── Gantt left-pane column resize ────────────────────────────────────
  // The pane (paneId) carries a CSS custom property per column (varName);
  // header AND body cells read it via var(), so updating the single property
  // resizes the whole column live. We also grow/shrink the pane's own width so
  // it keeps hugging its columns during the drag (no overflow into the
  // timeline). On mouseup the final width is reported to C#.
  var cancelGanttResize = null;
  ns.ganttStartColumnResize = function (paneId, headCellId, varName, dotnetRef, index, startClientX, minWidth) {
    var pane = document.getElementById(paneId);
    var cell = document.getElementById(headCellId);
    if (!pane || !cell) return;
    var startColWidth = cell.getBoundingClientRect().width;
    var startPaneWidth = pane.getBoundingClientRect().width;
    var min = minWidth || 60;
    var lastColWidth = startColWidth;

    var move = function (e) {
      lastColWidth = Math.max(min, startColWidth + (e.clientX - startClientX));
      var applied = lastColWidth - startColWidth; // clamped delta
      pane.style.setProperty(varName, lastColWidth + 'px');
      var newPane = startPaneWidth + applied;
      pane.style.width = newPane + 'px';
      pane.style.flexBasis = newPane + 'px';
    };
    var observer = new MutationObserver(function () {
      if (!pane.isConnected || !cell.isConnected) cancel();
    });
    function cancel() {
      observer.disconnect();
      document.removeEventListener('mousemove', move);
      document.removeEventListener('mouseup', up);
      window.removeEventListener('blur', cancel);
      document.body.style.cursor = previousCursor;
      document.body.classList.remove('omni-grid-resizing');
      cancelGanttResize = null;
    }
    function up() {
      cancel();
      if (!pane.isConnected || !cell.isConnected) return;
      dotnetRef.invokeMethodAsync('OnGanttColumnResized', index, Math.round(lastColWidth))
        .catch(function (error) {
          if (pane.isConnected && cell.isConnected) console.error(error);
        });
    }

    if (cancelGanttResize) cancelGanttResize();
    cancelGanttResize = cancel;
    var previousCursor = document.body.style.cursor;
    document.body.style.cursor = 'col-resize';
    document.body.classList.add('omni-grid-resizing');
    observer.observe(document.body, { childList: true, subtree: true });
    window.addEventListener('blur', cancel);
    document.addEventListener('mousemove', move);
    document.addEventListener('mouseup', up);
  };

  // ─── HTML editor (contenteditable WYSIWYG) ────────────────────────────
  // Engine built on document.execCommand (deprecated but universal). Sync to
  // .NET is the native `input` event for typing + the execCommand return value
  // for toolbar commands. Selection is stashed on the element so toolbar popups
  // that steal focus can restore it before running a command.
  function omniEditorState(ref) {
    var q = function (c) { try { return document.queryCommandState(c); } catch (e) { return false; } };
    var v = function (c) { try { return document.queryCommandValue(c); } catch (e) { return ''; } };
    var en = function (c) { try { return document.queryCommandEnabled(c); } catch (e) { return false; } };
    return {
      html: ref ? ref.innerHTML : null,
      bold: q('bold'), italic: q('italic'), underline: q('underline'), strikeThrough: q('strikeThrough'),
      justifyLeft: q('justifyLeft'), justifyCenter: q('justifyCenter'), justifyRight: q('justifyRight'),
      insertOrderedList: q('insertOrderedList'), insertUnorderedList: q('insertUnorderedList'),
      subscript: q('subscript'), superscript: q('superscript'),
      formatBlock: (v('formatBlock') || '').toLowerCase(),
      undo: en('undo'), redo: en('redo'), unlink: en('unlink')
    };
  }

  ns.htmlEditorCreate = function (ref, dotnetRef, shortcuts) {
    if (!ref) return;
    ns.htmlEditorDestroy(ref);
    let destroyed = false;
    var selTimer = null;
    const notify = (method, value) => {
      if (destroyed) return;
      try {
        Promise.resolve(dotnetRef.invokeMethodAsync(method, value)).catch(error => {
          if (!destroyed) console.error('OmniHtmlEditor callback failed:', method, error);
        });
      } catch (error) { if (!destroyed) console.error('OmniHtmlEditor callback failed:', method, error); }
    };
    ref.__omniDestroy = () => { destroyed = true; clearTimeout(selTimer); };
    ref.__omniInput = function () { notify('OnContentChanged', ref.innerHTML); };
    ref.__omniKeydown = function (e) {
      var key = '';
      if (e.ctrlKey || e.metaKey) key += 'Ctrl+';
      if (e.altKey) key += 'Alt+';
      if (e.shiftKey) key += 'Shift+';
      key += (e.code || '').replace('Key', '').replace('Digit', '').replace('Numpad', '');
      if ((ref.dataset.shortcuts?.split(' ') ?? shortcuts ?? []).includes(key)) {
        e.preventDefault();
        notify('OnShortcut', key);
      }
    };
    ref.__omniSel = function () {
      if (document.activeElement !== ref) return;
      if (selTimer) clearTimeout(selTimer);
      selTimer = setTimeout(function () {
        notify('OnSelectionChanged', omniEditorState(ref));
      }, 120);
    };
    ref.__omniPaste = function (e) {
      var dt = e.clipboardData;
      if (!dt) return;
      var html = dt.getData('text/html');
      if (html) {
        e.preventDefault();
        var s = html.indexOf('<!--StartFragment-->'), en = html.indexOf('<!--EndFragment-->');
        if (s > -1 && en > s) html = html.substring(s + 20, en);
        document.execCommand('insertHTML', false, omniSanitizeEditorHtml(html));
      }
    };
    ref.addEventListener('input', ref.__omniInput);
    ref.addEventListener('keydown', ref.__omniKeydown);
    ref.addEventListener('paste', ref.__omniPaste);
    document.addEventListener('selectionchange', ref.__omniSel);
    try { document.execCommand('styleWithCSS', false, true); } catch (e) { }
  };

  ns.htmlEditorExec = function (ref, name, value) {
    if (name.toLowerCase() === 'createlink') value = sanitizeUrl(value);
    if (name.toLowerCase() === 'insertimage') value = sanitizeUrl(value, true);
    if (name.toLowerCase() === 'inserthtml') value = omniSanitizeEditorHtml(value);
    if (ref && document.activeElement !== ref) ref.focus();
    try { document.execCommand(name, false, value); } catch (e) { }
    return omniEditorState(ref);
  };

  ns.htmlEditorState = function (ref) { return omniEditorState(ref); };
  ns.htmlEditorPrompt = function (message, defaultValue) { return window.prompt(message, defaultValue || ''); };

  // ─── Chat ─────────────────────────────────────────────────────────────
  ns.chatScrollToBottom = function (el) { if (el) el.scrollTop = el.scrollHeight; };
  ns.chatIsNearBottom = function (el, threshold) {
    if (!el) return true;
    return el.scrollHeight - el.scrollTop - el.clientHeight <= (threshold || 60);
  };
  // Enter sends (Shift+Enter inserts a newline). Clears the textarea synchronously
  // and reports the typed value so the value never lags behind a fast keystroke.
  ns.chatEnterToSend = function (ta, dotnetRef) {
    if (!ta) return;
    ns.chatDetach(ta);
    ta.__omniEnter = function (e) {
      if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) {
        e.preventDefault();
        var v = ta.value;
        ta.value = '';
        notifyReceiver(dotnetRef, 'OnEnterPressed', v);
      }
    };
    ta.addEventListener('keydown', ta.__omniEnter);
  };
  ns.chatDetach = function (ta) { if (ta && ta.__omniEnter) ta.removeEventListener('keydown', ta.__omniEnter); };


  ns.htmlEditorSetHtml = function (ref, html) {
    if (!ref) return;
    delete ref.__omniRange;
    ref.innerHTML = html == null ? '' : omniSanitizeEditorHtml(html);
  };
  ns.htmlEditorGetHtml = function (ref) { return ref ? ref.innerHTML : ''; };
  ns.htmlEditorFocus = function (ref) { if (ref) ref.focus(); };

  ns.htmlEditorSaveSelection = function (ref) {
    if (!ref) return;
    delete ref.__omniRange;
    var sel = getSelection();
    if (sel.rangeCount > 0) {
      var r = sel.getRangeAt(0);
      if (ref.contains(r.commonAncestorContainer)) ref.__omniRange = r.cloneRange();
    }
  };
  ns.htmlEditorRestoreSelection = function (ref) {
    if (!ref || !ref.__omniRange) return;
    var r = ref.__omniRange;
    delete ref.__omniRange;
    if (!ref.isConnected || !ref.contains(r.commonAncestorContainer)) return;
    ref.focus();
    var sel = getSelection();
    sel.removeAllRanges();
    sel.addRange(r);
  };

  ns.htmlEditorDestroy = function (ref) {
    if (!ref) return;
    ref.__omniDestroy?.();
    ref.removeEventListener('input', ref.__omniInput);
    ref.removeEventListener('keydown', ref.__omniKeydown);
    ref.removeEventListener('paste', ref.__omniPaste);
    document.removeEventListener('selectionchange', ref.__omniSel);
    for (const key of ['__omniInput', '__omniKeydown', '__omniPaste', '__omniSel', '__omniRange', '__omniDestroy']) delete ref[key];
  };

// Range events are confined to this scroller. Never intercept a nested editor.
const viewportBindings = new WeakMap();

ns.gridDetachViewport = function (host) {
  viewportBindings.get(host)?.();
};

ns.gridObserveViewport = function (host, receiver, generation, enabled) {
  if (!host) return;
  ns.gridDetachViewport(host);
  if (!enabled) return;
  const lifetime = new AbortController();
  const options = { signal: lifetime.signal };
  const remProbe = host.querySelector(':scope > [data-grid-rem]');
  let rem = 16, previousRem = -1;
  let frame = 0, previousLeft = -1, previousWidth = -1;
  let selected = null, dragging = false, filling = false, pointerX = 0, pointerY = 0;
  let editorNavigation = false;
  const editors = new MutationObserver(() => {
    if (pendingIssueFocus.get(host) && document.activeElement !== host) pendingIssueFocus.delete(host);
    if (document.activeElement === host && pendingIssueFocus.get(host)) {
      const target = host.querySelector(pendingIssueFocus.get(host));
      if (target) {
        pendingIssueFocus.delete(host);
        target.scrollIntoView({ block: 'center', inline: 'center' });
        target.focus({ preventScroll: true });
      }
    }
    if (editorNavigation && !host.querySelector('.omni-grid-cell-editor')) {
      editorNavigation = false;
      host.focus({ preventScroll: true });
    }
    const editor = host.querySelector('.omni-grid-cell-editor');
    if (editor && editor !== document.activeElement) {
      editor.focus({ preventScroll: true });
      editor.select();
    }
  });
  editors.observe(host, { childList: true, subtree: true });
  const heading = host.querySelector('thead');
  const headingSize = new ResizeObserver(() => {
    host.style.setProperty('--omni-grid-head-size', heading.offsetHeight + 'px');
  });
  if (heading) headingSize.observe(heading);
  const version = () => host.dataset.rangeVersion;
  const active = () => selected && selected.version === version();
  const restore = () => {
    pendingIssueFocus.delete(host);
    const d = host.dataset;
    selected = d.rangeEndRow == null ? null : {
      version: version(),
      range: { anchorRow: +d.rangeAnchorRow, anchorColumn: +d.rangeAnchorColumn,
               row: +d.rangeEndRow, column: +d.rangeEndColumn }
    };
  };
  restore();
  const selectionObserver = new MutationObserver(restore);
  selectionObserver.observe(host, { attributes: true, attributeFilter: [
    'data-range-anchor-row', 'data-range-anchor-column', 'data-range-end-row',
    'data-range-end-column', 'data-range-version'
  ] });
  const report = error => {
    if (!lifetime.signal.aborted) console.error('Grid interaction failed', error);
  };
  let sending = false, changed = false;
  const measure = async (retry = true) => {
    frame = 0;
    if (lifetime.signal.aborted || !host.dataset.windowColumns) return;
    const left = Math.round(Math.abs(host.scrollLeft)), width = host.clientWidth;
    if (left === previousLeft && width === previousWidth && rem === previousRem) return;
    previousRem = rem;
    previousLeft = left;
    previousWidth = width;
    sending = true;
    changed = false;
    try {
      if (remProbe) await receiver.invokeMethodAsync('GridViewportMeasured', generation, left, width, rem);
      else await receiver.invokeMethodAsync('GridViewportChanged', generation, left, width);
    } catch (error) {
      if (lifetime.signal.aborted) return;
      previousLeft = previousWidth = -1;
      // A new position gets its own attempt. Identical geometry gets only one retry.
      const moved = left !== Math.round(Math.abs(host.scrollLeft)) || width !== host.clientWidth;
      changed = false;
      if (frame) cancelAnimationFrame(frame);
      frame = 0;
      if (moved || retry) {
        frame = requestAnimationFrame(() => measure(moved));
      } else {
        report(error);
      }
    } finally {
      sending = false;
      if (changed && !frame && !lifetime.signal.aborted) void measure();
    }
  };
  // Keep vertical requests independent of slow horizontal updates. A later
  // scroll must reach the grid before the previous provider call completes.
  let rowFrame = 0, previousRows = '', revision = host.dataset.remoteRevision;
  let pinnedEnd = false, requestedTop = -1;
  const measureRows = () => {
    rowFrame = 0;
    const total = Number(host.dataset.remoteTotal);
    if (lifetime.signal.aborted || !total || !host.clientHeight) return;
    const focus = keyboardPositions.get(host);
    if (focus) {
      previousRows = '';
      pinnedEnd = false;
      if (focus.top === host.scrollTop && focus.height === host.clientHeight) return;
      keyboardPositions.delete(host);
    }
    // Showing the retry action shrinks the viewport. A resize alone must
    // never resubmit the failed request and remove the button under focus.
    if (host.dataset.remoteError && requestedTop === host.scrollTop) return;
    // An active editor may be taller than a normal row. Measure a sibling instead.
    const rows = host.querySelectorAll(':scope > table > tbody > tr[data-remote-index]');
    const heights = Array.from(rows).slice(0, 5).map(row => row.getBoundingClientRect().height);
    const height = heights.sort((a, b) => a - b)[Math.floor(heights.length / 2)];
    if (!height) return;
    const viewport = Math.max(1, host.clientHeight - (heading?.offsetHeight || 0));
    const visible = Math.max(1, Math.ceil(viewport / height));
    const extent = Math.max(1, host.scrollHeight - host.clientHeight);
    const fraction = Math.max(0, Math.min(1, host.scrollTop / extent));
    pinnedEnd = host.scrollTop >= extent - 1;
    const first = pinnedEnd ? Math.max(0, total - visible) : Math.floor(fraction * Math.max(0, total - visible));
    const key = [revision, first, visible, height, total].join(':');
    if (key === previousRows) return;
    requestedTop = host.scrollTop;
    previousRows = key;
    receiver.invokeMethodAsync('GridRowsChanged', generation, +revision, first, visible, height)
      .catch(error => { if (previousRows === key) previousRows = ''; report(error); });
  };
  const scheduleRows = () => {
    if (host.dataset.remoteRevision == null || rowFrame || lifetime.signal.aborted) return;
    rowFrame = requestAnimationFrame(measureRows);
  };
  const rowObserver = new MutationObserver(() => {
    if (revision !== host.dataset.remoteRevision) {
      keyboardPositions.delete(host);
      revision = host.dataset.remoteRevision;
      pinnedEnd = false;
      host.scrollTop = 0;
      previousRows = '';
    }
    scheduleRows();
  });
  if (revision != null) rowObserver.observe(host, {
    attributes: true, attributeFilter: ['data-remote-total', 'data-remote-revision']
  });
  // Editing and frozen columns can change measured row or header height.
  const tableSize = new ResizeObserver(() => {
    if (pinnedEnd) host.scrollTop = host.scrollHeight;
    scheduleRows();
  });
  if (revision != null && heading?.parentElement) tableSize.observe(heading.parentElement);
  const schedule = () => {
    scheduleRows();
    if (!host.dataset.windowColumns || frame) return;
    frame = requestAnimationFrame(() => {
      frame = 0;
      if (sending) changed = true;
      else void measure();
    });
  };
  const observer = new ResizeObserver(entries => {
    for (const entry of entries) {
      if (entry.target === remProbe && entry.contentRect.width > 0) rem = entry.contentRect.width;
    }
    schedule();
  });
  if (remProbe) observer.observe(remProbe);
  observer.observe(host);
  host.addEventListener('scroll', schedule, { passive: true, signal: lifetime.signal });
  const editor = 'input,textarea,select,button,a,[contenteditable=true],[role=combobox]';
  const cellAt = element => {
    if (!element || element.closest(editor) || element.closest('.omni-grid-scroller') !== host) return null;
    return element.closest('td[data-range-column]');
  };
  function choose(row, column, extend, append = false) {
    const id = version();
    if (id == null || row < 0 || row >= +host.dataset.rangeRows || column < 0 || column >= +host.dataset.rangeColumns) return;
    const anchor = extend && active() ? selected.range : { anchorRow: row, anchorColumn: column };
    const range = { anchorRow: anchor.anchorRow, anchorColumn: anchor.anchorColumn, row, column };
    if ((Math.abs(range.anchorRow - row) + 1) * (Math.abs(range.anchorColumn - column) + 1) > 10000) return;
    selected = { version: id, range };
    receiver.invokeMethodAsync('GridSelectCells', +id, range.anchorRow, range.anchorColumn, row, column, append).catch(report);
  }
  host.addEventListener('pointerdown', event => {
    if (event.button !== 0) return;
    const cell = cellAt(event.target);
    if (!cell) return;
    if (event.target.closest('.omni-grid-fill')) {
      filling = true;
      event.preventDefault();
      return;
    }
    pointerX = event.clientX;
    pointerY = event.clientY;
    dragging = event.pointerType === 'mouse';
    if (dragging) event.preventDefault();
    host.focus({ preventScroll: true });
    choose(+cell.dataset.rangeRow, +cell.dataset.rangeColumn, event.shiftKey, event.ctrlKey || event.metaKey);
  }, options);
  host.addEventListener('pointerover', event => {
    if (!dragging || !(event.buttons & 1) || !active()) return;
    if (event.clientX === pointerX && event.clientY === pointerY) return;
    pointerX = event.clientX;
    pointerY = event.clientY;
    const cell = cellAt(event.target);
    if (cell && !cell.contains(event.relatedTarget)) choose(+cell.dataset.rangeRow, +cell.dataset.rangeColumn, true);
  }, options);
  host.addEventListener('dblclick', event => {
    const cell = cellAt(event.target);
    if (cell && host.dataset.editCells) {
      receiver.invokeMethodAsync('GridBeginEdit', +version(), +cell.dataset.rangeRow, +cell.dataset.rangeColumn).catch(report);
    }
  }, options);
  host.addEventListener('pointerup', event => {
    const cell = cellAt(event.target);
    if (filling && cell && active()) {
      receiver.invokeMethodAsync('GridFill', +version(), +cell.dataset.rangeRow, +cell.dataset.rangeColumn).catch(report);
    }
  }, options);
  for (const type of ['pointerup', 'pointercancel', 'pointerleave']) {
    host.addEventListener(type, () => { dragging = filling = false; }, options);
  }
  host.addEventListener('keydown', event => {
    if (event.target === host && version() != null && !event.isComposing && !event.altKey && (event.ctrlKey || event.metaKey)) {
      const key = event.key.toLowerCase();
      const redo = key === 'y' || (key === 'z' && event.shiftKey);
      if ((redo && host.dataset.batchRedo) || (!redo && key === 'z' && host.dataset.batchUndo)) {
        event.preventDefault();
        receiver.invokeMethodAsync('GridHistory', +version(), redo).catch(report);
        return;
      }
    }
    if (host.dataset.sheetNavigation && event.target.matches('.omni-grid-cell-editor')) {
      editorNavigation = false;
      if (event.isComposing || event.altKey || event.ctrlKey || event.metaKey) return;
      if (event.key === 'Enter' || event.key === 'Escape') editorNavigation = true;
      if (event.key === 'Tab' && active()) {
        const { row, column } = selected.range;
        const next = column + (event.shiftKey ? -1 : 1);
        const cell = host.querySelector('td[data-range-row="' + row + '"][data-range-column="' + next + '"]');
        if (cell) {
          event.preventDefault();
          editorNavigation = true;
          cell.scrollIntoView({ block: 'nearest', inline: 'nearest' });
        }
      }
      return;
    }
    if (event.isComposing || event.altKey || event.target !== host || version() == null) return;
    const sheet = host.closest('[data-sheet-first-column]');
    if (sheet && active() && ['Home', 'End', 'PageUp', 'PageDown'].includes(event.key)) {
      const range = selected.range;
      const rows = +host.dataset.rangeRows;
      const columns = +host.dataset.rangeColumns;
      const first = +sheet.dataset.sheetFirstColumn;
      const height = host.querySelector('td[data-range-row]')?.getBoundingClientRect().height || 44;
      const page = Math.max(1, Math.floor((host.clientHeight - (heading?.offsetHeight || 0)) / height));
      let row = range.row;
      let column = range.column;
      if (event.key === 'Home' || event.key === 'End') {
        column = event.key === 'Home' ? first : columns - 1;
        if (event.ctrlKey || event.metaKey) row = event.key === 'Home' ? 0 : rows - 1;
      } else {
        if (event.ctrlKey || event.metaKey) return;
        row = Math.min(rows - 1, Math.max(0, row + (event.key === 'PageUp' ? -page : page)));
      }
      event.preventDefault();
      if (event.shiftKey && (Math.abs(range.anchorRow - row) + 1) * (Math.abs(range.anchorColumn - column) + 1) > 10000) return;
      choose(row, column, event.shiftKey);
      const cell = host.querySelector('td[data-range-row="' + row + '"][data-range-column="' + column + '"]');
      if (cell) cell.scrollIntoView({ block: 'nearest', inline: 'nearest' });
      if (event.key === 'Home') host.scrollLeft = 0;
      if (event.key === 'End') host.scrollLeft = getComputedStyle(host).direction === 'rtl' ? -host.scrollWidth : host.scrollWidth;
      if (row === 0) host.scrollTop = 0;
      else if (row === rows - 1) host.scrollTop = host.scrollHeight;
      else if (!cell) host.scrollTop += (row - range.row) * height;
      return;
    }
    if (event.ctrlKey || event.metaKey) return;
    if ((event.key === 'F2' || (host.dataset.sheetNavigation && event.key === 'Enter')) && active() && host.dataset.editCells) {
      event.preventDefault();
      receiver.invokeMethodAsync('GridBeginEdit', +version(), selected.range.row, selected.range.column).catch(report);
      return;
    }
    if (event.key === 'Escape' && active()) {
      selected = null;
      receiver.invokeMethodAsync('GridSelectCells', +version(), -1, -1, -1, -1, false).catch(report);
      return;
    }
    const delta = { ArrowLeft: [0, -1], ArrowRight: [0, 1], ArrowUp: [-1, 0], ArrowDown: [1, 0] }[event.key];
    if (!delta) return;
    event.preventDefault();
    const row = active() ? selected.range.row + delta[0] : 0;
    const firstColumn = sheet ? +sheet.dataset.sheetFirstColumn : 0;
    const column = active() ? Math.max(firstColumn, selected.range.column + delta[1]) : firstColumn;
    choose(row, column, event.shiftKey);
    const cell = host.querySelector('td[data-range-row="' + row + '"][data-range-column="' + column + '"]');
    if (cell) cell.scrollIntoView({ block: 'nearest', inline: 'nearest' });
    else host.scrollBy(delta[1] * host.clientWidth / 2, delta[0] * 44);
  }, options);
  host.addEventListener('copy', event => {
    if (event.target !== host || !active() || host.dataset.rangeText == null || !event.clipboardData) return;
    event.clipboardData.setData('text/plain', host.dataset.rangeText);
    event.preventDefault();
  }, options);
  host.addEventListener('cut', event => {
    const text = host.dataset.rangeText;
    if (event.target !== host || !active() || !text || !event.clipboardData || !host.dataset.rangePaste) return;
    event.clipboardData.setData('text/plain', text);
    event.preventDefault();
    receiver.invokeMethodAsync('GridCutCells', +version(), text).catch(report);
  }, options);
  host.addEventListener('paste', event => {
    if (event.target !== host || !active() || !event.clipboardData || !host.dataset.rangePaste) return;
    event.preventDefault();
    if (!event.clipboardData.types.includes('text/plain')) return;
    const text = event.clipboardData.getData('text/plain');
    receiver.invokeMethodAsync('GridPasteCells', +version(), text.length > 1048576 ? null : text).catch(report);
  }, options);
  viewportBindings.set(host, () => {
    lifetime.abort();
    observer.disconnect();
    selectionObserver.disconnect();
    editors.disconnect();
    headingSize.disconnect();
    rowObserver.disconnect();
    tableSize.disconnect();
    cancelAnimationFrame(rowFrame);
    cancelAnimationFrame(frame);
    keyboardPositions.delete(host);
    viewportBindings.delete(host);
  });
  schedule();
};

export function invoke(identifier, args) {
  return invokeApi(ns, identifier, args);
}
