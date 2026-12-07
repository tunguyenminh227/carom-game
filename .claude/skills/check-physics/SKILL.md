---
name: check-physics
description: Chạy các cú đánh mẫu và báo đường bi có lệch so với chuẩn không. Dùng sau khi sửa src/core/ hoặc trước khi mở PR có đổi vật lý.
---

1. Kiểm tra `package.json` có lệnh `check:physics`. Chưa có thì báo "lõi vật lý chưa
   có bộ cú mẫu" và dừng. Không đoán kết quả.
2. Chạy `npm run check:physics`.
3. Với mỗi cú lệch, báo: tên cú, số băng chạm và điểm dừng của từng bi (chuẩn so với
   mới), và thay đổi code có khả năng gây ra.
4. Không tự cập nhật kết quả chuẩn để test đạt. Chỉ cập nhật khi người dùng xác nhận
   đường bi mới đúng hơn, và ghi lý do trong PR.
5. Nếu chuẩn thay đổi, kiểm tra lại mọi thế bi trong `puzzles/` vì lời giải cũ có thể sai.
