// Runs inside every page/frame: flips the selected text, either from the
// user's own shortcut (stored in chrome.storage) or from the context menu / browser command.
(() => {
  if (globalThis.__shaqlebhaContent) return;
  globalThis.__shaqlebhaContent = true;

  const DEFAULT_HOTKEY = { ctrl: true, alt: true, shift: false, meta: false, code: 'KeyK' };
  let hotkey = DEFAULT_HOTKEY;
  let lastFlip = 0;

  try {
    chrome.storage.sync.get('hotkey', (r) => {
      if (r && r.hotkey && r.hotkey.code) hotkey = r.hotkey;
    });
    chrome.storage.onChanged.addListener((changes) => {
      if (changes.hotkey && changes.hotkey.newValue) hotkey = changes.hotkey.newValue;
    });
  } catch (e) { /* extension was reloaded: this old copy just stops listening */ }

  function deepActiveElement() {
    let el = document.activeElement;
    while (el && el.shadowRoot && el.shadowRoot.activeElement) el = el.shadowRoot.activeElement;
    return el;
  }

  function flipSelectionInPage() {
    if (Date.now() - lastFlip < 300) return true; // ignore a double trigger (shortcut + browser command)
    if (!document.hasFocus()) return false;
    const done = flipNow();
    if (done) lastFlip = Date.now();
    return done;
  }

  function flipNow() {
    const el = deepActiveElement();

    // Text inputs and textareas: replace only the selected part.
    if (el && (el.tagName === 'TEXTAREA' ||
        (el.tagName === 'INPUT' && /^(text|search|url|tel|password|)$/i.test(el.type || 'text')))) {
      const start = el.selectionStart, end = el.selectionEnd;
      if (start == null || start === end) return false;
      const flipped = Shaqlebha.flipText(el.value.slice(start, end));
      el.setRangeText(flipped, start, end, 'select');
      el.dispatchEvent(new Event('input', { bubbles: true }));
      el.dispatchEvent(new Event('change', { bubbles: true }));
      return true;
    }

    // Rich-text editors and ordinary page selections.
    const sel = window.getSelection();
    if (!sel || sel.isCollapsed || !sel.rangeCount) return false;
    const selected = sel.toString();
    if (!selected) return false;
    const flipped = Shaqlebha.flipText(selected);

    if (document.queryCommandSupported && document.queryCommandSupported('insertText')) {
      if (document.execCommand('insertText', false, flipped)) return true;
    }
    const range = sel.getRangeAt(0);
    range.deleteContents();
    range.insertNode(document.createTextNode(flipped));
    sel.removeAllRanges();
    return true;
  }

  // The shortcut is matched on the PHYSICAL key (event.code), so it works
  // the same whether the keyboard is currently Arabic or English.
  function matches(e, h) {
    return e.code === h.code &&
      e.ctrlKey === !!h.ctrl && e.altKey === !!h.alt &&
      e.shiftKey === !!h.shift && e.metaKey === !!h.meta;
  }

  document.addEventListener('keydown', (e) => {
    if (e.repeat || !hotkey || !e.isTrusted) return;
    if (!matches(e, hotkey)) return;
    if (flipSelectionInPage()) {
      e.preventDefault();
      e.stopPropagation();
    }
  }, true);

  try {
    chrome.runtime.onMessage.addListener((msg) => {
      if (msg && msg.type === 'flip-selection') flipSelectionInPage();
    });
  } catch (e) { /* see above */ }
})();
