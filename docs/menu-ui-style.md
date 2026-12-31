# Menu và UI: prototype style (task 48)

Prototype hình ảnh cho menu và UI trong trận, làm sau phác thảo bố cục ở
[menu-ui.md](menu-ui.md). Bố cục và luồng màn hình giữ theo task 47. File này chốt phần nhìn:
màu, chữ, nền nút, icon, logo, huy hiệu rank.

Các màn 1 đến 5 có cả bản tiếng Anh (EN) và tiếng Việt (VI), cùng style. Màn Ranked, cây cơ và
bảng rank chỉ có bản EN. Sprite, icon và font cho Unity đã nằm trong `Assets/App/Art/UI/`,
xem mục [Dùng trong Unity](#dùng-trong-unity).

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

Nguyên tắc: thứ gì bấm được thì nổi và có viền đôi, thứ gì chỉ để đọc thì phẳng và lùi về sau.

| Thành phần | Dùng cho | Mô tả |
|---|---|---|
| Nút hành động | Mọi nút có chữ | Một khuôn duy nhất, góc khuyết 19 px, viền ngoài sáng, rãnh tối, chỉ trong mảnh, bóng đáy. Bốn loại chỉ khác màu, xem bảng dưới |
| Nút tròn | Quay lại, đóng, cài đặt, menu, tạm dừng, gợi ý, chia sẻ, công tắc trong trận | 128 px, lòng đỏ rượu `#7B2232` → `#340B12`, vành đồng đôi `#E6C989` + rãnh `#5C4019`, glyph `#F6EFE2` |
| Segmented control | Lọc thế, ngôn ngữ | Máng gỗ lõm bo 12 px, mục đang chọn là tấm đồng nổi chữ `#2B180A`, mục khác chữ `#C8B698`. Cao 112 |
| Khung tĩnh | Bảng, hộp thoại, thẻ người chơi, thông báo | Nền đỏ rượu hoặc gỗ, đúng một viền mảnh `#7E6642`, không có highlight |
| Thẻ bấm được | Thẻ thế bi, bài học, cây cơ | Tấm gỗ `WoodCard`, đang chọn thì viền sáng (`WoodCardSelected`) |
| Huy hiệu phẳng | Cây cơ đang dùng, chưa mở | Nền `#5E212B`, chữ `#E8E0D0` (8,9:1) |
| Huy hiệu bi trắng | Icon trong nút có chữ | Một kiểu cho mọi nút. Đồng xu vàng chỉ còn ở dòng cài đặt, số bài học và công tắc đang bật |

| Loại nút | Nền | Viền ngoài | Chữ | Dùng cho |
|---|---|---|---|---|
| Primary | `#F6E0A4` → `#D7AB59` → `#9E7129` | `#FFF5D9` → `#7C5720` | `#2B180A` | Việc chính của màn: Find Match, Resume, Next Puzzle, Start, Stay, Free Spin |
| Secondary | `#4D3221` → `#311E13` → `#1E110A` | `#E5CD9A` → `#5D4524` | `#F5EFE4` | Settings, Cancel, Back to Ranked, Drop Rates, Puzzle List, Main Menu |
| Destructive | `#A82633` → `#7F1823` → `#580E16` | `#F7B0B0` → `#7A2C2C` | `#FFF4F2` | Chỉ nút Leave Match trong hộp hỏi lại |
| Velvet | Đỏ rượu nhung | Như Secondary | Vàng đúc | Chỉ nút lớn nhất ở Menu chính (Ranked, Thế ngày) |

- Nút hành động cao ít nhất 112. Hai nút đi chung nằm trong LayoutGroup nên luôn bằng nhau, nút chính chỉ khác ở màu.
- Nhãn nút tiếng Anh viết hoa từng từ (`Find Match`), tiếng Việt viết hoa chữ đầu câu.
- Ấn vào nút (`ButtonPressFeedback`): thu còn 0,965, lún xuống, bóng ngắn lại, mặt nút tối đi 10%, rung nhẹ nếu máy bật
  rung khi chạm. Nhả ra thì nảy về.
- Menu trận (Ranked) và Tạm dừng (Giải thế) dùng chung prefab `UI_MenuModal`. Icon mở menu là ☰ ở Ranked vì trận
  không dừng, ⏸ ở Giải thế; bánh răng chỉ dành cho Cài đặt.

Trong Unity các tấm này là sprite 9-slice (góc khuyết và viền ở phần không giãn).
Vệt sáng chạy qua là một sprite riêng, đặt trong object có Mask, có thể bỏ nếu máy yếu.

## Các màn

| Màn | Ảnh EN | Ghi chú |
|---|---|---|
| 1. Menu chính | ![](menu-ui/prototype/anh/MenuChinhEn.webp) | Thứ tự nút: Ranked (tấm đỏ lớn), Daily Puzzle (gỗ, có chuỗi ngày), Puzzles + Lessons, Cues. Cài đặt ở góc phải trên. `MenuChinhEnV2` giống hệt, chỉ khác logo V2 |
| 2. Danh sách puzzle | ![](menu-ui/prototype/anh/ChonTheEn.webp) | Thẻ gỗ có bàn mini; độ khó bằng ◆; nút Continue lên thanh tiêu đề |
| 3. Cài đặt | ![](menu-ui/prototype/anh/CaiDatEn.webp) | Các dòng trong một tấm đỏ, icon đồng xu |
| 4. Tạm dừng | ![](menu-ui/prototype/anh/TamDungEn.webp) | Resume là tấm vàng; số lượt bằng chấm bi đỏ |
| 5a. Trong trận: ngắm | ![](menu-ui/prototype/anh/TranNgamEn.webp) | Chỉ giữ cài đặt (trái trên), chọn điểm đánh (phải trên), thanh lực kéo cây cơ (phải). Không có nút bắn: thả thanh lực là bắn |
| 5b. Sau cú đánh | ![](menu-ui/prototype/anh/TranSauCuEn.webp) | Kết quả trong tấm đỏ; Replay, Hint bằng gỗ; Next shot bằng vàng |
| 7. Ranked (PVP) | ![](menu-ui/prototype/anh/PvpEn.webp) | Thẻ người chơi, thanh tiến độ lên bậc, Find match, bảng xếp hạng. Task 66 bỏ tab Friends và sửa bố cục, xem prototype mới bên dưới |
| 7b. Ranked: trong trận | ![](menu-ui/prototype/anh/PvpMatchEn.webp) ![](menu-ui/prototype/anh/PvpMatchEn_opp.webp) | Như màn 5a, thêm bảng điểm phía trên, không đè mặt vải: tên, huy hiệu rank, bi cái của từng người (trắng, vàng), tỉ số, số lượt cơ. Người đang đánh có thanh đếm giờ dưới tấm tên. Task 66 chốt 5 điểm và 40 giây mỗi lượt (ảnh còn số cũ). Khung tên người đang đánh nhấp nháy. Lượt đối thủ (ảnh 2) ẩn quả bi chọn điểm đánh, thanh lực; cây cơ là của đối thủ, xoay theo họ ngắm |
| 8. Cây cơ | ![](menu-ui/prototype/anh/CueEn.webp) | 6 cây cơ chỉ khác hình, cùng vật lý. Mua bằng coin hoặc mở theo rank. Đã dựng ở task 61, xem [Cây cơ trong game](#cây-cơ-trong-game) |
| Logo | ![](menu-ui/prototype/anh/LogoV1.webp) ![](menu-ui/prototype/anh/LogoV2.webp) | V1 và V2 để chọn. Không dùng tên hay logo hãng thật |

Ảnh bản VI: [Menu chính](menu-ui/prototype/anh/MenuChinh.webp), [Giải thế](menu-ui/prototype/anh/ChonThe.webp),
[Cài đặt](menu-ui/prototype/anh/CaiDat.webp), [Tạm dừng](menu-ui/prototype/anh/TamDung.webp),
[Ngắm](menu-ui/prototype/anh/TranNgam.webp), [Sau cú đánh](menu-ui/prototype/anh/TranSauCu.webp).
`Main` là trang style phẳng cũ, chỉ giữ để tham khảo.

Màn 7 và 7b làm ở task 66 theo [prototype PVP](menu-ui/prototype/pvp/index.html) (mở thẳng file trong
thư mục `prototype`), xem [mục 10 của menu-ui.md](menu-ui.md#10-đấu-hạng-ranked-task-66). Màn 8 làm ở task 61.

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

## Dùng trong Unity

![Sprite dựng thử trong Unity](menu-ui/sprite-trong-unity.webp)

Ảnh trên dựng từ đúng sprite và font trong `Assets/App/Art/UI/`, chụp bằng Unity 6000.6.12f1.

| Thư mục | Nội dung |
|---|---|
| `Plates/` | 9-slice. Nút: `Button_Primary`, `Button_Secondary`, `Button_Destructive`, `Button_Velvet`. Khung tĩnh: `Wine`, `WineSmall`, `Wood`. Thẻ bấm được: `WoodCard`, `WoodCardSelected`. `T_UI_Shine` là vệt sáng |
| `Segments/` | Máng và tấm đồng của segmented control, huy hiệu phẳng (`Badge`) |
| `Pills/` | Viên thuốc đỏ rượu (số mảnh cơ, chỉ để đọc); thanh kéo (`Bar_Track`, `Bar_Fill`); thanh lực và cây cơ của nó |
| `Coins/` | Nút tròn (`Coin_Wine`), đồng xu vàng, bi trắng làm nền icon trong nút, đồng coin, 3 bi, quả bi chọn điểm đánh, bàn mini |
| `PrizeWheel/` | Các lớp của nút Vòng quay, cùng tâm: hào quang, đĩa, viền, đèn sáng, trục và kim |
| `Icons/` | 33 icon nét màu trắng, 128 px |
| `Ranks/` | Huy hiệu rank: bản đầy đủ, lá cờ (`_Banner`, pivot đặt sẵn ở điểm treo) và cây cơ có dây (`_Rod`). Hai loại sau xuất gấp đôi (496 × 608) cho màn thăng hạng |
| `Logo/` | Logo V1, V2 |
| `Fonts/` | Be Vietnam Pro SemiBold, ExtraBold; Playfair Display Black. Mỗi font có file `.ttf`, TMP Font Asset và giấy phép OFL |

- 1 px của sprite bằng 1 đơn vị trong Canvas 2400 × 1080. Nền nút để Image Type **Sliced**, viền đã đặt sẵn.
- Nút, nút tròn và hộp menu là prefab ở `Assets/App/Prefabs/UI/`, dựng bằng menu *Carom > Giao diện > Dựng prefab nút và khung*
  (`UiPrefabBuilder`). Builder của từng màn lấy prefab qua `EditorUiKit`: `CreateActionButton`, `CreateMenuRowButton`,
  `CreateIconCircle`, `CreateMenuModal`, `CreateButtonGroup`, `CreateSegmentedControl`. Đừng tự ghép nút mới.
- Bóng đổ dưới nút là component `Shadow`, không vẽ trong sprite, để lúc ấn thu ngắn lại được.
- Mép dưới sprite nút có gờ mảnh nên chữ và icon nhích lên 2,5 px (`PlateFaceOffsetY`).
- Icon trắng, tô bằng `Image.color`: `#f3d79e` trên đồng xu đỏ, `#3a210f` trên đồng xu vàng và bi trắng.
  `T_UI_Bar_Fill` cũng trắng, tô `#f0cf86` hoặc màu của bậc rank.
- Chữ tiêu đề dùng `PlayfairDisplay-Black SDF`. Muốn chữ vàng đúc: bật Color Gradient, gán preset
  `Fonts/TMP_Gold`. `Text` kiểu cũ thì gán thẳng file `.ttf`.
- TMP Font Asset là atlas tĩnh 1024 × 1024, có ASCII, đủ chữ Việt có dấu và vài dấu câu. Chưa có ký tự như ◆ hay ✓,
  dùng icon `Diamond`, `DiamondEmpty`, `Check` thay. Playfair không có ký hiệu ₫.
- Vẽ lại sprite: sửa rồi chạy `python docs/menu-ui/xuat-sprite.py` (cần Pillow và Edge hoặc Chrome). Script ghi đè PNG
  và giữ `.meta`. Đổi bán kính góc của tấm nào thì đặt lại Border của sprite đó.

## Cây cơ trong game

Task 61 dựng màn 8 trong scene Menu, có cả tiếng Anh và tiếng Việt.

- Danh sách 14 cây (id, tên, mô tả, độ hiếm, cách mở) ở `Assets/App/Scripts/Cues/CueCatalog.cs`.
  Cây đang dùng và cây mở qua `Grant` lưu PlayerPrefs (`Cue.Equipped`, `Cue.Owned.<id>`); cây trúng ở vòng quay
  hoặc đổi bằng mảnh cơ lưu cùng vòng quay (`PrizeWheel.State`).
- Chỉ Walnut Classic mở sẵn. Cây khác mở bằng vòng quay hoặc mảnh cơ
  ([menu-ui.md](menu-ui.md#nhận-cơ-và-mảnh-cơ-task-64)), thẻ hiện giá mảnh; Golden Era hiện bậc rank cần đạt. Game
  chưa có coin và rank (việc 59) nên giá coin trong `CueCatalog` chưa hiện. Cửa hàng hay phần thưởng rank sau này
  gọi `CueCatalog.Grant`. Ivory Crown trong prototype là cây có sẵn; trong game tạm để
  giá 800 coin. Số coin ở góc phải prototype chưa làm.
- Thẻ xếp theo tier từ thấp đến cao: Common (Walnut Classic), Rare (Ivory Crown, Burgundy Velvet), Epic (Emerald Felt,
  Ebony Night, Golden Era), Mythic (Gothic Rose, Norse Serpent, Olympus Gold), Legend (Sapphire Tide, Ruby Flame,
  Emerald Glow, Black Pearl, Prism Fade). Thứ tự thẻ là thứ tự trong `CueCatalog.All`.
- 8 cây Mythic và Legend (task 62 đợt 2 và 3) chưa chốt giá coin: `Unlock.Soon`. Hiện mở bằng vòng quay hoặc mảnh cơ như cây khác.
- 14 thẻ không vừa bề ngang nên hàng thẻ cuộn ngang; mở màn thì tự cuộn tới cây đang dùng.
- Thử chọn cây trong Editor: **Carom > Cây cơ > Mở hết để thử**, xong thì **Khoá lại như mới**.
- Mỗi cây là một prefab variant của `Prefabs/Cue` ở `Resources/Cues/Cue_<Tên>.prefab`, cùng gốc ở đầu cơ,
  cơ theo +Z. Lúc chạy, `CueSkinSwapper` thay cả gốc prefab `Cue` trong scene bằng cây đang dùng và báo
  `AimController`, không sửa scene `CaromTable`, không đụng mesh hay `Visual`. Vật lý và vị trí mũi cơ không đổi.
- 5 cây đợt 1 của task 62 (Ivory Crown đến Golden Era) có model riêng ở `Art/Cue_<Tên>/` (`Models/Cue_<Tên>.fbx`, `Textures/`, `Materials/`),
  cùng dáng, kích thước và trục với `Carom_Cue.fbx`. Variant thay mesh từng object con bằng mesh cùng tên
  trong FBX của cây và thay 3 vật liệu riêng (`MAT_Cue_<Tên>_Forearm`, `_Grip`, `_Rings`); thân trên, tip,
  ống nối, ferrule dùng chung vật liệu của `Art/CaromCue/`. File Blender nằm ngoài repo.
- 5 cây đợt 2 là cây đủ bộ: 6 vật liệu riêng (`_Forearm`, `_Grip`, `_Rings`, `_Shaft`, `_Tip`, `_Stone`), không dùng chung gì.
  `_Stone` là viên đá cắt mặt ở đuôi cán; ánh khúc xạ bake sẵn trong ảnh `_Stone_Emission`, không dùng vật liệu trong suốt.
- Viên đá có ánh lóe (`CueGemGlint` ở gốc prefab, `CueSkinBuilder` tự gắn): ngôi sao nhỏ hiện khi một mặt đá phản chiếu
  đèn của cảnh vào camera, giữ yên thì sau 0,8 giây dịu xuống thành đốm nhỏ sáng đều. Chỉ tính đèn thật sự chiếu tới viên đá (bỏ đèn Baked), nên ở vùng tối không lóe. Đá không hắt sáng ra vải vì đá quý không tự phát sáng.
- 3 cây đợt 3 cũng đủ bộ nhưng không có đá và ánh lóe: đuôi cán là huy hiệu kim loại (`_Medallion` thay `_Stone`). Họa tiết nổi
  nằm trong normal map của `_Forearm`, `_Grip`, `_Medallion`; hình khối cơ vẫn tròn trơn. Ảnh trong repo bằng nửa cỡ ảnh gốc ở file Blender.
- Ảnh `_Rings` của cây đủ bộ là bảng 8 ô màu, tắt mipmap để các ô không lem vào nhau khi nhìn xa. Ảnh `_Emission` (Black Pearl,
  Prism Fade, Gothic Rose, Norse Serpent) là phần phát sáng; `CueSkinBuilder` tự nhận theo tên file.
- Tấm xem trước hiện model 3D thật của cây đang chọn (`CuePreview3D`): camera riêng, layer 31, vẽ vào
  RenderTexture, cây nằm ngang đầu cơ bên phải và tự xoay chậm quanh trục dọc (30°/giây). Hai đèn của khung
  chỉ bật lúc camera này vẽ nên không làm sáng phòng phía sau. Camera, đèn, cây chỉ có khi màn đang mở.
- Ảnh cây trong thẻ là ảnh chụp chính prefab (`Resources/Cues/T_UI_Cue_<Tên>.png`). Đổi vật liệu hay model
  thì chạy **Carom > Cây cơ > Dựng prefab và ảnh**. Dựng lại màn trong scene Menu có sẵn:
  **Carom > Cây cơ > Thêm màn Cây cơ vào Menu**.

## Còn lại

- Gắn sprite và font vào scene: làm ở các task của từng màn, trong vùng của team B.
- Chọn logo V1 hay V2 rồi xóa bản không dùng.
- Thử trên điện thoại.
