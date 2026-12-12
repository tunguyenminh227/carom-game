---
name: new-puzzle
description: Tạo thế bi carom 3 băng mới và kiểm tra chắc chắn có lời giải. Dùng khi người dùng muốn thêm thế bi, câu đố hoặc thử thách ngày.
argument-hint: "[độ khó hoặc mô tả thế bi]"
---

Yêu cầu: $ARGUMENTS

1. Kiểm tra có `tools/PuzzleSolver/`. Chưa có thì báo "bộ giải chưa sẵn
   sàng" và dừng. Không lưu thế bi chưa được bộ giải xác nhận.
2. Nếu thiếu thông tin, hỏi một câu: độ khó và kỹ thuật muốn luyện.
3. Đọc kiểu dữ liệu thế bi trong `Assets/Shared/` và vài file trong `Assets/Puzzles/` để theo
   đúng định dạng và không trùng.
4. Đặt bi: nằm trong bàn, không chồng nhau. Ghi file nháp `Assets/Puzzles/<id>.json` với
   `id`, tên, gợi ý, `layout`, `cueBall`; để trống `solutions` và `difficulty`.
5. Chạy `dotnet run --project tools/PuzzleSolver -- Assets/Puzzles/<id>.json`. Công cụ thử
   nhiều cú, ghi `solutions` (cú dễ trúng nhất đứng đầu), `difficulty` (1 dễ – 10 khó) và
   `physicsVersion` vào file. Lời giải hợp lệ khi bi chủ chạm ít nhất 3 băng trước khi chạm
   bi mục tiêu thứ hai.
   - Không có lời giải: công cụ trả mã 1 và không ghi file. Chỉnh lại thế rồi chạy lại.
     Đừng giữ file thế bi chưa được bộ giải xác nhận.
6. Đọc sai số cho phép công cụ in ra (góc, lực, điểm chạm) và tỷ lệ còn ăn khi đánh lệch.
   Nếu cú dễ nhất dưới 20% thì báo thế rất khó, hỏi người dùng giữ hay chỉnh lại. Muốn
   đổi mức khó hiện cho người chơi thì ghi `difficultyOverride`, không sửa `difficulty`.
7. Lưu mỗi thế một file trong `Assets/Puzzles/`. Báo độ khó, lời giải và gợi ý cho người chơi.
   Nhắc người dùng mở Unity để tạo file `.meta` rồi commit cùng.
8. Sau khi đổi vật lý: `dotnet run --project tools/PuzzleSolver -- --check Assets/Puzzles`
   báo thế nào hết lời giải; test `Moi_the_bi_trong_repo_con_loi_giai` cũng chạy việc này.
