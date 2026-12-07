---
name: sync
description: Đồng bộ nhánh đang làm với code mới nhất của team và tóm tắt người kia vừa làm gì. Dùng khi bắt đầu buổi làm, trước khi sửa code, trước khi mở PR, hoặc khi người dùng nói "đồng bộ", "lấy code mới".
---

1. Chạy `node scripts/team-status.mjs`. Nếu không fetch được, báo và dừng.
2. Ghi lại vị trí hiện tại: `git rev-parse HEAD`.
3. Nhắc người dùng lưu và đóng Unity nếu đang mở. Nếu có file chưa commit, dừng và hỏi người dùng muốn commit hay để sau.
   Không tự stash, không bỏ thay đổi.
4. Cập nhật:
   - Ở `main`: `git merge --ff-only origin/main`. Không được thì báo, không ép.
   - Ở nhánh khác: nếu nhánh trên GitHub có commit mới thì `git merge @{upstream}`
     trước, sau đó `git merge --no-edit origin/main`.
5. Nếu xung đột: liệt kê file, giải thích mỗi bên đổi gì, đề xuất cách gộp rồi hỏi.
   Với `.unity`, `.prefab`: chọn một bản, không ghép từng dòng. Chưa được đồng ý thì không sửa. Người dùng muốn hủy thì `git merge --abort`.
6. Chạy `git lfs pull`. Nếu `unity/Packages/` hoặc `ProjectVersion.txt` đổi so với vị trí
   ở bước 2, báo người dùng mở lại Unity (đúng bản).
7. Xem `git log --oneline <vị trí cũ>..origin/main` và `gh pr list`. Báo ngắn gọn:
   - Người kia vừa làm gì.
   - `unity/Assets/Shared/` có đổi không, ảnh hưởng gì tới việc đang làm.
   - PR nào đang chờ duyệt.

Skill này không push.
