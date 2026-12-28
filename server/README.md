# Carom Server (việc 59)

Server đấu online PVP 1-với-1. Nhánh `b/task59-server-skeleton` chỉ dựng khung: chứng minh
hai máy đánh trọn một trận qua WebSocket, dùng chung lõi vật lý với App (`Assets/Core` +
`Assets/Shared`, build thẳng mã nguồn như `tools/PuzzleSolver`, nên đường bi hai máy luôn khớp
nhau mà không cần gửi cả đường đi qua mạng — chỉ gửi `Shot`, server trả `ShotResult`).

## Đã có

- Một phòng, ghép đúng hai người theo thứ tự tới (chưa ghép theo Elo).
- Người nối trước cầm bi trắng, người sau cầm bi vàng — giữ nguyên suốt trận như luật carom
  thật. Ăn điểm thì đánh tiếp, không ăn thì đổi lượt.
- Thế bắt đầu tạm thời (`GameRoom.StandardLayout`) — chưa chốt theo luật 3 băng thật.

## Chưa có (nhánh kế tiếp của việc 59)

- Ghép trận theo Elo, nhiều phòng đồng thời có hàng đợi thật.
- Elo + bảng xếp hạng (việc 23 bên App hiện chỉ lưu trên máy).
- Kiểm tra gian lận, xử lý mất kết nối giữa chừng.
- Thử tải 1000 người.
- Chính sách quyền riêng tư + mục An toàn dữ liệu trên Google Play (bắt buộc khi có tài khoản
  người chơi).

## Chạy thử

```
dotnet run --project server/CaromServer -- --selftest   # tự kiểm tra trong một tiến trình
dotnet run --project server/CaromServer -- --port=7890  # chạy server thật, nối bằng ws://host:7890/ws/
```
