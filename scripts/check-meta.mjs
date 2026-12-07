// Kiểm tra mỗi file/thư mục đã add trong unity/Assets có .meta, và không có .meta thừa.
import { execFileSync } from 'node:child_process';

const root = 'unity/Assets/';
const files = execFileSync('git', ['ls-files', '-z', '--full-name', ':/unity/Assets'], { encoding: 'utf8' })
  .split('\0')
  .filter(Boolean);
// Unity bỏ qua tên bắt đầu bằng dấu chấm hoặc kết thúc bằng ~.
const ignored = (p) => p.slice(root.length).split('/').some((s) => s.startsWith('.') || s.endsWith('~'));

const metas = new Set();
const assets = new Set();
for (const f of files.filter((p) => !ignored(p))) {
  if (f.endsWith('.meta')) {
    metas.add(f.slice(0, -5));
    continue;
  }
  const parts = f.split('/');
  for (let i = 3; i <= parts.length; i++) assets.add(parts.slice(0, i).join('/'));
}

const missing = [...assets].filter((p) => !metas.has(p));
const orphan = [...metas].filter((p) => !assets.has(p));
for (const p of missing) console.error(`Thiếu .meta: ${p}`);
for (const p of orphan) console.error(`Thừa .meta (file đã xóa hoặc thư mục rỗng): ${p}.meta`);
if (missing.length || orphan.length) process.exit(1);
console.log(`File .meta hợp lệ (${assets.size} mục).`);
