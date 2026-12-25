using System;
using System.Collections.Generic;
using System.Globalization;

namespace Carom.Core
{
    /// <summary>Tier phần thưởng trên vòng quay, từ thấp đến cao.</summary>
    public enum PrizeTier { Common = 0, Rare = 1, Epic = 2, Mythic = 3, Legend = 4 }

    /// <summary>Kết quả một lượt quay: ô trên đĩa và id cây cơ trúng.</summary>
    public readonly struct PrizeSpin
    {
        public readonly int Sector;
        public readonly PrizeTier Tier;
        public readonly string PrizeId;

        public PrizeSpin(int sector, PrizeTier tier, string prizeId)
        {
            Sector = sector; Tier = tier; PrizeId = prizeId;
        }
    }

    /// <summary>Kết quả nhận một phần thưởng: cây mới mở, hoặc cây đã có nên đổi ra mảnh cơ.</summary>
    public readonly struct PrizeClaim
    {
        public readonly string PrizeId;
        public readonly PrizeTier Tier;
        /// <summary>Số mảnh cơ được bù; bằng 0 khi là cây mới.</summary>
        public readonly int Shards;
        /// <summary>Mã pattern của cây Legend vừa nhận, 1 đến 999; 0 ở các tier khác.</summary>
        public readonly int Pattern;
        public bool IsNew => Shards == 0;

        public PrizeClaim(string prizeId, PrizeTier tier, int shards, int pattern = 0)
        {
            PrizeId = prizeId; Tier = tier; Shards = shards; Pattern = pattern;
        }
    }

    /// <summary>Mã pattern (task 65): chỉ cây Legend có. Mỗi lần nhận Legend là một cây riêng với một mã riêng, nên
    /// một người có thể giữ nhiều cây cùng tên. Mã ra vân thế nào là việc của App.</summary>
    public static class CuePatterns
    {
        public const int MaxCode = 999;

        public static bool HasPattern(PrizeTier tier) => tier == PrizeTier.Legend;
    }

    /// <summary>
    /// Luật vòng quay thưởng (task 63). Đĩa có 20 ô bằng nhau, mỗi ô 5%, nên tỉ lệ người chơi thấy trên
    /// đĩa chính là tỉ lệ thật: chọn ngẫu nhiên một ô, rồi chọn đều một cây trong tier của ô đó.
    /// Muốn đổi tỉ lệ thì đổi <see cref="Sectors"/> và vẽ lại đĩa (ORDER trong Carom_PrizeWheel.blend).
    /// </summary>
    public static class PrizeWheelRules
    {
        const PrizeTier C = PrizeTier.Common, R = PrizeTier.Rare, E = PrizeTier.Epic, M = PrizeTier.Mythic, L = PrizeTier.Legend;

        static readonly PrizeTier[] sectors = { C, R, C, E, C, R, C, M, R, C, E, R, C, R, M, C, R, E, C, L };

        /// <summary>Tier từng ô, theo chiều kim đồng hồ nhìn từ trước; ô 0 ở đỉnh khi đĩa ở góc 0.</summary>
        public static IReadOnlyList<PrizeTier> Sectors => sectors;

        public const int TierCount = 5;

        /// <summary>Tỉ lệ trúng của một tier, phần trăm.</summary>
        public static double Percent(PrizeTier tier)
        {
            int n = 0;
            foreach (PrizeTier t in sectors) if (t == tier) n++;
            return 100.0 * n / sectors.Length;
        }

        // Mảnh cơ (task 64), theo tier từ Common đến Legend. Mỗi ngày một lượt thì đủ 12 cây sau khoảng 74 ngày
        // (trung vị mô phỏng); không có mảnh thì khoảng 206 ngày.
        static readonly int[] duplicateShards = { 10, 20, 40, 60, 100 };
        static readonly int[] shardPrices = { 100, 100, 200, 300, 500 };

        /// <summary>Số mảnh cơ được bù khi trúng cây đã có. Luôn lớn hơn 0.</summary>
        public static int DuplicateShards(PrizeTier tier) => duplicateShards[(int)tier];

        /// <summary>Số mảnh cơ để đổi lấy một cây tự chọn.</summary>
        public static int ShardPrice(PrizeTier tier) => shardPrices[(int)tier];

        /// <summary>Quay một lượt. <paramref name="pool"/>[tier] là id các cây của tier đó, tier nào cũng phải có cây.</summary>
        public static PrizeSpin Spin(IReadOnlyList<IReadOnlyList<string>> pool, Random random)
        {
            if (pool == null) throw new ArgumentNullException(nameof(pool));
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (pool.Count != TierCount) throw new ArgumentException("Cần đủ " + TierCount + " tier.", nameof(pool));
            // Kiểm tra trước khi bốc: tier trống mà lặng lẽ bỏ qua thì tỉ lệ ghi trên bảng sẽ sai.
            for (int i = 0; i < TierCount; i++)
                if (pool[i] == null || pool[i].Count == 0) throw new ArgumentException("Tier " + (PrizeTier)i + " chưa có cây nào.", nameof(pool));

            int sector = random.Next(sectors.Length);
            PrizeTier tier = sectors[sector];
            IReadOnlyList<string> prizes = pool[(int)tier];
            return new PrizeSpin(sector, tier, prizes[random.Next(prizes.Count)]);
        }
    }

    /// <summary>
    /// Phần lưu trên máy của vòng quay: ngày đã quay gần nhất, kết quả lượt đó, các cây trúng chưa nhận, các
    /// cây đã nhận và số mảnh cơ.
    ///
    /// Mỗi ngày (giờ Việt Nam, UTC+7, như Thế ngày) một lượt miễn phí, không cộng dồn. Chỉ cần nhớ ngày
    /// lớn nhất đã quay: mở lại app hay chỉnh giờ lùi đều không vượt qua ngày đó nên không thêm lượt. Chỉnh
    /// giờ tới thì dùng trước lượt của ngày sau, rồi bị khoá tới khi ngày thật vượt qua. Không chặn được
    /// xoá dữ liệu app hay sửa file lưu, vì chưa có server.
    ///
    /// Lượt bị trừ và kết quả được ghi cùng lúc, trước khi đĩa quay; tắt app giữa chừng vẫn còn kết quả.
    ///
    /// Nhận đúng một lần (task 64): cây chờ nhận, cây đã nhận và mảnh cơ nằm chung MỘT chuỗi lưu. Tắt app trước
    /// khi ghi thì còn nguyên bản cũ và nhận lại từ đầu, tắt sau khi ghi thì đã nhận xong; không có trạng thái
    /// "đã mở khoá mà vẫn còn chờ". Đừng tách ba thứ này ra nhiều chỗ lưu.
    /// </summary>
    public sealed class PrizeWheelState
    {
        const string Version = "3";
        /// <summary>Bản của task 64: 9 trường đầu, chưa có mã pattern.</summary>
        const string VersionWithoutPatterns = "2";
        /// <summary>Bản của task 63: 6 trường đầu, chưa có mảnh cơ và cây đã nhận.</summary>
        const string VersionWithoutClaims = "1";
        const int MaxShards = 1000000;
        const int NeverSpun = -1;
        static readonly DateTime Epoch = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

        readonly List<string> unclaimed = new List<string>();
        readonly List<Copy> owned = new List<Copy>();

        /// <summary>Một cây đã nhận. Pattern bằng 0 khi tier không có pattern, hoặc Legend từ bản trước task 65 chưa bốc mã.</summary>
        readonly struct Copy
        {
            public readonly string Id;
            public readonly int Pattern;
            public Copy(string id, int pattern) { Id = id; Pattern = pattern; }
            public override string ToString() => Pattern == 0 ? Id : Id + ":" + Pattern.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Số ngày từ 1/1/2026 của lần quay gần nhất.</summary>
        int lastSpinDay = NeverSpun;

        /// <summary>Ô và cây trúng của lượt gần nhất; id rỗng khi chưa quay lần nào.</summary>
        public int LastSector { get; private set; }
        public string LastPrizeId { get; private set; } = "";

        /// <summary>Người chơi đã thấy kết quả lượt gần nhất chưa. Tắt app lúc đĩa đang quay thì còn false.</summary>
        public bool LastRevealed { get; private set; } = true;

        /// <summary>Số mảnh được bù ở lượt gần nhất; 0 là trúng cây mới. Chỉ đúng sau <see cref="ClaimAll"/>.</summary>
        public int LastShards { get; private set; }

        /// <summary>Mã pattern của cây trúng ở lượt gần nhất, 0 khi cây đó không có pattern. Chỉ đúng sau <see cref="ClaimAll"/>.</summary>
        public int LastPattern { get; private set; }

        /// <summary>Cây đã trúng mà chưa nhận, theo thứ tự trúng (có thể trùng).</summary>
        public IReadOnlyList<string> Unclaimed => unclaimed;

        /// <summary>Số mảnh cơ đang có.</summary>
        public int Shards { get; private set; }

        /// <summary>Cây đã mở nhờ vòng quay hoặc đổi mảnh.</summary>
        public bool Owns(string prizeId) => owned.Exists(c => c.Id == prizeId);

        /// <summary>Mã pattern các cây cùng id đang có, theo thứ tự nhận. Rỗng khi chưa có cây hoặc cây không có pattern.</summary>
        public List<int> Patterns(string prizeId)
        {
            var codes = new List<int>();
            foreach (Copy c in owned) if (c.Id == prizeId && c.Pattern != 0) codes.Add(c.Pattern);
            return codes;
        }

        /// <summary>Số ngày từ 1/1/2026 theo giờ Việt Nam.</summary>
        public static int DayIndex(DateTime utcNow) => (int)Math.Floor((utcNow - Epoch + VietnamOffset).TotalDays);

        public int TurnsLeft(DateTime utcNow) => Math.Max(0, DayIndex(utcNow)) > lastSpinDay ? 1 : 0;

        /// <summary>Còn bao lâu có lượt mới; bằng 0 khi đang có lượt.</summary>
        public TimeSpan UntilNextTurn(DateTime utcNow)
        {
            if (TurnsLeft(utcNow) > 0) return TimeSpan.Zero;
            return Epoch.AddDays(lastSpinDay + 1) - VietnamOffset - utcNow;
        }

        /// <summary>Dùng lượt hôm nay và ghi kết quả. Hết lượt thì trả về false, không đổi gì.
        /// Gọi xong phải lưu <see cref="Serialize"/> rồi mới cho đĩa quay.</summary>
        public bool TrySpin(DateTime utcNow, IReadOnlyList<IReadOnlyList<string>> pool, Random random, out PrizeSpin spin)
        {
            spin = default;
            if (TurnsLeft(utcNow) == 0) return false;
            spin = PrizeWheelRules.Spin(pool, random);
            lastSpinDay = Math.Max(0, DayIndex(utcNow));
            LastSector = spin.Sector;
            LastPrizeId = spin.PrizeId;
            LastRevealed = false;
            LastShards = 0;
            LastPattern = 0;
            unclaimed.Add(spin.PrizeId);
            return true;
        }

        public void MarkRevealed() => LastRevealed = true;

        /// <summary>
        /// Nhận mọi phần thưởng đang chờ, theo thứ tự trúng: cây chưa có thì mở, cây đã có thì đổi ra mảnh cơ.
        /// Trúng một cây hai lần liền thì lần đầu mở, lần sau ra mảnh. Riêng Legend lần nào cũng ra thêm một cây với mã
        /// pattern mới; muốn lấy mảnh thì tự phân tách (<see cref="TryDismantle"/>). Gọi xong phải lưu <see cref="Serialize"/>.
        /// </summary>
        /// <param name="tierOf">Tier của cây, null khi không biết cây này; cây đó được giữ lại trong danh sách chờ.</param>
        /// <param name="ownedElsewhere">Cây có sẵn hoặc mở bằng cách khác (cửa hàng, rank).</param>
        public List<PrizeClaim> ClaimAll(Func<string, PrizeTier?> tierOf, Func<string, bool> ownedElsewhere, Random random)
        {
            if (tierOf == null) throw new ArgumentNullException(nameof(tierOf));
            if (ownedElsewhere == null) throw new ArgumentNullException(nameof(ownedElsewhere));
            if (random == null) throw new ArgumentNullException(nameof(random));
            var claims = new List<PrizeClaim>();
            var unknown = new List<string>();
            for (int i = 0; i < unclaimed.Count; i++)
            {
                string id = unclaimed[i];
                PrizeTier? tier = tierOf(id);
                if (tier == null) { unknown.Add(id); continue; }
                int shards = 0, pattern = 0;
                if (CuePatterns.HasPattern(tier.Value)) pattern = NewPattern(id, random);
                if (pattern != 0) owned.Add(new Copy(id, pattern));
                else if (Owns(id) || ownedElsewhere(id))
                {
                    shards = PrizeWheelRules.DuplicateShards(tier.Value);
                    Shards = Math.Min(MaxShards, Shards + shards);
                }
                else owned.Add(new Copy(id, 0));
                claims.Add(new PrizeClaim(id, tier.Value, shards, pattern));
                // Lượt gần nhất luôn nằm cuối danh sách chờ.
                if (i == unclaimed.Count - 1 && id == LastPrizeId) { LastShards = shards; LastPattern = pattern; }
            }
            unclaimed.Clear();
            unclaimed.AddRange(unknown);
            return claims;
        }

        /// <summary>Mã chưa có ở cây nào cùng id, 0 khi đã đủ 999 mã (lúc đó trúng tiếp thì ra mảnh).</summary>
        int NewPattern(string id, Random random)
        {
            List<int> taken = Patterns(id);
            if (taken.Count >= CuePatterns.MaxCode) return 0;
            int code = random.Next(1, CuePatterns.MaxCode + 1);
            while (taken.Contains(code)) code = code % CuePatterns.MaxCode + 1;
            return code;
        }

        /// <summary>Bốc mã cho cây Legend nhận từ bản trước task 65. Trả về true khi có đổi, lúc đó phải lưu.</summary>
        public bool AssignMissingPatterns(Func<string, PrizeTier?> tierOf, Random random)
        {
            bool changed = false;
            for (int i = 0; i < owned.Count; i++)
            {
                Copy c = owned[i];
                PrizeTier? tier = tierOf(c.Id);
                if (c.Pattern != 0 || tier == null || !CuePatterns.HasPattern(tier.Value)) continue;
                int code = NewPattern(c.Id, random);
                if (code == 0) continue;
                owned[i] = new Copy(c.Id, code);
                if (c.Id == LastPrizeId && LastShards == 0) LastPattern = code;
                changed = true;
            }
            return changed;
        }

        /// <summary>Phân tách một cây Legend lấy mảnh cơ, bằng số mảnh bù khi trùng. Cây cuối cùng của mỗi loại thì giữ lại
        /// để không mất hẳn. Không được thì trả về false, không đổi gì. Gọi xong phải lưu <see cref="Serialize"/>.</summary>
        public bool TryDismantle(string prizeId, int pattern, PrizeTier tier)
        {
            if (pattern == 0 || !CuePatterns.HasPattern(tier) || Patterns(prizeId).Count < 2) return false;
            int i = owned.FindIndex(c => c.Id == prizeId && c.Pattern == pattern);
            if (i < 0) return false;
            owned.RemoveAt(i);
            Shards = Math.Min(MaxShards, Shards + PrizeWheelRules.DuplicateShards(tier));
            return true;
        }

        /// <summary>Đổi mảnh lấy một cây chưa có; Legend thì kèm mã pattern mới. Thiếu mảnh hoặc đã có cây thì trả về false,
        /// không đổi gì. Gọi xong phải lưu <see cref="Serialize"/>.</summary>
        public bool TryExchange(string prizeId, PrizeTier tier, bool ownedElsewhere, Random random)
        {
            int price = PrizeWheelRules.ShardPrice(tier);
            if (string.IsNullOrEmpty(prizeId) || ownedElsewhere || Owns(prizeId) || Shards < price) return false;
            Shards -= price;
            owned.Add(new Copy(prizeId, CuePatterns.HasPattern(tier) ? NewPattern(prizeId, random) : 0));
            return true;
        }

        /// <summary>Trả lại lượt hôm nay, giữ cây và mảnh. Chỉ dùng khi thử.</summary>
        public void ForgetSpinDay()
        {
            lastSpinDay = NeverSpun;
            LastRevealed = true;
        }

        /// <summary>Bỏ mọi cây đã nhận, cây chờ nhận và mảnh, giữ ngày đã quay. Chỉ dùng khi thử.</summary>
        public void ForgetPrizes()
        {
            unclaimed.Clear();
            owned.Clear();
            Shards = 0;
            LastRevealed = true;
        }

        /// <summary>Một dòng chữ để lưu. Cây có pattern ghi là id:mã. Id cây chỉ gồm chữ, số, gạch nối nên không đụng dấu ngăn.</summary>
        public string Serialize() => string.Join("|", Version, lastSpinDay.ToString(CultureInfo.InvariantCulture),
            LastSector.ToString(CultureInfo.InvariantCulture), LastPrizeId, LastRevealed ? "1" : "0", string.Join(",", unclaimed),
            Shards.ToString(CultureInfo.InvariantCulture), string.Join(",", owned), LastShards.ToString(CultureInfo.InvariantCulture),
            LastPattern.ToString(CultureInfo.InvariantCulture));

        /// <summary>Đọc lại chuỗi của <see cref="Serialize"/>, kể cả chuỗi của task 63 và 64. Chuỗi rỗng là người chơi mới. Trả về false khi chuỗi hỏng.</summary>
        public static bool TryParse(string text, out PrizeWheelState state)
        {
            state = new PrizeWheelState();
            if (string.IsNullOrEmpty(text)) return true;
            string[] f = text.Split('|');
            bool old = f[0] == VersionWithoutClaims;
            bool noPatterns = f[0] == VersionWithoutPatterns;
            int shards = 0, lastShards = 0, lastPattern = 0;
            if (f.Length != (old ? 6 : noPatterns ? 9 : 10) || (!old && !noPatterns && f[0] != Version)
                || !int.TryParse(f[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int day) || day < NeverSpun
                || !int.TryParse(f[2], NumberStyles.None, CultureInfo.InvariantCulture, out int sector) || sector >= PrizeWheelRules.Sectors.Count
                || (!old && (!int.TryParse(f[6], NumberStyles.None, CultureInfo.InvariantCulture, out shards)
                    || !int.TryParse(f[8], NumberStyles.None, CultureInfo.InvariantCulture, out lastShards)))
                || (!old && !noPatterns && !TryParsePattern(f[9], 0, out lastPattern)))
                return false;
            state.lastSpinDay = day;
            state.LastSector = sector;
            state.LastPrizeId = f[3];
            state.LastRevealed = f[4] != "0";
            AddIds(state.unclaimed, f[5]);
            if (old) return true;
            state.Shards = Math.Min(MaxShards, shards);
            foreach (string entry in f[7].Split(','))
            {
                if (entry.Length == 0) continue;
                int colon = entry.IndexOf(':');
                int pattern = 0;
                if (colon >= 0 && !TryParsePattern(entry.Substring(colon + 1), 1, out pattern)) return false;
                state.owned.Add(new Copy(colon < 0 ? entry : entry.Substring(0, colon), pattern));
            }
            state.LastShards = lastShards;
            state.LastPattern = lastPattern;
            return true;
        }

        static bool TryParsePattern(string text, int min, out int code) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out code) && code >= min && code <= CuePatterns.MaxCode;

        static void AddIds(List<string> list, string text)
        {
            foreach (string id in text.Split(',')) if (id.Length > 0) list.Add(id);
        }
    }

    /// <summary>
    /// Chuyển động của đĩa. Góc tính bằng độ, dương là ngược chiều kim đồng hồ nhìn từ trước. Đĩa quay theo
    /// chiều kim (góc giảm) và luôn dừng ở ô đã chọn sẵn; hình ảnh chỉ diễn lại kết quả.
    /// </summary>
    public static class PrizeWheelMotion
    {
        public const double SectorAngle = 18.0;

        /// <summary>Dừng lệch giữa ô nhiều nhất chừng này: từ 7 độ thì kim chạm chốt ở ranh giới ô.</summary>
        public const double MaxOffset = 5.0;

        /// <summary>Phần đầu thời gian dùng để tăng tốc.</summary>
        const double RampUp = 0.08;
        /// <summary>Số mũ giảm tốc: càng lớn thì càng chậm lâu ở cuối.</summary>
        const double Brake = 2.4;

        /// <summary>Ô đang nằm dưới kim.</summary>
        public static int SectorAt(double angle)
        {
            int n = PrizeWheelRules.Sectors.Count;
            int i = (int)Math.Round(angle / SectorAngle) % n;
            return i < 0 ? i + n : i;
        }

        /// <summary>Góc dừng: quay theo chiều kim ít nhất <paramref name="fullTurns"/> vòng rồi tới
        /// <paramref name="sector"/>, lệch giữa ô <paramref name="offset"/> độ.</summary>
        public static double StopAngle(double startAngle, int sector, double offset, int fullTurns)
        {
            offset = Math.Max(-MaxOffset, Math.Min(MaxOffset, offset));
            double target = sector * SectorAngle + offset;
            double turns = Math.Floor((startAngle - target) / 360.0);
            return target + (turns - fullTurns) * 360.0;
        }

        /// <summary>Phần quãng đường đã đi (0..1) ở phần thời gian <paramref name="t"/> (0..1).</summary>
        public static double Progress(double t)
        {
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            double total = RampUp / 2 + (1 - RampUp) / (Brake + 1);
            if (t < RampUp) return t * t / (2 * RampUp) / total;
            double left = (1 - t) / (1 - RampUp);
            return 1 - (1 - RampUp) / (Brake + 1) * Math.Pow(left, Brake + 1) / total;
        }
    }
}
