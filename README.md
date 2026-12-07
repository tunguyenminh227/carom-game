# Carom Game

Game 3D học carom 3 băng. Hiện mới có khung làm việc của team, chưa có code game.

## Cài đặt (mỗi máy một lần)

Cần Git, Node.js 24 và Claude Code. **Không đặt repo trong OneDrive.**

```
git clone https://github.com/tunguyenminh227/carom-game.git
cd carom-game
git config core.hooksPath .githooks
```

Dòng cuối bật chặn push thẳng vào `main`. Mở Claude Code ngay tại thư mục repo
để nó nhận rule và skill.

## Mỗi ngày

1. Gõ `/sync` trong Claude Code.
2. Nhắn người kia một câu: hôm nay làm gì.
3. Tạo nhánh: `git switch -c a/ten-viec origin/main --no-track` (người B dùng `b/`).
4. Làm xong: push nhánh, mở PR, người kia duyệt, chọn **Squash and merge**.

Quy tắc đầy đủ nằm trong [CLAUDE.md](CLAUDE.md).

## Skill

| Lệnh | Việc |
|---|---|
| `/sync` | Lấy code mới, tóm tắt người kia vừa làm gì |
| `/check-physics` | So đường bi với các cú đánh mẫu (dùng được khi có lõi vật lý) |
| `/new-puzzle` | Tạo thế bi và kiểm tra có lời giải (dùng được khi có bộ giải) |
