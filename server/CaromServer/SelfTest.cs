using System;
using System.Net.WebSockets;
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

            StartMessage startWhite = await WsJson.Receive<StartMessage>(white);
            StartMessage startYellow = await WsJson.Receive<StartMessage>(yellow);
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

                await WsJson.Send(shooterSocket, new ShotMessage { shot = shot });

                ResultMessage onShooter = await WsJson.Receive<ResultMessage>(shooterSocket);
                ResultMessage onOther = await WsJson.Receive<ResultMessage>(otherSocket);
                Check(onShooter.shooter == turn && onOther.shooter == turn, "Cả hai máy phải thấy cùng người vừa đánh");
                Check(onShooter.turn == onOther.turn, "Cả hai máy phải thấy cùng lượt kế tiếp");
                BallId expectedTurn = onShooter.result.scored ? turn : Other(turn);
                Check(onShooter.turn == expectedTurn, "Ăn điểm phải giữ nguyên lượt, không ăn phải đổi người");

                layout = onShooter.result.finalLayout;
                turn = onShooter.turn;
                Console.WriteLine($"Lượt {i + 1}: {onShooter.shooter} đánh, scored={onShooter.result.scored}, lượt kế = {turn}");
            }

            Console.WriteLine("SelfTest: đạt — hai máy đánh qua lại đúng luật qua WebSocket, dùng chung ShotSimulator.");

            await CheckAbandonedWait(url);
            await CheckMidGameDisconnect(url);
            return 0;
        }

        /// <summary>Một mình nối vào rồi bỏ dở: không được làm kẹt chỗ chờ cho cặp kế tiếp.</summary>
        private static async Task CheckAbandonedWait(Uri url)
        {
            using (var lonely = new ClientWebSocket())
            {
                await lonely.ConnectAsync(url, CancellationToken.None);
                await lonely.CloseAsync(WebSocketCloseStatus.NormalClosure, "bỏ dở", CancellationToken.None);
            }
            await Task.Delay(200); // chờ server dọn xong chỗ chờ

            using var nextWhite = new ClientWebSocket();
            using var nextYellow = new ClientWebSocket();
            await nextWhite.ConnectAsync(url, CancellationToken.None);
            await nextYellow.ConnectAsync(url, CancellationToken.None);
            StartMessage startWhite = await WsJson.Receive<StartMessage>(nextWhite);
            await WsJson.Receive<StartMessage>(nextYellow);
            Check(startWhite.yourBall == BallId.White, "Người chờ bỏ dở không được kẹt phòng cho cặp kế tiếp");
            Console.WriteLine("Kịch bản bỏ dở lúc chờ: đạt — phòng kế tiếp vẫn ghép bình thường.");
        }

        /// <summary>Một bên rớt mạng giữa trận: bên còn lại phải nhận được thông báo.</summary>
        private static async Task CheckMidGameDisconnect(Uri url)
        {
            using var white = new ClientWebSocket();
            using var yellow = new ClientWebSocket();
            await white.ConnectAsync(url, CancellationToken.None);
            await yellow.ConnectAsync(url, CancellationToken.None);
            await WsJson.Receive<StartMessage>(white);
            await WsJson.Receive<StartMessage>(yellow);

            await yellow.CloseAsync(WebSocketCloseStatus.NormalClosure, "rớt mạng", CancellationToken.None);
            LeftMessage left = await WsJson.Receive<LeftMessage>(white);
            Check(left.who == BallId.Yellow, "Phải báo đúng người vừa rời trận");
            Console.WriteLine("Kịch bản rớt mạng giữa trận: đạt — người còn lại nhận được thông báo.");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("SelfTest thất bại: " + message);
        }

        private static BallId Other(BallId ball) => ball == BallId.White ? BallId.Yellow : BallId.White;
    }
}
