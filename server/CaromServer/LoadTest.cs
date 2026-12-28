#nullable enable
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Carom.Shared;

namespace Carom.Server
{
    /// <summary>
    /// Thử tải cho tiêu chí "Xong khi" của việc 59 (1000 người cùng online, phản hồi dưới
    /// 200 ms). Nối vào một server đang chạy thật — không dựng trong tiến trình — để đo đúng
    /// tải mạng/CPU thật. Mỗi cặp giả làm một trận: đánh qua lại vài lượt, đo thời gian từ lúc
    /// gửi Shot tới lúc người đánh nhận được ResultMessage.
    /// Chạy: dotnet run --project server/CaromServer -- --loadtest --port=7890 --pairs=500
    /// </summary>
    public static class LoadTest
    {
        public static async Task<int> Run(string[] args)
        {
            int port = 7890;
            int pairs = 500; // 500 cặp = 1000 kết nối, đúng quy mô việc 59 đòi hỏi
            int shotsPerPlayer = 3;
            foreach (string a in args)
            {
                if (a.StartsWith("--port=", StringComparison.Ordinal)) port = int.Parse(a.Substring("--port=".Length));
                else if (a.StartsWith("--pairs=", StringComparison.Ordinal)) pairs = int.Parse(a.Substring("--pairs=".Length));
                else if (a.StartsWith("--shots=", StringComparison.Ordinal)) shotsPerPlayer = int.Parse(a.Substring("--shots=".Length));
            }

            var url = new Uri($"ws://localhost:{port}{CaromServerHost.Path}");
            Console.WriteLine($"Thử tải: {pairs} cặp ({pairs * 2} kết nối) vào {url}, mỗi người {shotsPerPlayer} lượt.");

            var latenciesMs = new ConcurrentBag<double>();
            var errors = new ConcurrentBag<string>();
            var stopwatch = Stopwatch.StartNew();

            // Server ghép phòng theo đúng thứ tự toàn cục ai tới trước — đúng với người chơi
            // thật (không quen biết nhau), nhưng ở đây hai socket "cùng một cặp giả" phải tới
            // liền nhau mới chắc được ghép chung phòng, nên khoá tuần tự đúng bước nối; phần
            // đánh thật sau đó vẫn chạy đồng thời đầy đủ, không ảnh hưởng tới tải đo được.
            var pairingLock = new SemaphoreSlim(1, 1);

            var tasks = new Task[pairs];
            for (int i = 0; i < pairs; i++) tasks[i] = RunPair(url, shotsPerPlayer, pairingLock, latenciesMs, errors);
            await Task.WhenAll(tasks);
            stopwatch.Stop();

            double[] sorted = latenciesMs.OrderBy(x => x).ToArray();
            Console.WriteLine($"\nXong trong {stopwatch.Elapsed.TotalSeconds:F1}s — {sorted.Length} cú đánh đo được, {errors.Count} lỗi.");

            double p95 = 0;
            if (sorted.Length > 0)
            {
                p95 = Percentile(sorted, 0.95);
                Console.WriteLine($"Độ trễ (ms): p50={Percentile(sorted, 0.50):F0}  p95={p95:F0}  max={sorted[^1]:F0}");
            }
            foreach (string e in errors.Distinct().Take(10)) Console.WriteLine("Lỗi: " + e);

            bool ok = errors.IsEmpty && sorted.Length > 0 && p95 < 200;
            Console.WriteLine(ok ? "Thử tải: đạt." : "Thử tải: KHÔNG đạt (có lỗi, hoặc p95 >= 200 ms).");
            return ok ? 0 : 1;
        }

        private static double Percentile(double[] sorted, double p)
        {
            int index = Math.Clamp((int)Math.Ceiling(p * sorted.Length) - 1, 0, sorted.Length - 1);
            return sorted[index];
        }

        private static async Task RunPair(
            Uri url, int shotsPerPlayer, SemaphoreSlim pairingLock, ConcurrentBag<double> latenciesMs, ConcurrentBag<string> errors)
        {
            ClientWebSocket? white = null;
            ClientWebSocket? yellow = null;
            try
            {
                StartMessage startWhite = default!;
                const int maxAttempts = 3;
                for (int attempt = 1; ; attempt++)
                {
                    white?.Dispose();
                    yellow?.Dispose();
                    white = new ClientWebSocket();
                    yellow = new ClientWebSocket();

                    // Server ghép phòng theo đúng thứ tự toàn cục ai tới trước — đúng với người
                    // chơi thật (không quen biết nhau), nhưng ở đây hai socket "cùng một cặp
                    // giả" phải tới liền nhau mới chắc được ghép chung phòng với nhau, nên khoá
                    // tuần tự đúng bước nối; phần đánh thật sau đó vẫn chạy đồng thời đầy đủ,
                    // không ảnh hưởng tới tải đo được. Hiếm khi (xen lịch luồng dưới tải nặng)
                    // vẫn ghép lệch dù đã khoá — thử lại vài lần thay vì tính là lỗi server.
                    await pairingLock.WaitAsync();
                    try
                    {
                        await white.ConnectAsync(url, CancellationToken.None);
                        await yellow.ConnectAsync(url, CancellationToken.None);

                        startWhite = await WsJson.Receive<StartMessage>(white);
                        StartMessage startYellow = await WsJson.Receive<StartMessage>(yellow);
                        if (startWhite.yourBall == BallId.White && startYellow.yourBall == BallId.Yellow) break;
                        if (attempt >= maxAttempts)
                            throw new InvalidOperationException($"Ghép lệch cặp sau {maxAttempts} lần thử.");
                    }
                    finally
                    {
                        pairingLock.Release();
                    }
                }

                BallLayout layout = startWhite.layout;
                BallId turn = BallId.White;

                for (int i = 0; i < shotsPerPlayer * 2; i++)
                {
                    ClientWebSocket shooter = turn == BallId.White ? white : yellow;
                    ClientWebSocket other = turn == BallId.White ? yellow : white;
                    Vec3 from = layout.Get(turn);
                    Vec3 to = layout.Get(BallId.Red);
                    double angle = Angles.Normalize(Math.Atan2(to.z - from.z, to.x - from.x));
                    var shot = new Shot { cueBall = turn, angle = angle, speed = 3.0, sideSpin = 0, topSpin = 0, elevation = 0 };

                    var sw = Stopwatch.StartNew();
                    await WsJson.Send(shooter, new ShotMessage { shot = shot });
                    ResultMessage onShooter = await WsJson.Receive<ResultMessage>(shooter);
                    sw.Stop();
                    latenciesMs.Add(sw.Elapsed.TotalMilliseconds);

                    await WsJson.Receive<ResultMessage>(other);

                    layout = onShooter.result.finalLayout;
                    turn = onShooter.turn;
                }
            }
            catch (Exception e)
            {
                errors.Add(e.GetType().Name + ": " + e.Message);
            }
            finally
            {
                if (white?.State == WebSocketState.Open)
                    await white.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
                if (yellow?.State == WebSocketState.Open)
                    await yellow.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
                white?.Dispose();
                yellow?.Dispose();
            }
        }
    }
}
