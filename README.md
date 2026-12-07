# Carom Game

Game mobile 3D học carom 3 băng, làm bằng Unity. Hiện mới có khung làm việc của
team, chưa có project Unity.

## Cài đặt (mỗi máy một lần)

Cần: Git kèm Git LFS, Node.js, .NET SDK 8 trở lên, Claude Code, Unity Hub và một bản
Unity LTS kèm **Android Build Support** (gồm SDK, NDK và OpenJDK). Nên còn trống ít
nhất 30 GB. **Không đặt repo trong OneDrive.**

```
git clone https://github.com/tunguyenminh227/carom-game.git
cd carom-game
git config core.hooksPath .githooks
```

Dòng cuối bật chặn push thẳng vào `main`. Không chạy `git lfs install` trong repo:
hook có sẵn đã đẩy file LFS. Mở Claude Code ngay tại thư mục repo để nó nhận rule và
skill.

## Tạo project Unity (một người làm, một lần)

1. Unity Hub, **New project**, mẫu **Universal 3D**, tên `unity`, vị trí là thư mục repo này.
2. **Edit > Project Settings > Editor**: Asset Serialization là **Force Text**.
   Version Control là **Visible Meta Files**.
3. Đổi platform sang **Android**, build thử một APK.
4. Commit `unity/Assets`, `unity/Packages`, `unity/ProjectSettings` qua PR.

Người còn lại cài đúng bản Unity ghi trong `unity/ProjectSettings/ProjectVersion.txt`.

## Mỗi ngày

1. Đóng Unity, gõ `/sync` trong Claude Code.
2. Nhắn người kia: hôm nay làm gì, sửa scene hay prefab nào.
3. Tạo nhánh: `git switch -c a/ten-viec origin/main --no-track` (người B dùng `b/`).
4. Làm xong: push nhánh, mở PR, người kia duyệt, chọn **Squash and merge**.

Quy tắc đầy đủ nằm trong [CLAUDE.md](CLAUDE.md).

## Skill

| Lệnh | Việc |
|---|---|
| `/sync` | Lấy code mới, tóm tắt người kia vừa làm gì |
| `/check-physics` | So đường bi với các cú đánh mẫu (dùng được khi có lõi vật lý) |
| `/new-puzzle` | Tạo thế bi và kiểm tra có lời giải (dùng được khi có bộ giải) |
