# Carom Game

Game 3D học carom 3 băng: giải thế bi mỗi ngày, bài học, Elo. Làm bản web trước
(TypeScript, three.js), mobile sau. Team 2 người. Trả lời bằng tiếng Việt.

## Phân vùng

| Đường dẫn | Phụ trách | Nội dung |
|---|---|---|
| `src/core/` | A | Vật lý, bộ giải, máy đấu, Elo. Không import three.js hay DOM |
| `src/app/` | B | Bàn 3D, điều khiển, giao diện, bài học |
| `src/shared/` | Chung | Kiểu dữ liệu A và B trao đổi |
| `puzzles/` | Chung | Mỗi thế bi một file JSON, để ít xung đột |

Các thư mục này được tạo khi bắt đầu viết game.

## Quy tắc team

- Trước khi sửa code: chạy `/sync`.
- Không commit trên `main`. Nhánh là `a/<việc>` hoặc `b/<việc>`, sống tối đa 2 ngày.
- Mỗi nhánh một việc. Không sửa vùng của người kia nếu người dùng chưa đồng ý.
- Đổi `src/shared/` phải là PR riêng và được người kia duyệt.
- Cập nhật nhánh bằng `git merge origin/main`, không rebase nhánh đã push.
- Có xung đột: dừng, cho người dùng xem cả hai phía rồi hỏi. Không tự bỏ code của ai.
- Không force-push, không dùng `--no-verify`. Không commit `.env` hay khóa bí mật.
- Trước khi mở PR: chạy các lệnh `lint`, `test`, `build` có trong `package.json`.
- Thêm thư viện: nói trong PR, commit cả `package-lock.json`.
- Chỉ commit, push, gộp PR khi người dùng yêu cầu. Cuối buổi, nhắc họ push nhánh
  (chưa xong thì mở draft PR).
