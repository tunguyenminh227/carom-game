---
name: sync
description: Đồng bộ nhánh đang làm với code mới nhất của team và tóm tắt người kia vừa làm gì. Dùng khi bắt đầu buổi làm, trước khi sửa code, trước khi mở PR, hoặc khi người dùng nói "đồng bộ", "lấy code mới".
---

1. Chạy `node scripts/team-status.mjs`. Nếu không fetch được, báo và dừng.
2. Ghi lại vị trí hiện tại: `git rev-parse HEAD`.
3. Nếu có file chưa commit, dừng và hỏi người dùng muốn commit hay để sau.
   Không tự stash, không bỏ thay đổi.
4. Cập nhật:
   - Ở `main`: `git merge --ff-only origin/main`. Không được thì báo, không ép.
   - Ở nhánh khác: nếu nhánh trên GitHub có commit mới thì `git merge @{upstream}`
     trước, sau đó `git merge --no-edit origin/main`.
5. Nếu xung đột: liệt kê file, giải thích mỗi bên đổi gì, đề xuất cách gộp rồi hỏi.
   Chưa được đồng ý thì không sửa. Người dùng muốn hủy thì `git merge --abort`.
6. Nếu `package-lock.json` đổi so với vị trí ở bước 2, chạy `npm ci`.
7. Xem `git log --oneline <vị trí cũ>..origin/main` và `gh pr list`. Báo ngắn gọn:
   - Người kia vừa làm gì.
   - `src/shared/` có đổi không, ảnh hưởng gì tới việc đang làm.
   - PR nào đang chờ duyệt.

Skill này không push.
