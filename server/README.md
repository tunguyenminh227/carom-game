# Carom Server (việc 59)

Server đấu online PVP 1-với-1. Nhánh `b/task59-server-skeleton` chỉ dựng khung: chứng minh
hai máy đánh trọn một trận qua WebSocket, dùng chung lõi vật lý với App (`Assets/Core` +
`Assets/Shared`, build thẳng mã nguồn như `tools/PuzzleSolver`, nên đường bi hai máy luôn khớp
nhau mà không cần gửi cả đường đi qua mạng — chỉ gửi `Shot`, server trả `ShotResult`).

## Đã có

- Nhiều phòng ghép đồng thời theo thứ tự tới (FIFO) — chưa theo Elo vì bên App chưa có Elo
  (việc 23 chưa làm).
- Người nối trước cầm bi trắng, người sau cầm bi vàng — giữ nguyên suốt trận như luật carom
  thật. Ăn điểm thì đánh tiếp, không ăn thì đổi lượt.
- Thế bắt đầu tạm thời (`GameRoom.StandardLayout`) — chưa chốt theo luật 3 băng thật.
- Xử lý rớt mạng/thoát giữa chừng: báo cho người còn lại (`LeftMessage`), và người chờ một
  mình bỏ dở trước khi có người thứ hai không làm kẹt chỗ chờ cho cặp kế tiếp.

## Chưa có (nhánh kế tiếp của việc 59)

- Ghép trận theo Elo (cần việc 23 xong trước).
- Elo + bảng xếp hạng (việc 23 bên App hiện chỉ lưu trên máy).
- Cho phép nối lại đúng trận đang chơi sau khi rớt mạng (hiện rớt mạng là thua cuộc luôn).
- Kiểm tra gian lận (gửi cú đánh giả, giờ không khớp...).
- Thử tải 1000 người.
- Chính sách quyền riêng tư + mục An toàn dữ liệu trên Google Play (bắt buộc khi có tài khoản
  người chơi).

## Chạy thử

```
dotnet run --project server/CaromServer -- --selftest   # tự kiểm tra trong một tiến trình
dotnet run --project server/CaromServer -- --port=7890  # chạy server thật, nối bằng ws://host:7890/ws/
```
