#nullable enable
using System;
using System.Net;
using System.Net.WebSockets;
using System.Threading.Tasks;

namespace Carom.Server
{
    /// <summary>
    /// Server tối thiểu cho việc 59 (nhánh "skeleton"): mỗi hai người nối vào ghép thành một
    /// phòng, theo đúng thứ tự tới — không ghép theo Elo, không Elo, không bảng xếp hạng, không
    /// chịu tải 1000 người. Những phần đó để các nhánh kế tiếp. Mục tiêu duy nhất ở đây: chứng
    /// minh hai máy đánh trọn một trận qua WebSocket, dùng chung lõi vật lý với App.
    /// </summary>
    public static class CaromServerHost
    {
        public const string Path = "/ws/";

        public static async Task<int> Run(string[] args)
        {
            int port = 7890;
            foreach (string a in args)
                if (a.StartsWith("--port=", StringComparison.Ordinal))
                    port = int.Parse(a.Substring("--port=".Length));

            var listener = new HttpListener();
            listener.Prefixes.Add($"http://localhost:{port}{Path}");
            listener.Start();
            Console.WriteLine($"Carom server: nghe http://localhost:{port}{Path}");

            GameRoom? pendingRoom = null;
            var gate = new object();

            while (true)
            {
                HttpListenerContext ctx = await listener.GetContextAsync();
                if (!ctx.Request.IsWebSocketRequest)
                {
                    ctx.Response.StatusCode = 400;
                    ctx.Response.Close();
                    continue;
                }

                HttpListenerWebSocketContext wsCtx = await ctx.AcceptWebSocketAsync(null);
                WebSocket socket = wsCtx.WebSocket;

                GameRoom room;
                lock (gate)
                {
                    if (pendingRoom == null)
                    {
                        var newRoom = new GameRoom();
                        // Người chờ một mình bỏ dở trước khi có người thứ hai cũng phải mở lại
                        // chỗ chờ, không thì người kế tiếp bị kẹt vào một phòng đã chết.
                        newRoom.OnEnded = () =>
                        {
                            lock (gate) { if (pendingRoom == newRoom) pendingRoom = null; }
                        };
                        pendingRoom = newRoom;
                        room = newRoom;
                    }
                    else
                    {
                        room = pendingRoom;
                        pendingRoom = null; // phòng vừa đủ người; người kế tiếp mở phòng mới
                    }
                }

                _ = room.Join(socket); // chạy nền, vòng lặp accept không chờ trận đấu xong
            }
        }
    }
}
