#nullable enable
using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Carom.Server
{
    /// <summary>Gửi/nhận trọn một gói JSON qua WebSocket khi đã biết trước kiểu gói sẽ nhận.
    /// Dùng ở phía khách (--selftest, --loadtest); GameRoom tự đọc vì còn phải xem "type"
    /// trước khi biết nên đọc thành kiểu nào.</summary>
    public static class WsJson
    {
        public static async Task<T> Receive<T>(WebSocket socket)
        {
            var buffer = new byte[8192];
            using var ms = new MemoryStream();
            WebSocketReceiveResult result;
            do
            {
                result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                if (result.MessageType == WebSocketMessageType.Close)
                    throw new WebSocketException(WebSocketError.ConnectionClosedPrematurely, "Đối phương đóng kết nối giữa chừng.");
                ms.Write(buffer, 0, result.Count);
            } while (!result.EndOfMessage);

            string json = Encoding.UTF8.GetString(ms.ToArray());
            return JsonSerializer.Deserialize<T>(json, Protocol.Json)
                ?? throw new InvalidOperationException("Gói rỗng: " + json);
        }

        public static Task Send<T>(WebSocket socket, T message)
        {
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(message, Protocol.Json);
            return socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }
}
