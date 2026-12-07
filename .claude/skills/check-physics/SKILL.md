---
name: check-physics
description: Chạy các cú đánh mẫu và báo đường bi có lệch so với chuẩn không. Dùng sau khi sửa unity/Assets/Core/ hoặc trước khi mở PR có đổi vật lý.
---

1. Kiểm tra `tests/Core.Tests/` có lớp test `PhysicsGolden`. Chưa có thì báo "lõi vật lý
   chưa có bộ cú mẫu" và dừng. Không đoán kết quả.
2. Chạy `dotnet test tests/Core.Tests --filter PhysicsGolden`. Thiếu .NET SDK thì báo.
3. Với mỗi cú lệch, báo: tên cú, số băng chạm và điểm dừng của từng bi (chuẩn so với
   mới), và thay đổi code có khả năng gây ra.
4. Không tự cập nhật kết quả chuẩn để test đạt. Chỉ cập nhật khi người dùng xác nhận
   đường bi mới đúng hơn, và ghi lý do trong PR.
5. Nếu chuẩn thay đổi, kiểm tra lại mọi thế bi trong `unity/Assets/Puzzles/` vì lời giải
   cũ có thể sai.
6. Nhắc người dùng thử lại trên điện thoại: kết quả trên máy tính và trên ARM có thể
   lệch nhẹ.
