// Lấy thông tin mới từ GitHub và in tình trạng repo. Không sửa file đang làm.
import { spawnSync } from 'node:child_process';

const git = (...args) => {
  const r = spawnSync('git', args, {
    encoding: 'utf8',
    timeout: 15000,
    env: { ...process.env, GIT_TERMINAL_PROMPT: '0', GCM_INTERACTIVE: 'never' },
  });
  return { ok: r.status === 0, out: (r.stdout ?? '').trim() };
};

const fetched = git('fetch', '--prune', '--quiet', 'origin').ok;
console.log(fetched ? 'Đã lấy thông tin mới từ GitHub.' : 'CẢNH BÁO: không fetch được, số liệu dưới đây có thể cũ.');

const branch = git('branch', '--show-current').out || '(detached)';
console.log(`Nhánh: ${branch}`);
if (branch === 'main') console.log('Đang ở main: hãy tạo nhánh a/<việc> hoặc b/<việc> trước khi sửa code.');

const counts = git('rev-list', '--left-right', '--count', 'HEAD...origin/main');
if (counts.ok) {
  const [ahead, behind] = counts.out.split(/\s+/);
  console.log(`So với origin/main: hơn ${ahead} commit, thiếu ${behind} commit.`);
}

const upstream = git('rev-list', '--left-right', '--count', 'HEAD...@{upstream}');
if (upstream.ok) {
  const [ahead, behind] = upstream.out.split(/\s+/);
  console.log(`So với nhánh trên GitHub: chưa push ${ahead} commit, chưa lấy về ${behind} commit.`);
} else {
  console.log('Nhánh này chưa có bản tương ứng trên GitHub.');
}

const dirty = git('status', '--porcelain').out;
console.log(dirty ? `File chưa commit:\n${dirty}` : 'Không có file chưa commit.');

if (git('config', 'core.hooksPath').out !== '.githooks') {
  console.log('CẢNH BÁO: chưa bật chặn push main. Chạy: git config core.hooksPath .githooks');
}
