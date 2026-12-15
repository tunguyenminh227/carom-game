# Icon rank kiểu cờ treo (SVG)

Xuất từ artboard "Rank tiers – banner style" trên canvas UI prototype (task 48).
Mỗi file tự chứa gradient của nó, không cần font, mở riêng được.

## Danh sách

| File | Nội dung |
|---|---|
| `T_UI_Rank_<Bậc>_<III/II/I>.svg` | Icon đầy đủ (cờ + cây cơ + dây treo). Dùng khi đứng yên, ví dụ bảng xếp hạng. |
| `T_UI_Rank_<Bậc>_<III/II/I>_Banner.svg` | Chỉ phần lá cờ (vải, vòng, cánh, vương miện). Phần này lắc. |
| `T_UI_Rank_<Bậc>_Rod.svg` | Dây treo, cây cơ và kẹp. Đứng yên, dùng chung cho III/II/I của bậc đó. |

Bậc: Bronze, Silver, Gold, Platinum, Diamond có III/II/I. Master chỉ có một bản, không chia bậc phụ.

Tổng 38 file. Ba file cùng bậc có cùng viewBox `-2 -2 124 152` (124 × 152),
nên đặt Banner và Rod chồng đúng chỗ là ra icon đầy đủ.

## Lắc lá cờ

- Pivot của Banner: điểm treo giữa cây cơ, toạ độ (60, 16) trong viewBox.
  - Chuẩn hoá: x = 0.5, y = 0.118 tính từ trên xuống.
  - Unity (gốc dưới trái): **pivot = (0.5, 0.882)**.
- Thông số giống prototype: xoay ±2.6°, chu kỳ 3.4 s, mỗi bậc lệch pha 0.45 s.
- Icon cỡ nhỏ (32–40 px) nên để đứng yên.
- Hai dây treo trong file Rod chỉ chạy tới mép trên của icon (x = 34 và 86 trong viewBox).
  Muốn dây nối lên tới mép khung như prototype thì thêm một sprite dây kéo giãn theo chiều dọc ở trên.

## Lưu ý khi nhập vào Unity (package Vector Graphics)

- Gradient tuyến tính và gradient tròn: được hỗ trợ.
- `filter` (hiệu ứng phát sáng) không được hỗ trợ. Chỉ có ở `T_UI_Rank_Master.svg` và
  `T_UI_Rank_Master_Banner.svg` (bi và viên ngọc trên vương miện): trong Unity sẽ mất ánh sáng
  nhưng hình vẫn đúng. Nếu cần giữ, xuất Master ra PNG.
- Hào quang của Master nằm trong file Banner nên sẽ lắc theo cờ. Muốn hào quang đứng yên thì tách thêm.
- Muốn ít draw call trên mobile: cho importer tạo Textured Sprite (raster hoá khi import)
  thay vì Vector Sprite.
