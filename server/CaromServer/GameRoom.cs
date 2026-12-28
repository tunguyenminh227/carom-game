#nullable enable
using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Carom.Core;
using Carom.Shared;

namespace Carom.Server
{
    /// <summary>
    /// Một trận giữa đúng hai người: người thứ nhất cầm bi trắng, người thứ hai cầm bi vàng,
    /// giữ nguyên suốt trận như luật carom thật. Ăn điểm thì đánh tiếp, không ăn thì đổi lượt.
    /// Phòng tự tính cú đánh bằng <see cref="ShotSimulator"/> — cùng lõi vật lý App dùng, nên
    /// đường bi hai máy luôn khớp nhau mà không cần gửi cả đường đi qua mạng.
    /// </summary>
    public sealed class GameRoom
    {
        private readonly object gate = new object();
        private WebSocket? white;
        private WebSocket? yellow;
        private BallLayout layout = StandardLayout();
        private BallId turn = BallId.White;
        private bool started;
        private bool ended;

        /// <summary>
        /// Gọi đúng một lần khi phòng kết thúc, dù đang chờ người thứ hai hay đang đánh dở —
        /// để CaromServerHost biết mà bỏ tham chiếu phòng chờ, không kẹt người sau vào phòng chết.
        /// </summary>
        public Action? OnEnded;

        /// <summary>Thế bắt đầu tạm thời, chờ chốt theo luật carom 3 băng thật (việc 59 kế tiếp).</summary>
        private static BallLayout StandardLayout() => new BallLayout(
            white: new Vec3(-TableSpec.Length / 4, 0, 0.1),
            yellow: new Vec3(-TableSpec.Length / 4, 0, -0.1),
            red: new Vec3(TableSpec.Length / 4, 0, 0));

        public async Task Join(WebSocket socket)
        {
            BallId playerBall;
            bool justFilled;
            lock (gate)
            {
                if (white == null) { white = socket; playerBall = BallId.White; }
                else if (yellow == null) { yellow = socket; playerBall = BallId.Yellow; }
                else
                {
                    _ = RejectAsync(socket);
                    return;
                }

                justFilled = white != null && yellow != null && !started;
                if (justFilled) started = true;
            }

            if (justFilled)
            {
                await SendAsync(white!, new StartMessage { yourBall = BallId.White, turn = turn, layout = layout });
                await SendAsync(yellow!, new StartMessage { yourBall = BallId.Yellow, turn = turn, layout = layout });
            }

            await ReceiveLoop(socket, playerBall);
        }

        private static async Task RejectAsync(WebSocket socket)
        {
            await SendAsync(socket, new ErrorMessage { message = "Phòng đã đủ hai người." });
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "room full", CancellationToken.None);
        }

        private async Task ReceiveLoop(WebSocket socket, BallId playerBall)
        {
            var buffer = new byte[8192];
            try
            {
                while (socket.State == WebSocketState.Open)
                {
                    using var ms = new MemoryStream();
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
                            return;
                        }
                        ms.Write(buffer, 0, result.Count);
                    } while (!result.EndOfMessage);

                    await HandleMessage(playerBall, socket, Encoding.UTF8.GetString(ms.ToArray()));
                }
            }
            catch (WebSocketException)
            {
                // Rớt mạng đột ngột (rút mạng, tắt app...): HandlePlayerLeft lo phần dọn dẹp.
            }
            finally
            {
                await HandlePlayerLeft(playerBall);
            }
        }

        /// <summary>
        /// Gọi khi vòng nhận của một bên kết thúc, dù do chủ động thoát, rớt mạng, hay (lúc chờ
        /// một mình) bỏ dở trước khi có người thứ hai. Chỉ dọn dẹp đúng một lần cho cả phòng.
        /// </summary>
        private async Task HandlePlayerLeft(BallId playerBall)
        {
            WebSocket? other = null;
            lock (gate)
            {
                if (ended) return;
                ended = true;
                if (started) other = playerBall == BallId.White ? yellow : white;
            }

            if (other != null && other.State == WebSocketState.Open)
            {
                try
                {
                    await SendAsync(other, new LeftMessage { who = playerBall });
                }
                catch (WebSocketException)
                {
                    // Người kia cũng vừa rớt mạng gần như cùng lúc — không còn ai để báo.
                }
            }

            OnEnded?.Invoke();
        }

        private async Task HandleMessage(BallId playerBall, WebSocket socket, string json)
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            string? type = doc.RootElement.TryGetProperty("type", out JsonElement t) ? t.GetString() : null;
            if (type != "shot")
            {
                await SendAsync(socket, new ErrorMessage { message = $"Không hiểu loại gói: {type}" });
                return;
            }

            ShotMessage msg = JsonSerializer.Deserialize<ShotMessage>(json, Protocol.Json)
                ?? throw new InvalidDataException("Gói shot rỗng.");

            string? error = null;
            ShotResult? result = null;
            BallId turnAfter = default;

            lock (gate)
            {
                if (!started) error = "Phòng chưa đủ người.";
                else if (ended) error = "Trận đã kết thúc (người kia đã rời).";
                else if (playerBall != turn) error = "Chưa tới lượt bạn.";
                else if (msg.shot.cueBall != playerBall) error = "Phải đánh bằng đúng bi cái của mình.";
                else if (!msg.shot.IsValid()) error = "Cú đánh không hợp lệ.";

                if (error == null)
                {
                    try
                    {
                        result = ShotSimulator.Run(layout, msg.shot);
                    }
                    catch (ArgumentException e)
                    {
                        error = e.Message;
                    }

                    if (result != null)
                    {
                        layout = result.finalLayout;
                        if (!result.scored) turn = Other(turn);
                        turnAfter = turn;
                    }
                }
            }

            if (error != null)
            {
                await SendAsync(socket, new ErrorMessage { message = error });
                return;
            }

            var resultMsg = new ResultMessage
            {
                shooter = playerBall,
                shot = msg.shot,
                result = result!,
                turn = turnAfter,
            };
            await Task.WhenAll(SendAsync(white!, resultMsg), SendAsync(yellow!, resultMsg));
        }

        private static BallId Other(BallId ball) => ball == BallId.White ? BallId.Yellow : BallId.White;

        private static Task SendAsync<T>(WebSocket socket, T message)
        {
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(message, Protocol.Json);
            return socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }
}
