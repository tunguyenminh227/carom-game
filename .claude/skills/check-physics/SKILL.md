---
name: check-physics
description: Chạy các cú đánh mẫu và báo đường bi có lệch so với chuẩn không. Dùng sau khi sửa Assets/Core/ hoặc trước khi mở PR có đổi vật lý.
---

1. Chạy `dotnet test tests/Core.Tests --filter PhysicsGolden`. Thiếu .NET SDK thì báo và
   dừng. Không đoán kết quả.
2. Đọc đúng loại lỗi:
   - `Ket_qua_khong_lech_so_voi_chuan`: đường bi đã đổi so với lần chốt trước. Chưa chắc là sai.
   - `Duong_bi_khong_lech_video_qua_muc_cho_phep`, `It_nhat_8_trong_10_cu_chinh_khop_video`:
     đường bi xa video hơn mức cho phép.
   - `Chuan_du_14_cu_va_dung_phien_ban_vat_ly`: đã tăng `PhysicsVersion` mà chưa xem lại chuẩn.
3. Với mỗi cú lệch, báo: tên cú, số băng chạm và điểm dừng của từng bi (chuẩn so với
   mới), và thay đổi code có khả năng gây ra.
4. Không tự cập nhật kết quả chuẩn, không tự nới `videoLimitMm` để test đạt. Chỉ cập nhật khi
   người dùng xác nhận đường bi mới đúng hơn, và ghi lý do trong PR. Cách ghi lại chuẩn ở
   `tests/Core.Tests/Golden/README.md`.
5. Nếu chuẩn thay đổi, kiểm tra lại mọi thế bi vì lời giải cũ có thể sai:
   `dotnet run --project tools/PuzzleSolver -- --check Assets/Puzzles`.
6. Nhắc người dùng thử lại trên điện thoại: kết quả trên máy tính và trên ARM có thể
   lệch nhẹ.
