# Menu và UI: sơ đồ luồng, phác thảo màn hình

Thiết kế cho task 47. Các task 49 (menu chính), 50 (chọn thế), 51 (cài đặt), 52 (tạm dừng),
53 (UI trong trận) làm theo file này. Task 48 vẽ icon, nền nút, font theo bảng màu ở
[phong-bida.md](phong-bida.md). Prototype hình ảnh của task 48 ở [menu-ui-style.md](menu-ui-style.md):
bố cục lấy từ file này, màu, nút, icon lấy từ file đó. Màn kết quả và gợi ý thuộc task 21, ở đây chỉ giữ chỗ.

Hình là phác thảo bố cục, không phải hình mẫu cuối. Màu lấy từ bảng màu phòng bida, icon tạm
bằng ký tự. Vẽ và đo bằng [menu-ui/ve-phac-thao.py](menu-ui/ve-phac-thao.py). Đổi bố cục thì
sửa script, chạy lại rồi xem bảng đo:

```
python docs/menu-ui/ve-phac-thao.py docs/menu-ui
```

## Khung chung

| Mục | Giá trị | Ghi chú |
|---|---|---|
| Khung tham chiếu | 2400 × 1080, màn ngang 20:9 | Mọi toạ độ trong file này theo khung này |
| Canvas Scaler | Scale With Screen Size, 2400 × 1080, Expand | Màn 20:9 trở lên theo chiều cao; hẹp hơn (16:9, tablet) theo chiều rộng để không cắt nút. |
| Máy chuẩn | 6 inch 20:9, khoảng 17,3 px/mm | Task 54 thử thêm máy nhỏ, máy dài, tablet |
| Nút nhỏ nhất | 128 px với nút tròn, 112 px với nút có chữ và ô chọn, khoảng 6,5–7,5 mm | Thanh kéo được hẹp hơn theo chiều ngang |
| Vùng an toàn | Trái 120, phải 120, trên 24, dưới 50 px | Tai thỏ ở trái hay phải tuỳ chiều xoay máy, nên chừa cả hai bên. Dưới chừa thanh cử chỉ |
| Tầm ngón cái phải | Gốc ở (2460, 760), thoải mái ≤ 690 px (40 mm), với tới ≤ 1000 px (58 mm) | Giả định cầm máy bằng tay phải, ngón cái đặt ở mép phải. Cần thử tay thật ở task 54 |

Trong Unity: một `SafeArea` panel đọc `Screen.safeArea`, mọi nút nằm trong panel này.
Nền (ảnh phòng, lớp tối) vẫn phủ kín màn hình. Khoảng chừa trong bảng là mức tối thiểu khi
máy không báo safe area.

Quy tắc cho mọi màn:

- Nút chính và nút hay bấm dồn về nửa phải, trong tầm ngón cái.
- Nút ít dùng (quay lại, đóng) được nằm ở góc trên. Android vẫn có nút quay lại hệ thống.
- Trong trận không đặt nút, chữ hay thẻ nào lên mặt vải.
- Chữ nhỏ nhất 32 px (khoảng 12sp trên máy 1080p). Mọi chữ có bản tiếng Anh, chừa chỗ cho
  chữ dài hơn khoảng 30%.

## Sơ đồ luồng

![Sơ đồ luồng](menu-ui/luong-man-hinh.svg)

Hai scene: `Menu` (task 49 tạo mới) và `CaromTable` (đã có). Chuyển giữa hai scene qua màn
chờ. Cài đặt và Tạm dừng là lớp phủ (prefab mở đè lên màn đang có), không phải scene.

Mở app thì qua scene `Logo` trước (task 70), scene đầu tiên trong Build Settings, nên chỉ hiện khi mở
app: về Menu từ trận đi qua `Loading`, quay lại từ nền thì app giữ nguyên màn đang mở.

- Prototype: [menu-ui/prototype/logo-dau-game](menu-ui/prototype/logo-dau-game/index.html). Code:
  `LogoIntro.cs`, dựng scene bằng menu Carom/Dựng scene Logo.
- 2 giây chuyển động, thêm 0,5 giây logo bay về chỗ logo của Menu. Menu tải ngầm trong lúc đó; chưa
  tải xong thì logo đứng yên và hiện thanh tải. Chạm để bỏ qua.
- Nền dùng chung với màn chờ (`LoungeBackdrop.cs`, `GoldDust.cs`).
- Tiếng: một tiếng bi chạm, theo thanh "Tiếng bi". Nhạc nền bắt đầu từ Menu.
- Đã tắt màn "Made with Unity". `T_UI_AndroidSplash.png` là màu nền Android hiện trước khi Unity chạy,
  trùng màu khung hình đầu của scene `Logo`; đổi màu thì đổi cả hai.
- Player Settings tắt `Vulkan PreTransform`: bật thì trên máy Samsung mấy khung hình đầu chỉ hiện một phần
  màn hình, còn lại đen, vì app mở ngang từ màn hình chính đang dọc.
- Đổi tên `SafeArea/Logo` trong scene Menu thì sửa `LogoIntro.FindMenuLogo`.
- Chưa đăng nhập thì sau logo là màn đăng nhập, xem mục 12.

Nút quay lại của Android:

| Đang ở | [Back] làm gì |
|---|---|
| Menu chính | Hỏi “Thoát game?” |
| Chọn thế, danh sách bài học | Về Menu chính |
| Cài đặt | Đóng, về đúng màn đã mở nó |
| Bàn chơi, mọi trạng thái | Mở Tạm dừng |
| Tạm dừng | Tiếp tục |
| Hộp thoại xác nhận | Đóng hộp thoại, coi như chọn “Không” |

Chuyển scene cần mang theo một thông tin: vào bàn chơi để làm gì (thế ngày, thế số mấy,
bài học số mấy) và quay về thì mở màn nào. Task 49 đặt chỗ lưu thông tin này (ví dụ một lớp
static trong `Assets/App`). Không cần đưa vào `Assets/Shared`.

## 1. Menu chính (task 49)

![Menu chính](menu-ui/1-menu-chinh.svg)

| # | Phần tử | Vị trí (x, y, rộng, cao) | Ghi chú |
|---|---|---|---|
| 1 | Thế ngày | 1480, 110, 800, 300 | Nút lớn nhất. Hiện ngày, chuỗi ngày, đã giải hay chưa (task 25) |
| 2 | Giải thế | 1480, 440, 800, 170 | Dòng phụ: số thế đã giải / tổng |
| 3 | Bài học | 1480, 640, 800, 170 | Dòng phụ: số bài xong. Danh sách bài học thuộc task 26 |
| 4 | Cài đặt | 2146, 866, 128, 128 | Mở lớp phủ Cài đặt |
| 5 | Cây cơ | 1480, 840, 630, 170 | Task 61. Dòng phụ: tên cây đang dùng. Mở màn Cây cơ (prototype màn 8, [menu-ui-style.md](menu-ui-style.md#các-màn)) |

- Bên trái: tên và logo riêng của game (task 48 vẽ, không dùng tên hay logo hãng thật).
- Nền: chính phòng bida 3D, dựng từ scene `CaromTable`. Camera đứng yên ở góc bàn nhìn về biển neon.
  Đổi phòng hoặc bake lại thì chạy lại **Carom > Dựng scene Menu**. Lia chậm quanh bàn để làm sau.
- Task 25, 26 chưa xong thì dòng phụ để trống, nút vẫn bấm được (Thế ngày tạm mở thế 1).

## 2. Chọn thế (task 50)

![Chọn thế](menu-ui/2-chon-the.svg)

| # | Phần tử | Vị trí | Ghi chú |
|---|---|---|---|
| 1 | Quay lại | 130, 36, 128, 128 | Về Menu chính |
| 2 | Lọc: Tất cả / Chưa giải / Đã giải | Góc phải, cả thanh 900 × 112 | Segmented control, mục đang chọn là tấm đồng nổi |
| 3 | Thẻ thế | Mỗi thẻ 330 × 370, cách nhau 30 | Bấm cả thẻ để vào bàn |
| 4 | Thế kế tiếp | Dưới cùng giữa màn hình, 400 × 130 | Lưới thẻ thu nhỏ 0,86 để không bị nút che. Vào thế đang dở, nếu không có thì thế đầu tiên chưa giải |

- Lưới cuộn dọc, đọc từ trái sang phải rồi xuống hàng; số cột tự vừa bề rộng màn hình. Vuốt ở đâu
  cũng cuộn được.
- Thế xếp từ dễ tới khó theo độ khó hiện cho người chơi (`difficultyOverride`, bằng 0 thì `difficulty`),
  bằng nhau thì theo `id`. Tiến độ lưu theo `id` nên đổi thứ tự không mất kết quả.
- Mỗi thẻ: hình nhỏ vị trí 3 bi (vẽ từ `layout`, không cần chụp ảnh), số thế, `nameVi`/`nameEn`,
  độ khó 1–5 chấm (lấy `difficultyOverride`, bằng 0 thì lấy `difficulty`), trạng thái:
  “✓ n lượt” (đã giải), “Đang dở”, “Chưa thử”.
- Đánh số thế theo thứ tự hiển thị. Không hiện `id` dạng `the-001` cho người chơi.
- Bản đầu không khoá thế nào. Có khoá thì bàn với nhau trước.

## 3. Cài đặt (task 51)

![Cài đặt](menu-ui/3-cai-dat.svg)

| # | Phần tử | Kiểu | Giá trị mặc định |
|---|---|---|---|
| 1 | Đóng | Nút tròn 128 ở góc trên phải | |
| 2 | Tiếng bi | Thanh kéo 0–100% | 80% |
| 3 | Nhạc nền | Thanh kéo 0–100% | 40% |
| 4 | Ngôn ngữ | Tiếng Việt / English | English, kể cả khi máy đặt tiếng Việt (task 57) |
| 5 | Tay cầm máy (đề xuất) | Phải / Trái | Phải |

- Một prefab dùng chung cho menu chính và tạm dừng. Mở từ đâu thì đóng về đó.
- Đổi là lưu ngay (`PlayerPrefs`), không có nút Lưu.
- Nền là scene đang mở, phủ lớp tối 35%. UI phía dưới (nút menu, Tạm dừng, HUD) ẩn khi Cài đặt mở.
- Tiếng bi và Nhạc nền nối với âm thanh nền quán ở task 44.
- Mở từ Menu thì có thêm dòng tài khoản dưới Ngôn ngữ (task 71, mục 12). Mở trong trận thì không có.
- Vệt đường bi đã bỏ ở task 53 theo yêu cầu người dùng. Hình phác thảo và prototype vẫn còn dòng này.
- Dòng 5 chưa có trong task 51. Nếu chốt làm: chọn “Trái” thì lật ngang cột điều khiển trong
  trận và dịch bàn sang phải. Menu không cần lật.

## 4. Tạm dừng (task 52)

![Tạm dừng](menu-ui/4-tam-dung.svg)

| # | Phần tử | Vị trí | Ghi chú |
|---|---|---|---|
| 1 | Tiếp tục | 1480, 210, 800, 200 | Nút chính |
| 2 | Chơi lại thế | 1480, 440, 800, 170 | Đặt lại bi, lượt về 0 |
| 3 | Cài đặt | 1480, 640, 800, 170 | Mở lớp phủ Cài đặt, đóng thì về đây |
| 4 | Về menu | 1480, 840, 800, 170 | Qua màn chờ về Menu chính |

- Mở bằng nút II trong trận hoặc nút quay lại của Android, ở mọi trạng thái kể cả khi bi đang
  chạy.
- Tạm dừng: `Time.timeScale = 0` và `AudioListener.pause = true`. `ShotPlayer` và
  `ShotCamera` đang chạy theo `Time.deltaTime` nên bi và camera đứng yên, Tiếp tục là chạy
  tiếp đúng chỗ, không mất cú đang phát.
- Bên trái hiện tên thế và số lượt đã dùng. Bàn phía sau phủ lớp tối 65%.
- Chơi lại thế và Về menu khi đã dùng ít nhất 1 lượt: hỏi xác nhận, nút “Có” nằm bên phải.
- Ứng dụng bị chuyển ra nền (`OnApplicationPause`) thì tự mở Tạm dừng.

## 5. Trong trận (task 53)

Dựng bằng **Carom > Dựng giao diện trong trận**, phần nhìn theo prototype
[TranNgam](menu-ui/prototype/anh/TranNgam.webp). Không có nút Bắn: kéo thanh lực rồi thả là bắn.

### 5a. Đang ngắm

![Trong trận, đang ngắm](menu-ui/prototype/anh/TranNgam.webp)

Phác thảo cũ [5a](menu-ui/5a-trong-tran-ngam.svg) còn nút Bắn và dải tinh chỉnh, chỉ để tham khảo.
Vị trí dưới đây tính ở khung 2400 × 1080.

| # | Phần tử | Vị trí | Ghi chú |
|---|---|---|---|
| 1 | Tạm dừng | 120, 24, 128, 128 | Icon ⏸ (Ranked là ☰), mở Tạm dừng, trong đó có Cài đặt |
| 2 | Âm thanh | 268, 24, 128, 128 | Bật/tắt nhanh tiếng va chạm |
| 3 | Tên thế, bi cái, số lượt còn | 460, 24, 380 × 140 | Chỉ để đọc. Dòng "Còn n lượt" ở dưới tên (task 21) |
| 3b | Thẻ đề bài / kết quả | 860, 24 tới sát #6, cao 140 | Task 21. Trước cú đầu ghi đề bài, trượt thì ghi lý do, ngắm theo gợi ý thì ghi gợi ý. Thẻ mở ra từ trái sang phải, thu lại từ phải về trái (`TopCardMotion`). Đề bài đứng 1 giây, lý do trượt 2,5 giây, gợi ý 3,5 giây rồi tự tắt; thẻ giải được, hết lượt và mọi thẻ của Bài học thì ở lại |
| 4 | Điểm chạm | 2245, 185, 115, 115 | `ContactPointPicker`. Rộng bằng thanh lực, đang giữ tay thì phóng to thành 190. Vòng nét đứt là giới hạn 0,5 bán kính bi. Thả tay thì chấm giữ nguyên chỗ, bắn xong mới về giữa. Mũi cơ trên bàn chỉ theo đúng điểm này |
| 5 | Thanh lực | 2245, 340, 115, 690 | `PowerPullBar`. Hình cơ là cây đang dùng (ảnh `T_UI_Cue_<Tên>`, đổi lúc chạy; `T_UI_Power_Cue` chỉ là ảnh dự phòng trong scene). Kéo xuống lấy lực, thả là bắn. Đẩy cơ về lại trên cùng rồi thả thì huỷ. Vạch 25, 50, 75, 100%. Số % lực hiện ở đầu thanh trong lúc kéo |
| 6 | Xem hai bi | 2060, 20, 300, 150 | `ContactPreview`. Không nền, bi bên phải luôn sát lề phải. Hai bi nhìn từ sau cơ đúng lúc chạm, để thấy dày hay mỏng. Chỉ hiện khi vạch ngắm chạm một bi |

Không có nút Xem lại lúc ngắm. Màn sau cú đánh (5b, task 21) cũng bỏ nút Xem lại; `ShotPlayer.ReplayLastShot` còn trong code nhưng chưa nút nào gọi.

Cụm #4–#5 có lề phải riêng 40 (thay cho 120), máy báo tai thỏ thì vẫn né. Cụm căn giữa màn
hình theo chiều dọc; màn thấp như 20:9 thì `ControlColumnPlacement` đẩy xuống vừa đủ để chừa chỗ cho #6. Vạch ngắm trên vải đi thẳng từ bi cái tới bi hoặc băng chạm đầu tiên, không đoán đường đi sau đó.

**Bàn nằm giữa màn hình.** `TableCameraFit` đọc mép trái của thanh lực rồi chừa hai bên bằng
nhau, mỗi bên rộng bằng phần cột điều khiển chiếm, nên bàn ở giữa mà cột không che. Ở 20:9 bàn nằm trong
x = 179–2221, thanh lực bắt đầu từ x = 2245. Theo chiều dọc, mặt bàn (tính cả thành gỗ) cân giữa
nhờ góc chúi của camera đặt sẵn trong scene (45,84°); đổi vị trí camera thì phải tính lại góc này.

**Đèn treo trên bàn không hiện trong trận.** `ShotCamera` tắt vẽ các renderer trong `hiddenRenderers`
lúc chạy. Trong Editor khi chưa Play và ở scene Menu vẫn có đèn; ánh sáng và phần đã bake giữ nguyên.

**Hai góc camera** (`ShotCamera`, mọi chế độ chơi). Nút tròn dưới nút Tạm dừng (120, 184, 140 × 140, hình máy quay treo trên đỉnh hoặc chếch bên mặt bàn) đổi qua lại,
hình trên nút là góc sẽ chuyển tới. Máy nhớ góc đã chọn cho lần sau.

| Thao tác | Góc nghiêng | Góc cao, nhìn thẳng xuống |
|---|---|---|
| Một ngón trên cây cơ hay vạch ngắm | Ngắm | Ngắm |
| Một ngón chỗ khác | Kéo ngang: xoay quanh bàn, đủ 360°. Kéo dọc: nâng hạ camera, chúi từ 25° tới 80° | Ngắm. Không phải lượt mình thì dời khung hình khi đang zoom |
| Hai ngón chụm, mở | Zoom 1 tới 3 lần, kéo để dời | Như bên |

- Zoom xa nhất là thấy trọn bàn. Xoay sang nhìn dọc bàn thì camera tự lùi xa hơn cho vừa khung. Hướng đó được zoom thêm để lại gần như các hướng khác.
- Đổi góc thì zoom về thấy trọn bàn. Đang đứng bên kia bàn thì góc cao cũng nhìn từ phía đó, trái phải không bị đảo.
- Lượt đối thủ và lúc bi chạy vẫn xoay và zoom được.

**Cách ngắm** (`AimController`). Góc nghiêng: chạm trong khoảng 5 mm quanh cây cơ hay vạch ngắm rồi kéo. Góc cao: chạm
đâu trên bàn rồi kéo cũng được. Cơ xoay đúng bằng góc ngón tay đi quanh bi, nên bắt đầu chỗ nào cũng không giật, càng xa bi thì chỉnh càng tinh.
Hai ngón luôn là zoom, dù một ngón trúng cây cơ.

**Xoay cơ chậm** (`SlowAimButton`, 120, 394, 140 × 140, hình cây cơ trên thước góc). Bấm để bật, bấm lại để tắt. Đang bật thì nút
chuyển sang vàng và cơ chỉ xoay 1/5 góc ngón tay đi; xoay camera, zoom và thanh lực không đổi. Giữ qua các cú đánh, vào trận
mới thì tắt. Hiện cùng cụm #4–#6, trừ các bài học đặt sẵn hướng ngắm; bài bộ số (task 72) thì có.

### 5b. Bi đang chạy và sau cú đánh

![Sau cú đánh](menu-ui/5b-trong-tran-sau-cu.svg)

- Bi đang chạy: camera giữ góc người chơi đang chọn, không chạy theo bi. Đang zoom gần thì lùi ra thấy
  trọn bàn, bi dừng thì về chỗ cũ. Ẩn #4–#6, chỉ còn Tạm dừng, Âm, đổi góc camera và tên thế.
- Chuyển góc (`ShotCamera`): lên góc cao 1 giây, về góc nghiêng 0,9 giây, chậm dần ở hai đầu.
  Bấm lại lúc đang chuyển dở thì camera hãm dần rồi quay lại.
- Ở góc cao bàn chiếm tối đa 69% chiều cao và 80% bề rộng màn hình, và nằm giữa khoảng
  trống dưới hàng khung tên, thanh giờ (215 px trên cùng, cả góc nghiêng cũng chừa).
  Camera đi theo cung tròn quanh tâm bàn, nên lúc đang về bàn cũng không bị cột điều khiển che.
- Bi dừng: cột phải đổi thành nút hành động. Nội dung thuộc task 21, ở đây chỉ chốt chỗ:

| # | Phần tử | Vị trí | Ghi chú |
|---|---|---|---|
| 5 | Gợi ý | Góc trên phải, 128 × 128 | Chỉ có icon, đúng chỗ khung xem hai bi lúc ngắm. Chưa giới hạn số lần. Bỏ nút Xem lại (task 21, theo ý người dùng) |
| 7 | Về danh sách | 1840, 355, 420, 150 | Chỉ hiện khi đã giải hoặc hết lượt. Cùng nút chính (cách 30) căn giữa màn hình theo chiều dọc |
| 6 | Đánh tiếp | 1840, 440, 420, 200 (535 khi có #7) | Nút chính, về trạng thái ngắm, nằm giữa màn hình theo chiều dọc. Giải xong thì thành “Thế kế tiếp”, hết lượt thì “Chơi lại”, thêm “Về danh sách” |

- Thẻ kết quả nằm ở hàng trên cùng, cạnh tên thế (#3b ở bảng 5a), ngoài mặt vải. Task 21 dời lên
  đây thay cho dải dưới (130, 860, 1380, 160) theo ý người dùng. Một dòng chính: ăn điểm
  hay lý do không ăn (lấy từ enum của Core, không tự tính lại), một dòng phụ cho góp ý (task 24).

## 6. Bài học (task 26)

Ba bài, mỗi bài dạy một thứ, làm thử ngay trên bàn:

| Bài | Bước | Mục tiêu (Core chấm) |
|---|---|---|
| 1. Điểm chạm | Trô, Cúp | Chạm bi đỏ rồi chạm bi vàng; phải đánh trên tâm (trô) hoặc dưới tâm (cúp) |
| 2. Lực | Nhẹ, Vừa, Mạnh | Bi trắng chạm đúng 1 băng, đúng 2 băng, từ 3 băng trở lên (khoảng 5–13%, 14–30%, từ 31% lực) |
| 3. Ép phê | Ép phải, Ép trái | Chạm băng trên rồi bật về trúng bi bên phải (bên trái); phải ép đúng bên |

- Menu chính → **Bài học** mở danh sách theo chương, xem [Danh sách theo chương](#danh-sách-theo-chương-task-72).
- Vào bài là vào `CaromTable`, chạy trên màn giải thế (task 21): thẻ hàng trên ghi việc cần làm và một câu giải
  thích; mỗi bước không giới hạn lượt. Trượt thì thẻ ghi lời nhận xét theo `LessonVerdict` (đánh cao hơn, nhẹ quá…).
  Đạt thì nút chính thành Bước tiếp / Bài tiếp / Xong, nút phụ “Về bài học”. Nút gợi ý đặt sẵn điểm chạm của lời giải mẫu.
- Mỗi bước đặt sẵn hướng ngắm, người chơi chỉ chỉnh điểm chạm và lực. Đổi hướng (lệch quá 3°) thì không tính đạt,
  lượt sau tự đặt lại hướng. Không khoá hướng trong `AimController`.
- Vòng sáng vàng nhấp nháy sau nút cần dùng (chấm điểm chạm hoặc thanh lực) tới khi đánh cú đầu của bước
  (`LessonPointer`, tạo lúc chạy, không sửa scene CaromTable).
- Dữ liệu: `Assets/App/Resources/Lessons/bai-hoc-n.json`, kiểu `Lesson` và hàm chấm `LessonJudge` ở Core.
  `LessonTests` chạy lại lời giải mẫu mỗi bước, kiểm tra đánh lệch chút vẫn đạt và đánh giữa bi thì không đạt.
- Tiến độ lưu `PlayerPrefs` (`LessonProgress`), giữ sau khi tắt app.

### Danh sách theo chương (task 72)

- Ba chương Cơ bản (6 bài), Trung cấp (4), Nâng cao (4). Chương và tên bài ở `Assets/App/Resources/LessonCatalog.json`,
  số bài đếm liền từ 1 tới 14. Ba bài cũ giữ số 1–3 nên giữ nguyên tiến độ.
- Mỗi bài một file `Resources/Lessons/bai-hoc-n.json`. Chưa có file thì thẻ ghi “Sắp có”, không bấm được và không tính vào
  “n/m bài xong”. Thêm file là bài tự mở.
- Mở khoá theo thứ tự trong chương, bài đầu mỗi chương luôn mở. Bài đã xong thì luôn học lại được.
- `bai-thu-n.json` là bài thử, đứng tạm vào chỗ bài n khi chưa có `bai-hoc-n.json`. Chỉ hiện trong Editor và Development
  Build, tiến độ lưu riêng. Hiện không có bài thử nào; xong bài thật thì xoá file bài thử.
- Danh sách là prefab `Resources/LessonList`, `LessonSelectPanel` tạo lúc mở. Dựng lại: **Carom > Bài học > Dựng danh sách bài**.
  Danh sách ba thẻ cũ còn nằm trong scene Menu, bị bỏ lúc chạy, và mất hẳn khi dựng lại scene.

### Bài bộ số (task 72)

Prototype: [prototype/bo-so](menu-ui/prototype/bo-so/index.html). Prefab `Resources/NumberLesson`, `PuzzleLoader` tạo khi vào bài,
không sửa scene. Dựng lại: **Carom > Bài học > Dựng màn bài bộ số**.

| Phần | Người chơi thấy gì |
|---|---|
| Xem mẫu | Từng khung: tìm điểm trúng, đoán điểm đầu rồi kiểm lại, ngắm vào đâu, bi chạy. Không tính lượt |
| Làm theo | Đường mẫu tới chỗ chạm băng cần tính; số trước và số sau bi cái chạy theo cơ, đúng thì xanh lá |
| Tự tính | Chỉ có vòng tròn ở điểm trúng. Chọn đúng một trong tối đa 4 đáp số rồi mới được đánh, không có đường mẫu |

- Mở ở góc cao, vẫn đổi góc được, và không đổi góc người chơi đã chọn cho màn khác. Lực, ép phê đặt sẵn theo cú mẫu: thanh lực
  có vạch xanh, kéo ngắn hơn vẫn bắn đúng lực đó. Không áp giới hạn lệch 3° của ba bài cũ. Đánh lại thì giữ hướng vừa ngắm.
- Đường mẫu và điểm chạm băng do Core tính từ `solution`, không vẽ tay.

Thêm một bài chỉ cần thêm JSON, các kiểu ở `Assets/Core/NumberLessons.cs`:

- `scales`: mỗi thang có `id`, tên hai ngôn ngữ, `color`, và `marks` ghi số nào ở nút nào. `node` đếm từ trái sang phải trên băng
  dài (0–8), từ dưới lên trên băng ngắn (0–4); 0 và số cuối là góc bàn. `rail` theo `CushionId`. `read` cho biết số đọc ở đâu:
  1 phía trước cơ, 2 phía sau bi cái, 3 chỗ chạm băng thứ `cushionIndex`, 0 chỉ hiện.
- `terms`: phép tính, `op` là `""`, `+`, `-`, `/` (chia), `=`, tính lần lượt từ trái sang. Ép phê không nằm trên băng thì để trống `scale`, tự ghi tên và `color`. Tối đa 5 số hạng.
- `shift` của số hạng: số trên bàn = `value` + `shift`. Ví dụ "Lùi 1" ứng với điểm trúng 2 thì `shift` là 1. Số hạng có `scale` mà ghi tên
  riêng thì thẻ hiện tên đó thay tên thang.
- `unit` của thang: số chạy theo cơ làm tròn tới mức này, lệch dưới một nửa là khớp. Để trống là 1; thang đếm mỗi nút 1 thì ghi 0.1.
- `part` của bước: 1 xem mẫu (`frames`), 2 làm theo, 3 tự tính (`choices`).
- `goal.kind`: 3 là chạm băng thứ `cushionIndex` trong khoảng `minNumber`–`maxNumber` (thêm `mustScore` thì phải ăn điểm),
  4 là chỉ cần ăn điểm theo luật 3 băng.
- `NumberLessonTests` tự kiểm mọi bài: phép tính đúng, cú mẫu ngắm đúng số, đạt mục tiêu, ngắm lệch 0,5 số vẫn đạt.

### Bài 4: Bộ 50 (task 74)

Bài bộ số thật đầu tiên, các bài 75–84 soạn theo cách này. Số lấy từ [bo-so.md](bo-so.md).

| Bước | Phần | Phép tính | Đạt khi |
|---|---|---|---|
| 1. Đọc số | Xem mẫu | 40 − 10 = 30 | |
| 2. Xem mẫu | Xem mẫu | 45 − 20 = 25 | |
| 3. Làm theo | Làm theo | 35 − 15 = 20 | băng 3 ở 12–18 |
| 4. Tự tính | Tự tính | 40 − 30 = 10 | băng 3 ở 27–33 |
| 5. Bù số | Xem mẫu | 60 − 40 − 4 = 16 | |
| 6. Làm theo | Làm theo | 60 − 35 − 2 = 23 | băng 3 ở 34–38 |
| 7. Tự tính | Tự tính | 70 − 30 = 40 | băng 3 ở 27–33 và ăn điểm |
| 8. Tự tính | Tự tính | 65 − 40 − 4 = 21 | băng 3 ở 38–43 và ăn điểm |

- Thường cho lệch ±3 số. Thế phải bù thì ngưỡng dưới cao hơn chỗ bi tới khi quên bù, để quên bù là trượt.
- Mức bù là một số hạng không có `scale`, tên "Bù".
- Hàng nút dưới có hai thang: điểm đầu 5 số một nút, điểm trúng 10 số một nút, vì lùi điểm đầu một nút thì điểm trúng chỉ dời nửa
  nút. Thang điểm đầu dừng ở 35, điểm trúng dừng ở 40 để hai dãy không đè nhau.
- Lời mỗi khung tối đa 62 ký tự, tên bước tối đa 10, dài hơn thì tràn thẻ.
- Trượt mà bấm "Xem mẫu" thì về phần Xem mẫu gần nhất, không về bước 1.

### Bài 5: 3 băng con (task 75)

Chia đôi điểm đầu rồi lùi. Số lấy từ [bo-so.md](bo-so.md) mục 2, mỗi nút là 1, số 0 ở góc bi về.

| Bước | Phần | Phép tính | Đạt khi |
|---|---|---|---|
| 1. Đọc số | Xem mẫu | 6 : 2 − 0 = 3 | |
| 2. Xem mẫu | Xem mẫu | 5 : 2 − 0 = 2,5 | |
| 3. Làm theo | Làm theo | 4 : 2 − 0 = 2 | băng 3 ở 0,7–1,3 |
| 4. Tự tính | Tự tính | 7 : 2 − 0 = 3,5 | băng 3 ở 0,7–1,3 và ăn điểm |
| 5. Lùi | Xem mẫu | 6 : 2 − 1 = 2 | |
| 6. Làm theo | Làm theo | 5 : 2 − 1 = 1,5 | băng 3 ở 1,7–2,3 và ăn điểm |
| 7. Tự tính | Tự tính | 4 : 2 − 1 = 1 | băng 3 ở 1,7–2,3 và ăn điểm |
| 8. Tự tính | Tự tính | 7 : 2 − 2 = 1,5 | băng 3 ở 2,7–3,3 và ăn điểm |

- Số lùi = điểm trúng − 1. Quên lùi thì trượt.
- Mọi thế ngắm lệch tới 0,15 nút mỗi bên vẫn đạt, test quét mỗi 0,002 nút. Dò thưa hơn dễ sót khe hẹp mà bi trượt.
- Font không có dấu ÷ nên phép chia hiện ":" khi dùng tiếng Việt, "/" khi dùng tiếng Anh.

## 7. Vòng quay thưởng (task 63)

Không có màn 2D riêng. Từ Menu, camera lướt 1,6 giây tới máy xoay thưởng trong phòng, người chơi chạm nút đỏ trên
máy để quay, bấm Quay lại thì camera lướt về góc Menu. Đứng trước máy thì hai bên tối dần để chỉ thấy máy này.

| Thứ | Vị trí | Ghi chú |
|---|---|---|
| Nút bánh xe | Menu, góc dưới trái, cách mép 60, 270 × 270 | Không khung, không chữ. Đĩa tự xoay, đèn chạy, hào quang; hết lượt thì hào quang dịu đi và xoay chậm. Chạm thẳng vào máy cũng được |
| Quay lại | góc trên trái, 128 | Đĩa đang quay thì chưa thoát. [Back] của Android cũng vậy |
| Bảng tỉ lệ | góc trên phải, 400 × 128 | Mở bảng tỉ lệ từng bậc |
| Quay miễn phí | giữa mép dưới, 560 × 140 | Nút chính. Hết lượt thì ghi "Quay" và khoá. Nút đỏ trên máy 3D vẫn bấm được |
| Màn hình của máy | trên máy 3D | Lượt còn lại, giờ có lượt mới, cây vừa trúng |

Luật (`Assets/Core/PrizeWheel.cs`, test ở `tests/Core.Tests/PrizeWheelTests.cs`):

- Đĩa 20 ô bằng nhau: Common 8 (40%), Rare 6 (30%), Epic 3 (15%), Mythic 2 (10%), Legend 1 (5%). Các cây cùng bậc tỉ lệ
  như nhau. Golden Era không nằm trong vòng vì là thưởng rank.
- Mỗi ngày một lượt miễn phí, đổi ngày lúc 0 giờ Việt Nam, không cộng dồn, không bán lượt.
- Bốc thưởng và lưu xong rồi đĩa mới quay. Tắt app giữa chừng thì lần sau vào máy thấy luôn kết quả.
- Chỉnh giờ máy lùi hay mở lại app không thêm lượt. Chỉnh giờ tới thì lấy trước lượt ngày sau, rồi bị khoá tới khi ngày
  thật vượt qua. Chưa chặn được xoá dữ liệu app, cài lại app hay sửa file lưu, vì chỉ lưu trên máy.

Dựng lại: menu **Carom/Vòng quay/Thêm vào Menu**.

### Nhận cơ và mảnh cơ (task 64)

- Trúng cây chưa có thì mở khoá ngay, dùng được luôn. Trúng cây đã có thì được mảnh cơ (trừ Legend, xem mục 9), gom đủ thì tự chọn cây để đổi
  ở màn Cây cơ. Golden Era không đổi được vì là thưởng rank.

| Bậc | Trúng trùng được | Giá đổi một cây |
|---|---|---|
| Common | 10 mảnh | (ai cũng có) |
| Rare | 20 mảnh | 100 mảnh |
| Epic | 40 mảnh | 200 mảnh |
| Mythic | 60 mảnh | 300 mảnh |
| Legend | thêm một cây có pattern khác, phân tách được 100 mảnh | 500 mảnh |

- Mô phỏng 20 000 người, mỗi ngày quay một lượt, có đủ mảnh là đổi cây bậc cao nhất còn thiếu: một nửa số người đủ 12
  cây trong 74 ngày (80% nằm trong khoảng 54 đến 97 ngày). Không có mảnh thì khoảng 206 ngày.
- Common chỉ có Walnut Classic, cây ai cũng có sẵn, nên ô này gọi là ô **Mảnh cơ**: bảng tỉ lệ ghi "MẢNH CƠ +10", máy
  ghi "+10 MẢNH CƠ". Tỉ lệ và hình trên đĩa không đổi. Thêm cây Common mới vào vòng thì ô tự về tên Common.
- Màn hình máy chỉ ghi bậc, ví dụ "SỬ THI", không ghi tên cây vì màn mở cơ sẽ cho xem. Trúng cây đã có thì thêm dòng
  "Đã có · +60 mảnh cơ".
- Màn Cây cơ: thẻ chưa mở ghi giá mảnh (sáng vàng khi đủ), số mảnh đang có nằm trong viên đỏ ở góc trên bên phải kèm icon
  cơ gãy (`Resources/Cues/ShardCounter`, tạo lúc chạy), nút Dùng thành nút
  Đổi và phải bấm hai lần. Không thêm gì vào scene.
- Lượt quay, cây chờ nhận, cây đã nhận và mảnh nằm chung một chuỗi `PrizeWheel.State`, ghi một lần trước khi đĩa quay.
  Tắt app lúc nào thì hoặc chưa quay, hoặc đã nhận xong. Đừng tách ra nhiều chỗ lưu. Cây trúng từ bản task 63 được nhận
  khi mở app.
- Màn mở cơ nghe `PrizeWheelStore.PrizeWon`: báo lúc đĩa dừng, kèm cây, mới hay trùng, số mảnh.
- Thử trong Editor: **Carom/Vòng quay/Xoá lượt đã quay** cho quay lại mà giữ cây và mảnh; **Carom/Cây cơ/Khoá lại như
  mới** xoá cây và mảnh.

## 8. Màn mở cơ (task 65)

Prototype đã duyệt: `docs/menu-ui/prototype/mo-co/` (mở qua máy chủ, ví dụ `python -m http.server`). Ảnh model hộp:
`mo-co/anh/hop-co.webp`.

- Hiện khi có **cây mới**: trúng ở vòng quay, hoặc đổi mảnh ở màn Cây cơ. Trúng thêm một
  cây Legend cũng tính là cây mới, dòng bậc ghi kèm "Pattern #042". Trúng trùng bậc khác và ô Mảnh cơ thì không mở, màn
  hình của máy đã báo.
- Trình tự: hộp rơi vào, bật hai khoá, mở nắp (2,1 s), camera lướt sát thân cơ rồi lùi ra, chùm sáng bùng sau lưng, hiện
  bậc, tên, mô tả và hai nút. Cả đoạn dài khoảng 3,6 s ở Common tới 6 s ở Legend.
- Chạm đâu cũng bỏ qua được. Nút Quay lại của Android: đang diễn thì bỏ qua, diễn xong thì như "Để sau".
- Diễn xong thì vuốt để xem cây: ngang đưa cây qua lại, dọc lăn cây quanh thân để xem hết vân. Không cho xoay tới lúc cây chĩa
  thẳng vào camera vì cả cây co lại thành một mẩu. Thả tay thì trôi nhẹ. Lời nhắc "Vuốt để xoay cây" ở mép trên, vuốt lần đầu là mất.
- **Dùng ngay**: dùng cây đó, hiện trên bàn từ ván kế tiếp. **Để sau**: giữ cây đang dùng. Cả hai về lại chỗ cũ.
- Cây được mở khoá và lưu **trước** khi màn này hiện, màn chỉ diễn lại. Tắt app giữa chừng thì cây vẫn còn, nhưng không
  diễn lại lần nữa.

| Bậc | Chùm sáng | Khung hộp | Lướt | Hạt bắn ra |
|---|---|---|---|---|
| Common | đồng | bạc | không | 20 |
| Rare | xanh | bạc | 0,9 s | 50 |
| Epic | cam | bạc tối | 1,3 s | 90 |
| Mythic | tím, có tàn lửa | đồng | 1,7 s | 130 |
| Legend | vàng, loé cả màn | vàng | 2 s | 200 |

Viên bậc vẫn theo màu màn Cây cơ (Epic tím, Mythic cam), nên hai bậc này viên và chùm sáng khác màu nhau. Đó là chủ ý.

**Trong code**

- Cách nhận cơ mới (cửa hàng, rank) gọi `CueReveal.Show(cue, pattern)` sau khi đã mở khoá và lưu cây. Không cần thêm gì vào scene:
  màn nằm trong prefab `Resources/CueReveal/CueReveal.prefab`, tự tạo khi cần, đóng thì tự xoá.
- Mọi chuyển động tính từ một biến thời gian trong `CueRevealScreen`, nên bỏ qua chỉ là nhảy thời gian.
- Trong lúc diễn, camera, đèn directional và mọi Canvas khác của scene bị tắt (UI overlay luôn nằm trên thứ camera vẽ),
  đóng thì bật lại.
- Dựng lại prefab: menu **Carom/Cây cơ/Dựng màn mở cơ**. Màu, nhịp, số hạt từng bậc nằm ở `CueRevealBuilder.BuildLooks`.
- Model hộp: `Art/CueCase/`, 3 vật liệu, khoảng 11 000 tam giác. Gốc hộp ở giữa miệng hộp, nắp xoay quanh bản lề, hai
  khoá xoay quanh chân khoá.

## 9. Pattern của cây Legend và phân tách (task 65)

- Chỉ cây Legend có mã pattern, 1 đến 999. Mỗi lần nhận Legend (vòng quay hay đổi mảnh) là **một cây riêng, mã riêng**;
  các cây cùng tên không trùng mã. Mã quyết định vân nằm ở đâu, uốn ra sao và lệch màu nhẹ, cùng mã luôn ra cùng vân.
- Màn Cây cơ: mỗi cây một thẻ, ảnh đúng vân, dòng dưới ghi "#042 · Đã có". Viên bậc của cây đang xem ghi
  "HUYỀN THOẠI · #042". Cây trên bàn, ở Menu và trên thanh lực đều đúng vân của cây đang dùng.
- **Phân tách**: có từ hai cây cùng tên thì dưới nút Dùng có nút "Phân tách +100 mảnh", bấm hai lần. Người chơi tự chọn
  tách cây nào. Cây đang dùng thì phải đổi sang cây khác trước. Cây cuối cùng của mỗi tên không tách được, để không mất hẳn.
- Người chơi đã có Legend từ bản cũ: mở app là cây được bốc một mã rồi giữ luôn.

**Trong code**

- Luật và lưu: `PrizeWheelState` (Core), vẫn chung một chuỗi `PrizeWheel.State`, bản 3, cây có pattern ghi `id:mã`. Đọc được
  bản 1 và 2. Cây đang dùng lưu ở `Cue.Equipped`, cũng dạng `id:mã`.
- Vân: `CuePattern` vẽ lại texture thân và tay cầm một lần lúc hiện cây, vẫn dùng shader Lit cũ. **Phát hành rồi thì đừng
  đổi công thức hay texture gốc**, vì vân của mọi cây người chơi đang giữ sẽ đổi theo.
- Ảnh thẻ có pattern do `CueThumbnail` chụp lúc chạy, mỗi khung hình một thẻ. Thẻ thêm và nút Phân tách nhân bản từ thứ có
  sẵn, nên scene Menu không phải sửa.

## 10. Đấu hạng (Ranked, task 66)

Prototype đã duyệt: [pvp/index.html](menu-ui/prototype/pvp/index.html), có đủ các màn, 4 cỡ máy, hai ngôn ngữ.
Bản hiện tại chơi với **server giả** ngay trong máy. Task 67 nối server thật. Màn thăng hạng (task 68) ở mục 11.

**Bản phát hành chưa có Ranked.** Nút chỉ hiện trong Editor và Development Build (`RankedClient.Available`); bản
phát hành giữ bố cục Menu cũ.

### Luật đã chốt

- Chạm 5 điểm trước thì thắng. Tối đa 20 lượt cơ mỗi người: ai hơn điểm thì thắng, bằng điểm thì ai tới số điểm
  đó trước thắng. Vẫn 0–0 thì đánh tiếp tới khi có người ghi điểm.
- 40 giây mỗi lượt, đỏ khi còn 10 giây. Hết giờ thì mất lượt, hai lượt liền thì thua.
- Trận không tạm dừng: mở menu trận hay Cài đặt thì đồng hồ vẫn chạy. Rời trận là thua.
- Mất mạng thì chờ nối lại 30 giây, quá giờ là thua.

### Các màn

| Màn | Nội dung |
|---|---|
| Menu chính | Nút Ranked (tấm đỏ, trên cùng) có huy hiệu và điểm; Daily Puzzle chuyển sang gỗ; Puzzles và Lessons chung một hàng; Settings cạnh Cues |
| Ranked | Bậc, điểm hạng, thanh lên bậc, thắng thua; nút Find match; bảng xếp hạng 5 người đầu và hạng của mình |
| Tìm trận | Huỷ được. Quá 60 giây báo đang ít người chơi. Ghép xong thì đếm 3 giây rồi vào bàn |
| Trong trận | Bảng điểm phía trên, đồng hồ dưới tấm tên người đang đánh. Khung tên người đang đánh nhấp nháy. Lượt đối thủ ẩn điểm chạm, thanh lực, đường ngắm và hiện cây cơ của họ đang ngắm, kéo lực |
| Menu trận | Tiếp tục, Cài đặt, Rời trận (hỏi lại). Cùng hộp với màn Tạm dừng |
| Mất mạng | Mình mất: hộp chờ nối lại, đếm ngược. Đối thủ mất: thông báo dưới bàn, đếm ngược |
| Kết quả | Thắng, thua, hết giờ, đối thủ rời trận, mất kết nối; điểm hạng cộng trừ; Back to Ranked, Find new match |
| Thăng hạng | Tự mở sau màn kết quả khi lên bậc, xem mục 11 |

### Cách nối

- Giao diện chỉ đọc `IRankedService` (`Assets/App/Scripts/Ranked/`), các sự kiện đi theo gói tin của
  `server/CaromServer/Protocol.cs`. Task 67 viết một lớp khác thay `FakeRankedService`, đổi một dòng trong
  `RankedClient`.
- `PuzzleLoader` tạo prefab `Resources/Ranked/RankedMatch` khi vào bàn để đánh Ranked, nên `CaromTable.unity`
  không đổi. Prefab và phần thêm vào `Menu.unity` dựng bằng menu **Carom > Ranked > Dựng giao diện Ranked**.
- `RankLadder` đổi điểm sang bậc: dưới 680 là Bronze III, mỗi bậc 100 điểm, từ 2080 là Master.
- Thử tình huống khó gặp khi đang Play: menu **Carom > Ranked > Thử khi đang Play**. Cứ bốn trận thì trận thứ hai
  đối thủ mất mạng rồi về, trận thứ ba đối thủ bỏ trận.
- Cây cơ đối thủ vẽ theo `IRankedService.OpponentAimed` (khoảng 10 tin mỗi giây) và `RankedPlayer.cue`. Server chưa
  có hai thứ này, task 59 và 67 cần thêm.
- Màn thăng hạng tự mở **sau** màn kết quả, do `RankedResultPanel` gọi, xem mục 11.

## 11. Màn thăng hạng (task 68)

Theo prototype đã duyệt ở mục 6 của [pvp/index.html](menu-ui/prototype/pvp/index.html): các màn `winup`, `up`, `upbig`,
`upmax`, `winafter`.

- Trình tự: màn kết quả hiện trước, vẫn là bậc cũ, thanh điểm chạy đầy. Sau 2,3 giây màn thăng hạng tự mở. Đóng lại thì
  về màn kết quả, lá cờ và thanh điểm đã sang bậc mới. Bấm "Về Đấu hạng" hay "Tìm trận mới" trong 2,3 giây đó thì mở
  màn thăng hạng ngay, xong vẫn về màn kết quả.
- Không có nút. Chạm lần đầu bỏ qua phần diễn, chạm lần nữa thì đóng. Nút Quay lại của Android như một lần chạm.
- Không lên bậc hoặc tụt bậc thì không có màn này. Tụt bậc chỉ có một dòng ở màn kết quả.
- Mỗi trận lên bậc diễn đúng một lần. Màn này chỉ diễn lại kết quả trận, không lưu gì, nên thoát app giữa chừng thì bậc
  mới vẫn còn và mở lại app không diễn lại.

| Kiểu | Khi nào | Diễn xong sau | Chùm sáng | Mảnh bắn ra |
|---|---|---|---|---|
| Bậc phụ | Silver III lên Silver II | 2,2 s (có cây cơ thưởng: 2,5 s) | 0,65 | 50 |
| Hạng mới | Silver I lên Gold III | 2,75 s | 1 | 130 |
| Cao nhất | Diamond I lên Master | 2,75 s | 1,25, loé cả màn | 200 |

Màu theo hạng mới. Gold, Platinum, Master lấy ở prototype; Bronze, Silver, Diamond chọn theo màu lá cờ
(`RankedUiBuilder.RankUpLooks`).

**Cây cơ thưởng rank**

- Lên bậc ghi ở `CueCatalog` (Golden Era: Gold II) thì màn này báo thêm cây đó.
- Server quyết định và giữ sổ đã thưởng: `MatchEnd.rewardCue` chỉ có giá trị một lần cho mỗi tài khoản, tụt rồi lên lại
  thì trống. Server giả cũng làm vậy, nhớ tới khi tắt game.
- Hiện mới **báo**, chưa mở khoá cây trên máy. Đã chốt: chỉ cấp cây thật khi có server (task 67).

**Trong code**

- `RankUpScreen.Show(điểm trước, điểm sau, cây thưởng, covered)`, prefab `Resources/Ranked/RankUp`, không cần gì trong scene.
  Dựng lại: menu **Carom > Ranked > Dựng màn thăng hạng**.
- Chùm sáng và bụi sáng dùng chung shader, vật liệu với màn mở cơ. `SceneCover` tắt rồi bật lại phần nhìn của scene cho cả hai màn.
- Ảnh `_Banner` và `_Rod` của huy hiệu xuất gấp đôi (496 × 608) vì màn này vẽ lá cờ cao tới 454 đơn vị.
- Thử khi đang Play, menu **Carom > Ranked > Thử khi đang Play**: "Hết trận ngay" có lên bậc phụ, lên hạng, lên Gold II có
  thưởng, lên Master, không lên bậc, tụt bậc (phải đang trong trận); "Xem màn thăng hạng của cả 15 lần lên bậc" thì ở
  màn nào cũng được.

## 12. Đăng nhập (task 71)

Theo prototype đã duyệt [login/index.html](menu-ui/prototype/login/index.html) (mở qua máy chủ từ gốc repo).

Bản hiện tại dùng **tài khoản giả** ngay trong máy, không gửi gì đi. Đăng nhập thật cần phần tài khoản trên server (task 59).

**Bản phát hành chưa có đăng nhập.** Màn đăng nhập và dòng tài khoản chỉ có trong Editor và Development Build
(`AccountClient.Available`).

- Mở app khi chưa đăng nhập: logo thu nhỏ trượt lên giữa, nền thảm mờ đi để lộ phòng bida, form trượt xuống từ sau logo. Đã
  đăng nhập, hoặc đã chọn Chơi khách từ trước, thì vào thẳng Menu.
- Ba lựa chọn: Google, Facebook, Chơi khách. Khách chơi được mọi thứ trừ Đấu hạng; bấm Đấu hạng thì mở màn này.
- Huỷ, lỗi, hết phiên báo một dòng ngay trong form. Mất mạng thì hiện hộp, chỉ khi bấm Google hoặc Facebook. Server không trả
  lời quá 15 giây thì báo lỗi.
- Hết phiên không chặn lúc mở app, chỉ báo khi vào Đấu hạng.
- Cài đặt ở Menu có Đăng xuất và Xoá tài khoản. Nút xoá phải bấm hai lần. Cả hai giữ nguyên cây cơ, mảnh cơ và tiến độ
  trên máy. Lần mở app sau sẽ hỏi đăng nhập lại.
- Dữ liệu trên máy không gắn với tài khoản, nên khách đăng nhập sau không mất gì. Đồng bộ lên server thuộc task 67.

### Cách nối

- Giao diện chỉ đọc `IAccountService` (`Assets/App/Scripts/Account/`). Có server thì viết một lớp thay `FakeAccountService` và
  đổi một dòng trong `AccountClient`.
- Ba prefab `Resources/Account/` tự tạo lúc chạy, không sửa scene. Dựng lại: menu **Carom > Tài khoản > Dựng giao diện**.
- Hộp "Test Login" thay cho hộp của Google hoặc Facebook, chọn được xong, đóng, lỗi.
- Thử khi đang Play: menu **Carom > Tài khoản**, có mất mạng, server không trả lời, hết phiên. "Quên đăng nhập trên máy này" để
  hiện lại màn đăng nhập.

### Trước khi phát hành đăng nhập thật

- Logo Google lấy từ `developers.google.com/static/identity/images/g-logo.png`. Logo Facebook lấy từ gói
  Facebook Brand Asset Pack của Meta, bản Secondary (trắng, cho nền xanh). Cả hai ở `Art/UI/Account/`, không đổi màu hay tỉ lệ. Chữ trên nút Google theo font Google yêu cầu. Chữ "Google"
  nhiều màu là lựa chọn của team, hướng dẫn của Google là một màu `#1F1F1F`, bị yêu cầu thì đổi `UiTranslations.GoogleWord`.
- `docs/cua-hang/noi-dung.md`: câu "không cần tài khoản" ở cả hai ngôn ngữ, Quyền truy cập app, An toàn dữ liệu, link xoá tài khoản.
- `docs/cua-hang/chinh-sach-rieng-tu.html`: phần không có tài khoản, dữ liệu lưu trên máy, thêm dữ liệu tài khoản, Google,
  Facebook và cách xoá.
- Một trang web để xoá tài khoản, Google Play bắt buộc ngoài nút trong app.
- Server nhận cả hai kiểu đăng nhập và xử lý một người dùng cả hai.

## Bảng đo

Script tự kiểm: mọi nút nằm trong vùng an toàn, cạnh ngắn ≥ 8 mm (trừ thanh kéo), trong tầm
ngón cái ở các màn chơi một tay, không đè mặt vải ở màn trong trận. Kết quả lần chạy gần nhất:

| Màn | # | Phần tử | Cỡ (px) | Cạnh ngắn (mm) | Trong vùng an toàn | Tầm ngón cái | Đè mặt vải |
|---|---|---|---|---|---|---|---|
| Menu chính | 1 | Thế ngày | 800x300 | 17.4 | có | thoải mái | - |
| Menu chính | 2 | Giải thế | 800x170 | 9.8 | có | thoải mái | - |
| Menu chính | 3 | Bài học | 800x170 | 9.8 | có | thoải mái | - |
| Menu chính | 4 | Cài đặt | 140x140 | 8.1 | có | thoải mái | - |
| Chọn thế | 1 | Quay lại | 140x140 | 8.1 | có | - | - |
| Chọn thế | 2 | Lọc (mỗi nút) | 300x140 | 8.1 | có | - | - |
| Chọn thế | 3 | Thẻ thế | 330x370 | 19.1 | có | - | - |
| Chọn thế | 4 | Thế kế tiếp | 400x160 | 9.3 | có | - | - |
| Cài đặt | 1 | Đóng | 140x140 | 8.1 | có | thoải mái | - |
| Cài đặt | 2, 3 | Thanh kéo âm lượng | 760x140 | 8.1 | có | thoải mái | - |
| Cài đặt | 4 | Vệt bi | 220x140 | 8.1 | có | thoải mái | - |
| Cài đặt | 5, 6 | Nút chọn (mỗi nút) | 250x140 | 8.1 | có | thoải mái | - |
| Tạm dừng | 1 | Tiếp tục | 800x200 | 11.6 | có | thoải mái | - |
| Tạm dừng | 2–4 | Các nút còn lại | 800x150 | 8.7 | có | thoải mái | - |
| Trong trận | 1 | Vệt bi | 140x140 | 8.1 | có | với tới | không |
| Trong trận | 2, 3 | Âm thanh, Tạm dừng | 140x140 | 8.1 | có | thoải mái | không |
| Trong trận | 4 | Điểm chạm | 250x250 | 14.5 | có | thoải mái | không |
| Trong trận | 5 | Thanh lực | 140x560 | 8.1 | có | thoải mái | không |
| Trong trận | 6 | Xem lại | 170x150 | 8.7 | có | thoải mái | không |
| Trong trận | 7 | Tinh chỉnh hướng | 400x150 | 8.7 | có | thoải mái | không |
| Trong trận | 8 | Bắn | 210x210 | 12.2 | có | thoải mái | không |
| Sau cú đánh | 4, 5 | Xem lại, Gợi ý | 420x150 | 8.7 | có | thoải mái | không |
| Sau cú đánh | 6 | Đánh tiếp | 420x200 | 11.6 | có | thoải mái | không |

Màn Chọn thế không đo tầm ngón cái vì phải cuộn. Nút “Thế kế tiếp” ở đó là lối đi một tay.

## Cần hai người chốt khi duyệt

1. Cách ngắm một tay (chạm = chỉ thẳng, kéo = xoay tương đối, thêm dải tinh chỉnh). Đụng tới
   `AimController` của B.
2. Đã chốt ở task 55: bàn nằm giữa màn hình, `TableCameraFit` chừa hai bên bằng nhau.
3. Có thêm dòng “Tay cầm máy” trong Cài đặt không. Nếu không, người thuận tay trái vẫn chơi
   được nhưng phải với xa hơn.
4. Đổi Canvas Scaler sang 2400 × 1080, Match = 1 ở task 53. Các nút hiện có sẽ phải đặt lại vị trí.
