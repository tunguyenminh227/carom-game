using System.Text.Json;
using Carom.Shared;

namespace Carom.Server
{
    /// <summary>Tuỳ chọn JSON dùng chung cho mọi gói tin, giống quy ước của tools/PuzzleSolver.</summary>
    public static class Protocol
    {
        public static readonly JsonSerializerOptions Json = new JsonSerializerOptions
        {
            IncludeFields = true,
        };
    }

    /// <summary>Server gửi ngay khi phòng đủ hai người: ai cầm bi nào, ai đánh trước, thế bắt đầu.</summary>
    public class StartMessage
    {
        public string type = "start";
        public BallId yourBall;
        public BallId turn;
        public BallLayout layout;
    }

    /// <summary>Client gửi khi tới lượt mình.</summary>
    public class ShotMessage
    {
        public string type = "shot";
        public Shot shot;
    }

    /// <summary>Server gửi cho cả hai máy sau khi tính xong một cú.</summary>
    public class ResultMessage
    {
        public string type = "result";
        public BallId shooter;
        public Shot shot;
        public ShotResult result = null!;
        public BallId turn;
    }

    /// <summary>Server gửi khi cú đánh bị từ chối (chưa tới lượt, cú không hợp lệ, phòng chưa đủ người...).</summary>
    public class ErrorMessage
    {
        public string type = "error";
        public string message = "";
    }

    /// <summary>Server gửi cho người còn lại khi đối thủ rớt mạng hoặc thoát giữa trận.</summary>
    public class LeftMessage
    {
        public string type = "left";
        public BallId who;
    }
}
