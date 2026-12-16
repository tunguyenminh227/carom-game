# Thiết kế lõi vật lý (`Assets/Core`)

Cho task 6–10. Tú đã duyệt, Văn duyệt qua PR. Dữ liệu vào ra và hệ trục theo mục
"Quy tắc dữ liệu chung" trong `CLAUDE.md`.

## 1. Đầu vào, đầu ra

```csharp
ShotResult ShotSimulator.Run(BallLayout layout, Shot shot, bool recordPaths = true);
// Bộ giải truyền recordPaths = false cho nhanh.
```

Hàm thuần: không trạng thái chung, không số ngẫu nhiên, không đồng hồ. `layout` hay `shot`
sai thì ném `ArgumentException`. Bi được phép dính nhau hoặc dính băng (sau cú trước), nên
không dùng `BallLayout.IsValid()` để chặn, chỉ chặn bi chồng lên nhau hoặc ngoài bàn.

## 2. Cách chạy: nhảy theo sự kiện

Giữa hai va chạm, mỗi bi có công thức chính xác `p(t) = p0 + v0·t + ½·a·t²`. Vì vậy không
cần bước thời gian nhỏ:

1. Với mỗi bi, xác định đang trượt, lăn hay đứng yên, và khi nào đổi trạng thái.
2. Tìm sự kiện sớm nhất: đổi trạng thái, chạm băng (bậc 2), chạm bi (bậc 4).
3. Đưa cả ba bi tới đúng lúc đó, xử lý một va chạm, lặp lại.
4. Dừng khi cả ba bi hết di chuyển. Xoáy tại chỗ còn lại thì bỏ.

| | Theo sự kiện (chọn) | Bước cố định 1 ms |
|---|---|---|
| Thời điểm va chạm | Đúng tới sai số của `double` | Phải dò thêm giữa hai bước |
| Bi nhanh xuyên qua nhau | Không thể | Phải xử lý riêng |
| Kết quả phụ thuộc độ dài bước | Không | Có |
| Khối lượng tính một cú | Tối đa 34 đoạn (đo ở mục 8) | Khoảng 10.000 bước cho cú 10 giây |

`CLAUDE.md` trước đây ghi "bước thời gian cố định" để kết quả lặp lại được. Cách này vẫn
giữ điều đó.

Chi tiết bắt buộc:

- **Tìm nghiệm bậc 4:** chia khoảng bằng nghiệm của đạo hàm rồi chia đôi. Không dùng công
  thức Ferrari vì kém ổn định khi bi chạm rất mỏng.
- **Trùng thời điểm:** xử lý từng cái, thứ tự cố định: băng trước bi, số `BallId` nhỏ trước.
- **Bi tì vào băng hoặc bi khác:** sau va chạm luôn tách ra ít nhất 2 mm/s, nếu không sẽ có
  vô số va chạm cực nhỏ.
- **Chặn treo:** quá 5.000 đoạn thì ném lỗi.

## 3. Cú đánh

`speed` đã là vận tốc bi cái nên không mô phỏng cơ. `d` là hướng đánh, `up` = +y,
`right = up × d`:

```
v = speed · d
ω = 5·speed / (2R) · (sideSpin · right×d + topSpin · up×d)
```

`topSpin = 0.4` thì bi lăn ngay. Công thức `×` viết như bình thường; trong hệ trục tay trái
của Unity nó cho đúng chiều quay của Unity.

Bản đầu bỏ qua squirt (bi lệch khỏi hướng cơ khi đánh lệch tâm) và swerve (bi đi cong do
cơ nghiêng). Người chơi ngắm đâu bi đi đó. Thêm sau thì chỉ sửa hàm này.

## 4. Bi trên vải (task 6)

Vận tốc điểm chạm vải: `u = v + ω × (−R·up)`.

| Trạng thái | Gia tốc | Kết thúc sau |
|---|---|---|
| Trượt (`u ≠ 0`) | `−μs·g·û`, hướng không đổi nên đường đi là parabol | `2·abs(u) / (7·μs·g)` |
| Lăn (`u = 0`) | `−μr·g·v̂` | `abs(v) / (μr·g)` |
| Đứng yên | 0 | |

Khi trượt, xoáy ngang đổi theo mô men của lực ma sát. Khi lăn, xoáy ngang bằng `up × v / R`.
Xoáy đứng (ép phê) giảm đều tới 0, không ảnh hưởng đường đi cho tới khi chạm băng hay bi.

## 5. Bi chạm bi (task 7, 9)

`n` là hướng từ bi 1 sang bi 2, `vn` là vận tốc lao vào nhau, `u` là vận tốc trượt giữa hai
mặt bi tại điểm chạm. Xung lực tính trên một đơn vị khối lượng:

```
J  = (1 + e) / 2 · vn
Jt = min(μ(u) · J, abs(u) / 7), ngược chiều u
μ(u) = 0.005 + 0.115 · exp(−0.42 · abs(u))        (dạng của Alciatore, số đo ở task 14)
```

`abs(u)/7` là mức đủ để hết trượt, nên ma sát không bao giờ đẩy ngược. Ma sát này tạo
throw (bi mục tiêu lệch hướng) và truyền xoáy. Thành phần vận tốc thẳng đứng bị bỏ vì
bản đầu bi không nảy.

## 6. Bi chạm băng (task 8, 9, 14)

Mô hình của Mathavan (2010). Mép băng cao hơn tâm bi và bo tròn 4 mm (suy ra từ khoảng cách
chạm 0.030183), nên pháp tuyến chếch lên: `sin θ = (0.037 − R) / (R + 0.004) = 0.1799`.

Băng đẩy bi bằng một xung lực tăng dần, chia thành nhiều bước nhỏ. Mỗi bước tính lại hướng
trượt ở mép băng (`μc`) và ở vải (`μs`), vì băng ép bi xuống nên vải cũng sinh ma sát:

1. Pha nén: tới khi bi hết lao vào băng, cộng dồn công `W`.
2. Pha nở: tới khi băng trả lại `e²·W`.

Khác bài gốc một chỗ: khi ma sát mép băng kéo bi lên mạnh hơn lực ép xuống, bài gốc cho lực
của vải thành số âm; ở đây chặn ở 0 vì vải không hút được bi. Băng carom thấp nên việc này
hay xảy ra.

Giới hạn: mô hình coi bi không rời mặt vải, và theo ghi chú trong mã pooltool thì chỉ đáng tin
khi vận tốc vuông góc vào băng dưới 2,5 m/s. Bi nằm sát băng bị bi khác đập vào thì chưa tả
đúng, vì lõi xử lý từng va chạm một.

## 7. Thông số cần sửa trong `TableSpec` (PR riêng)

| Thông số | Đang có | Đề xuất | Lý do |
|---|---|---|---|
| `SpinningFriction` | 0.044 | 0.0125 | 0.044 làm xoáy giảm khoảng 35 rad/s², thực tế 5–15; 0.0125 cho khoảng 10 |
| `CushionFriction` | 0.2 | 0.4 | Với 0.2, ép phê ngược ở góc 45° làm bi ra rộng hơn, sai chiều |
| `BallFriction` | 0.06 | Ba hệ số của `μ(u)` ở mục 5 | Ma sát giữa hai bi giảm khi trượt nhanh |
| `CushionNoseRadius` | chưa có | 0.004 | Tính pháp tuyến băng |
| `SlidingFriction`, `RollingFriction`, `BallRestitution`, `CushionRestitution` | 0.2, 0.01, 0.95, 0.85 | Giữ | Nằm trong khoảng thực tế của bida lỗ; chỉnh ở task 14 |

`PhysicsVersion` giữ 1 vì chưa có thế bi nào dùng.

## 7b. Thông số sau task 14 (`PhysicsVersion` 2)

Đo từ 14 cú đánh thật trên một bàn (`tests/Core.Tests/Golden`), từng va chạm và từng đoạn lăn
một, rồi chấm lại cả cú. Bàn khác có thể khác.

| Thông số | Trước | Sau |
|---|---|---|
| `SlidingFriction` | 0.2 | 0.24 |
| `RollingFriction` | 0.01 | 0.0055 |
| `SpinningFriction` | 0.0125 | 0.005 |
| `BallFrictionMin`, `Range`, `Decay` | 0.00995, 0.108, 1.088 | 0.005, 0.115, 0.42 |
| `BallRestitution` | 0.95 | 0.95 |
| `CushionRestitution` | 0.85 | 0.89 |
| `CushionFriction` | 0.4 | 0.27 |

Lệch vị trí trong 3 giây đầu (rms, cú đánh được dò lại trong sai số đo, dữ liệu đã sửa thời
gian):

| | Trước | Sau |
|---|---|---|
| 10 cú chính lệch dưới 15 mm | 2 | 8 |
| 4 cú kiểm lệch dưới 15 mm | 0 | 2 |
| Trung vị 10 cú chính | 25 mm | 11 mm |

Còn lệch nhiều: cú 4 và 13 (bi đỏ sát băng), cú 9 (chạm hai băng ở góc bàn), cú 6 (quá nhạy).

## 8. Đã thử bằng bản nháp

| Kiểm tra | Kết quả |
|---|---|
| Quãng đường bi đánh giữa tâm, 0.5 m/s | 0.68131 m, trùng công thức |
| Góc lệch lớn nhất của bi lăn khi chạm bi (không ma sát, `e = 1`) | 33.7° khi cắt 28.1°, trùng Coriolis |
| 20.000 cú ngẫu nhiên | Không treo, bi không xuyên nhau hay xuyên băng (sai số dưới 1e-13 m) |
| Tốc độ trên máy tính | Khoảng 13 µs một cú, không ghi đường đi |
| Thế khai cuộc, quét 21.600 cú | 159 cú ăn điểm |

Góc ra khỏi băng (độ, so với pháp tuyến) của bi lăn 2 m/s, với thông số ở mục 7b:

| Góc tới | Ép phê ngược 0.5 | Không | Ép phê thuận 0.5 |
|---|---|---|---|
| 20° | 0 | 25 | 45 |
| 45° | 50 | 51 | 63 |
| 65° | 75 | 74 | 76 |

Còn nghi ngờ, phải so với bàn thật ở task 13–14:

- Góc tới 65° với ép phê ngược vẫn ra rộng hơn không ép phê.
- Cú 6 m/s dọc bàn chỉ chạm 4 băng (5 băng nếu `RollingFriction = 0.005`). Có thể thấp so
  với bàn carom có sưởi. Nên quay thêm một cú mạnh dọc bàn.

## 9. File và thứ tự làm

| Task | File trong `Assets/Core` | Test trong `tests/Core.Tests` |
|---|---|---|
| 6 | `BallMotion.cs` (trượt, lăn, dừng), `PhysicsParams.cs`, `VecMath.cs` | Quãng đường; vận tốc lúc bắt đầu lăn = 5/7; xoáy cúp, trô, lệch hướng |
| 7 | `Polynomial.cs`, `BallCollision.cs`, `Simulator.cs` | Động lượng giữ nguyên; tách 90° khi `e = 1`, không ma sát; 33.7° khi lăn; bi nhanh không xuyên |
| 8 | `CushionCollision.cs` | Nảy 1 băng, 3 băng; đối xứng giữa 4 băng; năng lượng không tăng (trừ mức tách 2 mm/s) |
| 9 | `CueStrike.cs` | Đánh ở 0.4R thì lăn ngay; trô đi tới, cúp lùi lại; ép phê thuận mở góc, ngược thu góc ở 20° và 45° |
| 10 | `ScoreRule.cs`, `PathRecorder.cs`, `ShotSimulator.cs` | Đủ ca ăn điểm và các `MissReason`; `finalLayout` trùng điểm cuối |

Luật điểm: đếm số lần bi cái chạm băng (chạm lại cùng một băng vẫn tính) trước lần đầu
chạm bi mục tiêu thứ hai; từ 3 trở lên là ăn điểm. Chạm lại ngay băng vừa chạm với lực dưới
0,05 m/s thì không tính, vì đó là bi còn trô tì vào băng chứ không phải nảy ra rồi vào lại.

Để thử từng phần, hàm nội bộ nhận `PhysicsParams`; mặc định lấy từ `TableSpec`. Task 14
cũng dùng nó để dò thông số.

## 10. Nguồn

- [Lý thuyết pooltool](https://ekiefl.github.io/2020/04/24/pooltool-theory/): mục 4, 6.
  Trang này chưa viết phần cú đánh.
- [Alciatore, Pool and Billiards Physics Principles](https://drdavepoolinfo.com/physics_articles/Alciatore_pool_physics_article.pdf):
  mục 3, 5 và các mốc kiểm tra. Bài không ghi số của `μ(u)`; ba số lấy từ mã pooltool.
- [Khoảng giá trị thực tế](https://drdavepoolinfo.com/faq/physics/physical-properties/), đo trên bida lỗ.
- Mathavan, Jackson, Parkin (2010), doi:10.1243/09544062JMES1964. Chưa đọc được bài gốc; công thức
  lấy qua [mã nguồn pooltool](https://github.com/ekiefl/pooltool/blob/main/pooltool/physics/resolve/ball_cushion/mathavan_2010/model.py).
- Trước task 14 dùng [Han 2005](https://link.springer.com/article/10.1007/BF02919180): trang đòi đăng nhập nên
  chưa đọc được bài gốc. Công thức lấy qua
  [mã nguồn pooltool](https://github.com/ekiefl/pooltool/blob/main/pooltool/physics/resolve/ball_cushion/han_2005/model.py),
  nơi tác giả ghi theo bài đó.
