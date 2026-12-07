---
name: new-puzzle
description: Tạo thế bi carom 3 băng mới và kiểm tra chắc chắn có lời giải. Dùng khi người dùng muốn thêm thế bi, câu đố hoặc thử thách ngày.
argument-hint: "[độ khó hoặc mô tả thế bi]"
---

Yêu cầu: $ARGUMENTS

1. Kiểm tra có `tools/PuzzleSolver/`. Chưa có thì báo "bộ giải chưa sẵn
   sàng" và dừng. Không lưu thế bi chưa được bộ giải xác nhận.
2. Nếu thiếu thông tin, hỏi một câu: độ khó và kỹ thuật muốn luyện.
3. Đọc kiểu dữ liệu thế bi trong `unity/Assets/Shared/` và vài file trong `unity/Assets/Puzzles/` để theo
   đúng định dạng và không trùng.
4. Đặt bi: nằm trong bàn, không chồng nhau.
5. Chạy `dotnet run --project tools/PuzzleSolver -- <file>`. Lời giải hợp lệ khi bi chủ chạm ít nhất
   3 băng trước khi chạm bi mục tiêu thứ hai.
6. Thử lại với sai số nhỏ về hướng và lực. Nếu chỉ một cú cực chính xác mới ăn điểm
   thì xếp vào mức khó hoặc chỉnh lại thế.
7. Lưu mỗi thế một file trong `unity/Assets/Puzzles/`. Báo độ khó, lời giải và gợi ý cho người chơi.
   Nhắc người dùng mở Unity để tạo file `.meta` rồi commit cùng.
