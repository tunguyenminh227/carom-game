// Minimal offline renderer for .dc.html: runs renderVals() once, expands sc-for / sc-if / {{ }}.
import fs from 'fs';
const [,, src, out] = process.argv;
const s = fs.readFileSync(src, 'utf8');
const helm = (s.match(/<helmet>([\s\S]*?)<\/helmet>/) || [,''])[1];
let body = s.match(/<\/helmet>([\s\S]*?)<\/x-dc>/)[1];
const scr = s.match(/<script type="text\/x-dc"[^>]*>([\s\S]*?)<\/script>/);
let vals = {};
if (scr) {
  class DCLogic { constructor(){ this.state = {}; this.props = {}; } setState(){} }
  const Component = new Function('DCLogic', scr[1] + '\nreturn Component;')(DCLogic);
  const c = new Component(); c.state = Object.assign(c.state || {}, JSON.parse(process.env.DC_STATE || '{}'));
  vals = c.renderVals() || {};
}
const get = (scope, path) => path.split('.').reduce((o, k) => (o == null ? undefined : o[k]), scope);
const esc = v => String(v).replace(/&/g,'&amp;').replace(/"/g,'&quot;').replace(/</g,'&lt;');
function expand(tpl, scope) {
  // innermost-first handling via a balanced scan for sc-for / sc-if
  let outStr = '', i = 0;
  const re = /<(sc-for|sc-if)\b([^>]*)>/g;
  while (true) {
    re.lastIndex = i; const m = re.exec(tpl);
    if (!m) { outStr += tpl.slice(i); break; }
    outStr += tpl.slice(i, m.index);
    const tag = m[1]; let depth = 1, j = re.lastIndex;
    const any = new RegExp(`<(/?)${tag}\\b[^>]*>`, 'g');
    let inner0 = j, end;
    while (depth) { any.lastIndex = j; const n = any.exec(tpl); if (!n) throw new Error('unbalanced '+tag);
      depth += n[1] ? -1 : 1; j = any.lastIndex; if (!depth) end = n.index; }
    const inner = tpl.slice(inner0, end);
    const attr = (k) => (m[2].match(new RegExp(`${k}="\\{\\{\\s*([^}]+?)\\s*\\}\\}"`)) || [])[1];
    if (tag === 'sc-for') {
      const list = get(scope, attr('list')) || []; const as = (m[2].match(/as="([^"]+)"/) || [])[1];
      for (const it of list) outStr += expand(inner, { ...scope, [as]: it });
    } else {
      if (get(scope, attr('value'))) outStr += expand(inner, scope);
    }
    i = j;
  }
  return outStr.replace(/\{\{\s*([^}]+?)\s*\}\}/g, (_, p) => {
    const v = get(scope, p); return (v == null || typeof v === 'function') ? '' : esc(v);
  });
}
body = expand(body, vals);
fs.writeFileSync(out, `<!doctype html><html><head><meta charset="utf-8">${helm}</head><body style="margin:0">${body}</body></html>`);
