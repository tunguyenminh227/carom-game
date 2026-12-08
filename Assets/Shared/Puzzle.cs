using System;

namespace Carom.Shared
{
    /// <summary>
    /// Một thế bi, lưu ở Assets/Puzzles/{id}.json. Tên trường là tên trong JSON.
    /// Game đọc bằng JsonUtility, công cụ .NET bằng System.Text.Json với IncludeFields = true.
    /// </summary>
    [Serializable]
    public class Puzzle
    {
        /// <summary>Phiên bản định dạng file mới nhất.</summary>
        public const int CurrentVersion = 1;

        /// <summary>Trùng tên file, ví dụ "the-001". Không dùng lại id đã xóa.</summary>
        public string id = "";
        // Không gán sẵn số mới nhất: file thiếu trường này phải đọc ra 0 để phát hiện được.
        public int version;
        /// <summary>Phiên bản vật lý đã dùng để kiểm tra lời giải.</summary>
        public int physicsVersion;

        public string nameVi = "";
        public string nameEn = "";
        public string hintVi = "";
        public string hintEn = "";

        public BallLayout layout;
        public BallId cueBall;
        public int attempts;

        /// <summary>Mỗi phần tử là một cách giải. Phần tử đầu là đáp án hiện cho người chơi.</summary>
        public Shot[] solutions = Array.Empty<Shot>();

        /// <summary>Do bộ giải đo, 0 là chưa có.</summary>
        public double difficulty;
        /// <summary>Do người soạn ghi đè, 0 là không ghi đè.</summary>
        public double difficultyOverride;
    }
}
