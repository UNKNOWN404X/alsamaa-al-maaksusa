const DEFAULT_HOTKEY = { ctrl: true, alt: true, shift: false, meta: false, code: 'KeyK' };
const MODIFIER_CODES = /^(Control|Shift|Alt|Meta|OS|CapsLock|NumLock|ScrollLock|AltGraph)(Left|Right)?$/;

const $ = (id) => document.getElementById(id);
const input = $('in'), output = $('out');
let hotkey = DEFAULT_HOTKEY;
let recording = false;

// ---------- converter ----------
function update() {
  output.value = Shaqlebha.flipText(input.value);
  $('dir').textContent = isMostlyArabic(input.value) ? 'عربي → EN' : 'EN → عربي';
}
function isMostlyArabic(t) {
  const a = (t.match(/[\u0600-\u06FF]/g) || []).length;
  const l = (t.match(/[A-Za-z]/g) || []).length;
  return a >= l && a > 0;
}
input.addEventListener('input', update);
$('copy').addEventListener('click', async (e) => {
  if (!output.value) return;
  const btn = e.currentTarget;
  try { await navigator.clipboard.writeText(output.value); btn.textContent = 'اتنسخت ✓'; }
  catch (err) { output.select(); document.execCommand('copy'); btn.textContent = 'اتنسخت ✓'; }
  setTimeout(() => { btn.textContent = 'شقلبها وانسخ'; }, 1400);
});
$('clear').addEventListener('click', () => { input.value = ''; update(); input.focus(); });

// ---------- hotkey display ----------
function codeName(code) {
  if (/^Key[A-Z]$/.test(code)) return code.slice(3);
  if (/^Digit\d$/.test(code)) return code.slice(5);
  if (/^Numpad\d$/.test(code)) return 'Num' + code.slice(6);
  if (/^F\d{1,2}$/.test(code)) return code;
  const map = {
    Backquote: '`', Minus: '-', Equal: '=', BracketLeft: '[', BracketRight: ']', Backslash: '\\',
    Semicolon: ';', Quote: "'", Comma: ',', Period: '.', Slash: '/', Space: 'Space', Enter: 'Enter',
    Backspace: 'Backspace', Tab: 'Tab', Delete: 'Del', Insert: 'Ins', Home: 'Home', End: 'End',
    PageUp: 'PgUp', PageDown: 'PgDn', ArrowUp: '↑', ArrowDown: '↓', ArrowLeft: '←', ArrowRight: '→'
  };
  return map[code] || code;
}
function partsOf(h, withKey = true) {
  const p = [];
  if (h.ctrl) p.push('Ctrl');
  if (h.alt) p.push('Alt');
  if (h.shift) p.push('Shift');
  if (h.meta) p.push(navigator.platform.includes('Mac') ? 'Cmd' : 'Win');
  if (withKey && h.code) p.push(codeName(h.code));
  return p;
}
function renderChips(parts, ghost) {
  const box = $('chips');
  box.className = 'chips';
  box.innerHTML = '';
  const items = ghost ? [...parts, '?'] : parts;
  items.forEach((t, i) => {
    if (i) { const s = document.createElement('span'); s.className = 'plus'; s.textContent = '+'; box.appendChild(s); }
    const c = document.createElement('span');
    c.className = 'chip' + (ghost && i === items.length - 1 ? ' ghost' : '');
    c.textContent = t;
    box.appendChild(c);
  });
}
function showPrompt() {
  const box = $('chips');
  box.innerHTML = '';
  box.className = 'chips rec-prompt';
  box.dir = 'rtl';
  box.textContent = 'اضغط الاختصار الجديد...';
}
function msg(text, warn) {
  const m = $('hotkey-msg');
  m.textContent = text || '';
  m.className = 'msg' + (warn ? ' warn' : '');
}

// ---------- hotkey rules ----------
const BLOCKED_CTRL_ONLY = new Set(['KeyC', 'KeyV', 'KeyX', 'KeyZ', 'KeyY', 'KeyA', 'KeyS', 'KeyP', 'KeyF',
  'KeyW', 'KeyT', 'KeyN', 'KeyR', 'KeyL', 'KeyD', 'KeyQ']);
function check(h) {
  const fkey = /^F\d{1,2}$/.test(h.code);
  if (!(h.ctrl || h.alt || h.meta) && !fkey) return 'لازم Ctrl أو Alt مع الزرار (أو زرار F لوحده)';
  const mods = [h.ctrl, h.alt, h.shift, h.meta].filter(Boolean).length;
  if (mods > 2) return 'اختار مفتاحين تعديل بالكتير مع الزرار';
  if (h.ctrl && mods === 1 && BLOCKED_CTRL_ONLY.has(h.code)) return 'الاختصار ده بتاع المتصفح أو النسخ واللصق، اختار غيره';
  if (h.alt && mods === 1 && (h.code === 'F4' || h.code === 'Tab')) return 'الاختصار ده بتاع الويندوز، اختار غيره';
  return null;
}

// ---------- hotkey storage + recording ----------
function save(h) {
  hotkey = h;
  try { chrome.storage.sync.set({ hotkey: h }); } catch (e) { chrome.storage.local.set({ hotkey: h }); }
}
function startRecording() {
  recording = true;
  $('change').textContent = 'إلغاء';
  $('change').classList.remove('primary');
  showPrompt();
  msg('اضغط الاختصار اللي عايزه (Esc للإلغاء)');
}
function stopRecording(text) {
  recording = false;
  $('change').textContent = 'غيّر الاختصار';
  $('change').classList.add('primary');
  $('chips').dir = 'ltr';
  renderChips(partsOf(hotkey));
  msg(text || '', false);
}
$('change').addEventListener('click', () => (recording ? stopRecording('اتلغى تغيير الاختصار') : startRecording()));
$('reset').addEventListener('click', () => {
  if (recording) recording = false;
  save({ ...DEFAULT_HOTKEY });
  stopRecording('● رجع الاختصار الافتراضي');
});

document.addEventListener('keydown', (e) => {
  if (!recording) return;
  e.preventDefault();
  e.stopPropagation();
  const h = { ctrl: e.ctrlKey, alt: e.altKey, shift: e.shiftKey, meta: e.metaKey, code: e.code };
  if (e.code === 'Escape' && !h.ctrl && !h.alt && !h.shift && !h.meta) { stopRecording('اتلغى تغيير الاختصار'); return; }
  if (MODIFIER_CODES.test(e.code)) {            // only modifiers so far: show them live
    $('chips').className = 'chips'; $('chips').dir = 'ltr';
    renderChips(partsOf(h, false), true);
    return;
  }
  const problem = check(h);
  if (problem) { $('chips').className = 'chips'; $('chips').dir = 'ltr'; renderChips(partsOf(h)); msg(problem, true); return; }
  save(h);
  stopRecording('● اتغيّر الاختصار واتحفظ');
}, true);

// shortcut that works even when the page is not focused (managed by the browser itself)
$('browser-shortcuts').addEventListener('click', () => {
  const url = navigator.userAgent.includes('Edg/') ? 'edge://extensions/shortcuts' : 'chrome://extensions/shortcuts';
  chrome.tabs.create({ url });
});

// ---------- init ----------
function init() {
  chrome.storage.sync.get('hotkey', (r) => {
    if (r && r.hotkey && r.hotkey.code) hotkey = r.hotkey;
    renderChips(partsOf(hotkey));
  });
  input.value = '';
  update();
}
init();
