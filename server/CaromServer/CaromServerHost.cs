#nullable enable
using System;
using System.Net.WebSockets;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace Carom.Server
{
    /// <summary>
    /// Server tối thiểu cho việc 59: mỗi hai người nối vào ghép thành một phòng, theo đúng thứ
    /// tự tới — không ghép theo Elo (việc 23 chưa làm), không bảng xếp hạng. Dùng Kestrel (qua
    /// ASP.NET Core) thay vì tự dựng bằng HttpListener, vì HttpListener (bản managed trên
    /// macOS/Linux) bị treo khi có nhiều WebSocket nối cùng lúc — phát hiện lúc thử tải 1000
    /// người, Kestrel là lõi web server thật, chịu được tải này.
    /// </summary>
    public static class CaromServerHost
    {
        public const string Path = "/ws";

        public static async Task<int> Run(string[] args)
        {
            int port = 7890;
            foreach (string a in args)
                if (a.StartsWith("--port=", StringComparison.Ordinal))
                    port = int.Parse(a.Substring("--port=".Length));

            WebApplicationBuilder builder = WebApplication.CreateBuilder(Array.Empty<string>());
            builder.Logging.ClearProviders();
            builder.Logging.SetMinimumLevel(LogLevel.Warning); // bớt log mặc định của ASP.NET Core
            builder.WebHost.UseUrls($"http://localhost:{port}");
            WebApplication app = builder.Build();
            app.UseWebSockets();

            GameRoom? pendingRoom = null;
            var gate = new object();

            app.Map(Path, async context =>
            {
                if (!context.WebSockets.IsWebSocketRequest)
                {
                    context.Response.StatusCode = 400;
                    return;
                }

                WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();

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

                await room.Join(socket);
            });

            Console.WriteLine($"Carom server: nghe ws://localhost:{port}{Path}");
            await app.RunAsync();
            return 0;
        }
    }
}
