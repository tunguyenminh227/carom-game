# Menu và UI: prototype style (task 48)

Prototype hình ảnh cho menu và UI trong trận, làm sau phác thảo bố cục ở
[menu-ui.md](menu-ui.md). Bố cục và luồng màn hình giữ theo task 47. File này chốt phần nhìn:
màu, chữ, nền nút, icon, logo, huy hiệu rank.

Bản tiếng Anh (EN) là bản đã duyệt style mới. Bản tiếng Việt (VI) vẫn là style phẳng cũ, giữ
lại để so sánh và lấy chữ tiếng Việt.

Mọi thứ nằm trong [menu-ui/prototype/](menu-ui/prototype/):

| Thư mục | Nội dung |
|---|---|
| `anh/` | Ảnh chụp từng màn, 2x, WebP |
| `nguon/` | Mã nguồn từng màn (`.dc.html`), `canvas.json` (vị trí, tên màn) và `dcrender.mjs` để dựng lại |
| `logo/` | Logo V1 và V2, PNG nền trong suốt và SVG |
| `rank-icons/` | 38 icon rank kiểu cờ treo, SVG, kèm [README](menu-ui/prototype/rank-icons/README.md) |

## Bảng màu và chữ

| Vai trò | Màu |
|---|---|
| Nền phòng | `#1C1B20`, gradient tròn gỗ tối `#3b2a21` → `#0f0c0d` |
| Gỗ walnut | `#3A2A20`, tấm gỗ `#5c3d27` → `#1e120a` có vân |
| Đồng (viền, chữ phụ) | `#B08D57`, sáng `#D9B98A` |
| Ngà (chữ chính) | `#ECE6DA`, trên tấm gỗ dùng `#f3e3c3` |
| Vải bàn | `#2F6B4F` |
| Tấm đỏ rượu | gradient tròn `#9c3442` → `#651d29` → `#34090f` |
| Vàng đúc (tiêu đề, nút chính) | gradient `#fff3d2` → `#f0cf86` → `#c28d42` → `#8a5a22` |

Chữ, đều là font OFL, dùng được trong game:

- Tiêu đề: **Playfair Display** 700/900.
- Chữ thường: **Be Vietnam Pro** 400–800 (đủ dấu tiếng Việt).
- Chữ "3-CUSHION" trên logo: **Montserrat** 800.

## Thành phần

| Thành phần | Dùng cho | Mô tả |
|---|---|---|
| Tấm đỏ viền vàng | Nút quan trọng nhất của màn (Ranked), hộp thoại, bảng cài đặt, thông báo kết quả | Góc lõm, viền vàng gradient, bóng đổ dưới, vệt sáng chạy qua 4,5 s |
| Tấm gỗ viền vàng | Nút phụ, thẻ puzzle, thẻ cơ | Như trên nhưng nền gỗ có vân |
| Tấm vàng | Nút hành động chính (Resume, Next shot, Continue, Find match) | Nền vàng đúc, chữ nâu đậm |
| Đồng xu | Icon trong nút, nút tròn (cài đặt, quay lại, đóng) | Vành vàng, lòng đỏ rượu hoặc vàng, icon nét |
| Viên thuốc | Số coin, chuỗi ngày, rank nhỏ, tab lọc | Bo tròn hết, nền đỏ rượu hoặc vàng khi đang chọn |

Nút nhấn: nổi lên 2 px khi trỏ vào, lún xuống 2 px khi bấm.

Trong Unity các tấm này nên làm thành sprite 9-slice (góc lõm và viền ở phần không giãn).
Vệt sáng chạy qua là một sprite riêng có mask, có thể bỏ nếu máy yếu.

## Các màn

| Màn | Ảnh EN | Ghi chú |
|---|---|---|
| 1. Menu chính | ![](menu-ui/prototype/anh/MenuChinhEn.webp) | Thứ tự nút: Ranked (tấm đỏ lớn), Daily Puzzle (gỗ, có chuỗi ngày), Puzzles + Lessons, Cues. Cài đặt ở góc phải trên. `MenuChinhEnV2` giống hệt, chỉ khác logo V2 |
| 2. Danh sách puzzle | ![](menu-ui/prototype/anh/ChonTheEn.webp) | Thẻ gỗ có bàn mini; độ khó bằng ◆; nút Continue lên thanh tiêu đề |
| 3. Cài đặt | ![](menu-ui/prototype/anh/CaiDatEn.webp) | Các dòng trong một tấm đỏ, icon đồng xu |
| 4. Tạm dừng | ![](menu-ui/prototype/anh/TamDungEn.webp) | Resume là tấm vàng; số lượt bằng chấm bi đỏ |
| 5a. Trong trận: ngắm | ![](menu-ui/prototype/anh/TranNgamEn.webp) | Chỉ giữ cài đặt (trái trên), chọn điểm đánh (phải trên), thanh lực kéo cây cơ (phải). Không có nút bắn: thả thanh lực là bắn |
| 5b. Sau cú đánh | ![](menu-ui/prototype/anh/TranSauCuEn.webp) | Kết quả trong tấm đỏ; Replay, Hint bằng gỗ; Next shot bằng vàng |
| 7. Ranked (PVP) | ![](menu-ui/prototype/anh/PvpEn.webp) | Thẻ người chơi, thanh tiến độ lên bậc, Find match, bảng xếp hạng Global/Friends |
| 7b. Ranked: trong trận | ![](menu-ui/prototype/anh/PvpMatchEn.webp) ![](menu-ui/prototype/anh/PvpMatchEn_opp.webp) | Như màn 5a, thêm bảng điểm phía trên, không đè mặt vải: tên, huy hiệu rank, bi cái của từng người (trắng, vàng), tỉ số, race to 15, số lượt. Người đang đánh có thanh đếm giờ 30 s dưới tấm tên. Lượt đối thủ (ảnh 2) ẩn cây cơ, quả bi chọn điểm đánh, thanh lực |
| 8. Cây cơ | ![](menu-ui/prototype/anh/CueEn.webp) | 6 cây cơ chỉ khác hình, cùng vật lý. Mua bằng coin hoặc mở theo rank |
| Logo | ![](menu-ui/prototype/anh/LogoV1.webp) ![](menu-ui/prototype/anh/LogoV2.webp) | V1 và V2 để chọn. Không dùng tên hay logo hãng thật |

Ảnh bản VI và trang style cũ: `anh/MenuChinh.webp`, `ChonThe`, `CaiDat`, `TamDung`, `TranNgam`,
`TranSauCu`, `Main`.

Màn 7, 7b và 8 là màn mới, chưa có task riêng trong kế hoạch.

## Rank

![Rank tiers](menu-ui/prototype/anh/RankTiersV2.webp)

- 6 bậc: Bronze, Silver, Gold, Platinum, Diamond, Master. Năm bậc đầu có bậc phụ III, II, I
  (đánh dấu 1–3 hình ◆). Master không có bậc phụ.
- Huy hiệu là lá cờ treo trên một cây cơ, cây cơ treo bằng hai dây bện thẳng đứng từ hai kẹp lên mép khung. Bậc càng cao càng nhiều chi tiết: kẹp kim loại,
  gai, cánh, vương miện, hào quang. Ba bi (đỏ trên, trắng trái, vàng phải) có ở mọi bậc.
- Thanh tiến độ có màu theo bậc.
- Lá cờ đung đưa: xoay ±2,6°, chu kỳ 3,4 s, quanh điểm treo. Icon nhỏ dưới 40 px nên để yên.
  Pivot và cách nhập vào Unity ghi trong [README của rank-icons](menu-ui/prototype/rank-icons/README.md).

## Dựng lại ảnh

File `.dc.html` là định dạng của canvas prototype, mở thẳng bằng trình duyệt sẽ chỉ thấy khuôn.
Dựng thành HTML thường rồi mở hoặc chụp:

```
node docs/menu-ui/prototype/nguon/dcrender.mjs docs/menu-ui/prototype/nguon/MenuChinhEn.dc.html out.html
```

Kích thước từng màn lấy trong `canvas.json` (`boards.<file>.w`, `h`). Màn thường là 960 × 432,
tức khung 2400 × 1080 chia 2,5. Font tải từ Google Fonts nên cần mạng khi dựng.

Muốn dựng một trạng thái khác, truyền state qua biến môi trường `DC_STATE` (JSON), ví dụ lượt đối thủ
ở màn 7b: `DC_STATE='{"shot":"3.4"}'`.

## Còn lại của task 48

- Cắt nền nút (9-slice), icon, đồng xu ra PNG và nhập vào Unity. `Assets/App` là vùng của
  team B, cần thống nhất chỗ đặt (`Assets/App/Art/UI/`) trước khi chép.
- Đưa font vào `Assets/` và tạo TMP Font Asset (có bộ ký tự tiếng Việt).
- Làm lại bản VI theo style EN.
