#nullable enable
using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Carom.Shared;

namespace Carom.Server
{
    /// <summary>
    /// Client dòng lệnh để tự thử bằng tay, không cần Unity hay điện thoại: mở hai cửa sổ
    /// terminal, mỗi cửa sổ chạy "dotnet run --project server/CaromServer -- --client", người
    /// nối trước cầm bi trắng, người sau cầm bi vàng — giống thật người chơi qua mạng.
    /// </summary>
    public static class InteractiveClient
    {
        public static async Task<int> Run(string[] args)
        {
            int port = 7890;
            foreach (string a in args)
                if (a.StartsWith("--port=", StringComparison.Ordinal))
                    port = int.Parse(a.Substring("--port=".Length));

            var url = new Uri($"ws://localhost:{port}{CaromServerHost.Path}");
            using var socket = new ClientWebSocket();
            Console.WriteLine($"Đang nối {url} ...");
            await socket.ConnectAsync(url, CancellationToken.None);

            BallId yourBall = BallId.White;
            BallLayout layout = default;

            _ = Task.Run(async () =>
            {
                while (socket.State == WebSocketState.Open)
                {
                    string? json = await ReceiveText(socket);
                    if (json == null) break;

                    using JsonDocument doc = JsonDocument.Parse(json);
                    string type = doc.RootElement.TryGetProperty("type", out JsonElement t) ? t.GetString() ?? "" : "";
                    switch (type)
                    {
                        case "start":
                            StartMessage start = JsonSerializer.Deserialize<StartMessage>(json, Protocol.Json)!;
                            yourBall = start.yourBall;
                            layout = start.layout;
                            Console.WriteLine($"Bạn cầm bi {yourBall}.");
                            PrintTurn(yourBall, start.turn);
                            break;
                        case "result":
                            ResultMessage res = JsonSerializer.Deserialize<ResultMessage>(json, Protocol.Json)!;
                            layout = res.result.finalLayout;
                            Console.WriteLine($"\n{res.shooter} vừa đánh: scored={res.result.scored}"
                                + (res.result.scored ? "" : $" ({res.result.missReason})")
                                + $", {res.result.collisions.Length} va chạm.");
                            PrintTurn(yourBall, res.turn);
                            break;
                        case "error":
                            ErrorMessage err = JsonSerializer.Deserialize<ErrorMessage>(json, Protocol.Json)!;
                            Console.WriteLine($"Lỗi: {err.message}");
                            break;
                        case "left":
                            LeftMessage left = JsonSerializer.Deserialize<LeftMessage>(json, Protocol.Json)!;
                            Console.WriteLine($"\nBi {left.who} vừa rời trận (rớt mạng hoặc thoát). Trận kết thúc.");
                            break;
                    }
                }
            });

            Console.WriteLine("Gõ: <góc độ> <tốc độ m/s> [sideSpin] [topSpin] — ví dụ: 0 3");
            Console.WriteLine("Hoặc: aim <tốc độ> — tự ngắm thẳng vào bi đỏ theo thế hiện tại");
            string? line;
            while ((line = Console.ReadLine()) != null)
            {
                string[] parts = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;

                double angle, speed, side = 0, top = 0;
                try
                {
                    if (parts[0] == "aim")
                    {
                        speed = double.Parse(parts[1]);
                        Vec3 from = layout.Get(yourBall);
                        Vec3 to = layout.Get(BallId.Red);
                        angle = Angles.Normalize(Math.Atan2(to.z - from.z, to.x - from.x));
                    }
                    else
                    {
                        angle = Angles.Normalize(double.Parse(parts[0]) * Math.PI / 180);
                        speed = double.Parse(parts[1]);
                        if (parts.Length > 2) side = double.Parse(parts[2]);
                        if (parts.Length > 3) top = double.Parse(parts[3]);
                    }
                }
                catch (FormatException)
                {
                    Console.WriteLine("Không đọc được số, gõ lại.");
                    continue;
                }

                var shot = new Shot { cueBall = yourBall, angle = angle, speed = speed, sideSpin = side, topSpin = top, elevation = 0 };
                if (!shot.IsValid())
                {
                    Console.WriteLine("Cú đánh không hợp lệ (tốc độ hoặc điểm chạm ngoài giới hạn).");
                    continue;
                }

                byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new ShotMessage { shot = shot }, Protocol.Json);
                await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
            }

            return 0;
        }

        private static void PrintTurn(BallId yourBall, BallId turn) =>
            Console.WriteLine(turn == yourBall ? "--> Tới lượt bạn." : $"Đang chờ {turn}...");

        private static async Task<string?> ReceiveText(ClientWebSocket socket)
        {
            var buffer = new byte[8192];
            using var ms = new MemoryStream();
            try
            {
                WebSocketReceiveResult result;
                do
                {
                    result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                    if (result.MessageType == WebSocketMessageType.Close) return null;
                    ms.Write(buffer, 0, result.Count);
                } while (!result.EndOfMessage);
            }
            catch (WebSocketException)
            {
                return null;
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }
    }
}
