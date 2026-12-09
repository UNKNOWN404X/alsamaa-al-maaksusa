// Shaqlebha converter: English QWERTY <-> Arabic 101 layout (same physical key).
// Same logic as the Windows app, so both give identical results.
(function (root) {
  const EN_KEYS = "`qwertyuiop[]asdfghjkl;'zxcvbnm,./";
  const AR_KEYS = [
    '\u0630', '\u0636', '\u0635', '\u062B', '\u0642', '\u0641', '\u063A', '\u0639', '\u0647', '\u062E', '\u062D',
    '\u062C', '\u062F', '\u0634', '\u0633', '\u064A', '\u0628', '\u0644', '\u0627', '\u062A', '\u0646', '\u0645',
    '\u0643', '\u0637', '\u0626', '\u0621', '\u0624', '\u0631', '\u0644\u0627', '\u0649', '\u0629', '\u0648',
    '\u0632', '\u0638'
  ];

  const EN_TO_AR = {};
  const AR_TO_EN = {};
  function add(en, ar) {
    EN_TO_AR[en] = ar;
    if (ar.length === 1 && !(ar in AR_TO_EN)) AR_TO_EN[ar] = en;
  }
  for (let i = 0; i < EN_KEYS.length; i++) add(EN_KEYS[i], AR_KEYS[i]);

  // Shifted keys of the Arabic 101 layout
  add('Q', '\u064E'); add('W', '\u064B'); add('E', '\u064F'); add('R', '\u064C');
  add('T', '\u0644\u0625'); add('Y', '\u0625'); add('U', '\u2018');
  add('I', '\u00F7'); add('O', '\u00D7'); add('P', '\u061B');
  add('A', '\u0650'); add('S', '\u064D'); add('D', ']'); add('F', '[');
  add('G', '\u0644\u0623'); add('H', '\u0623'); add('J', '\u0640');
  add('K', '\u060C'); add('L', '/');
  add('Z', '~'); add('X', '\u0652'); add('C', '}'); add('V', '{');
  add('B', '\u0644\u0622'); add('N', '\u0622'); add('M', '\u2019');
  add('<', ','); add('>', '.'); add('?', '\u061F');
  add('{', '<'); add('}', '>'); add('~', '\u0651');

  // Arabic letters that sit on the English vowel keys a e i o u
  const VOWEL_KEYS = new Set(['\u0634', '\u062B', '\u0647', '\u062E', '\u0639']);

  function enToAr(text) {
    let out = '';
    for (const ch of text) {
      out += EN_TO_AR[ch] ?? EN_TO_AR[ch.toLowerCase()] ?? ch;
    }
    return out;
  }

  function arToEn(text) {
    let out = '';
    for (let i = 0; i < text.length; i++) {
      const c = text[i];
      if (c === '\u0644' && i + 1 < text.length) {
        const n = text[i + 1];
        if (n === '\u0625') { out += 'T'; i++; continue; }
        if (n === '\u0623') { out += 'G'; i++; continue; }
        if (n === '\u0622') { out += 'B'; i++; continue; }
        if (n === '\u0627') {
          // "la" is either the single key B, or the two keys G then H.
          // Key B is far more common in English ("be", "about", "book"),
          // so use it unless the context clearly says "gh" (light, night, high...).
          const prev = out.length ? out[out.length - 1] : '';
          const next = i + 2 < text.length ? text[i + 2] : '';
          const gh = next === '\u0641' || (prev === 'i' && !VOWEL_KEYS.has(next));
          out += gh ? 'gh' : 'b';
          i++;
          continue;
        }
      }
      out += AR_TO_EN[c] ?? c;
    }
    return out;
  }

  function flipText(text) {
    if (!text) return text;
    const arabic = (text.match(/[\u0600-\u06FF]/g) || []).length;
    const latin = (text.match(/[A-Za-z]/g) || []).length;
    if (arabic === 0 && latin === 0) return text;
    return arabic >= latin ? arToEn(text) : enToAr(text);
  }

  root.Shaqlebha = { flipText, enToAr, arToEn };
  if (typeof module !== 'undefined' && module.exports) module.exports = root.Shaqlebha;
})(typeof globalThis !== 'undefined' ? globalThis : this);
