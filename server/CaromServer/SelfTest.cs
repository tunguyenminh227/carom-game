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
    /// Tự kiểm tra kiến trúc, không cần hai điện thoại: dựng server trong cùng tiến trình, nối
    /// hai ClientWebSocket giả làm hai máy, đánh vài lượt qua lại, kiểm cả hai máy nhận đúng kết
    /// quả và đổi lượt đúng luật (ăn điểm thì đánh tiếp, không thì đổi người).
    /// Chạy bằng: dotnet run --project server/CaromServer -- --selftest
    /// </summary>
    public static class SelfTest
    {
        public static async Task<int> Run()
        {
            int port = 17890 + (Environment.ProcessId % 1000);
            _ = CaromServerHost.Run(new[] { $"--port={port}" }); // chạy nền tới khi tiến trình thoát
            await Task.Delay(300); // chờ HttpListener mở cổng

            var url = new Uri($"ws://localhost:{port}{CaromServerHost.Path}");
            using var white = new ClientWebSocket();
            using var yellow = new ClientWebSocket();
            await white.ConnectAsync(url, CancellationToken.None);
            await yellow.ConnectAsync(url, CancellationToken.None);

            StartMessage startWhite = await Receive<StartMessage>(white);
            StartMessage startYellow = await Receive<StartMessage>(yellow);
            Check(startWhite.yourBall == BallId.White, "Người nối trước phải là bi trắng");
            Check(startYellow.yourBall == BallId.Yellow, "Người nối sau phải là bi vàng");
            Check(startWhite.turn == BallId.White, "Bi trắng đánh trước");

            BallLayout layout = startWhite.layout;
            BallId turn = BallId.White;

            for (int i = 0; i < 6; i++)
            {
                ClientWebSocket shooterSocket = turn == BallId.White ? white : yellow;
                ClientWebSocket otherSocket = turn == BallId.White ? yellow : white;
                Vec3 from = layout.Get(turn);
                Vec3 to = layout.Get(BallId.Red);
                double angle = Angles.Normalize(Math.Atan2(to.z - from.z, to.x - from.x));
                var shot = new Shot { cueBall = turn, angle = angle, speed = 3.0, sideSpin = 0, topSpin = 0, elevation = 0 };
                Check(shot.IsValid(), "Cú đánh tự tạo phải hợp lệ");

                await Send(shooterSocket, new ShotMessage { shot = shot });

                ResultMessage onShooter = await Receive<ResultMessage>(shooterSocket);
                ResultMessage onOther = await Receive<ResultMessage>(otherSocket);
                Check(onShooter.shooter == turn && onOther.shooter == turn, "Cả hai máy phải thấy cùng người vừa đánh");
                Check(onShooter.turn == onOther.turn, "Cả hai máy phải thấy cùng lượt kế tiếp");
                BallId expectedTurn = onShooter.result.scored ? turn : Other(turn);
                Check(onShooter.turn == expectedTurn, "Ăn điểm phải giữ nguyên lượt, không ăn phải đổi người");

                layout = onShooter.result.finalLayout;
                turn = onShooter.turn;
                Console.WriteLine($"Lượt {i + 1}: {onShooter.shooter} đánh, scored={onShooter.result.scored}, lượt kế = {turn}");
            }

            Console.WriteLine("SelfTest: đạt — hai máy đánh qua lại đúng luật qua WebSocket, dùng chung ShotSimulator.");
            return 0;
        }

        private static async Task<T> Receive<T>(ClientWebSocket socket)
        {
            var buffer = new byte[8192];
            using var ms = new MemoryStream();
            WebSocketReceiveResult result;
            do
            {
                result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                ms.Write(buffer, 0, result.Count);
            } while (!result.EndOfMessage);

            string json = Encoding.UTF8.GetString(ms.ToArray());
            return JsonSerializer.Deserialize<T>(json, Protocol.Json)
                ?? throw new InvalidOperationException("Gói rỗng: " + json);
        }

        private static Task Send<T>(ClientWebSocket socket, T message)
        {
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(message, Protocol.Json);
            return socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("SelfTest thất bại: " + message);
        }

        private static BallId Other(BallId ball) => ball == BallId.White ? BallId.Yellow : BallId.White;
    }
}
