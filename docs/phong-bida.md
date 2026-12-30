# Phòng bida: tham khảo, bảng màu, mặt bằng

Thiết kế cho task 34. Task 35 dựng khối thô theo file này. Các task 36–45 lấy màu và vị trí đồ từ đây.

## Hướng thiết kế

Phòng theo kiểu lounge công nghiệp, lấy cảm hứng từ Diament Pub & Billiards Club ở Kraków. Các đặc điểm chính:

- tường gạch đỏ cam có đèn hắt, phần còn lại sơn xám than
- trần đen
- sàn thảm đỏ đô ở khu bàn, gạch xám ở khu bar
- quầy bar ấm, có đèn chùm, đặt cuối phòng
- sofa da dọc tường

Mặt bàn là chỗ sáng nhất phòng. Xung quanh bàn tối, nên khi chơi luôn nhìn rõ bàn.

Không chép từ quán thật:

- hình kim cương lớn trên tường
- logo, tên quán
- tranh bi số 8
- áp phích quảng cáo

Biển neon ghi chữ chung "Billiard", nét tự vẽ; tranh tường ghi tên game (task 43). Chai trên kệ không có nhãn hiệu thật (task 40).

Bàn giữ nguyên bàn carom và vải hiện có. Quán thật dùng bàn pool có lỗ, vải xanh dương; không theo phần này.

## Ảnh tham khảo

Chỉ ghi link, không lưu ảnh vào repo vì ảnh có bản quyền của chủ quán.

| # | Ảnh | Lấy gì |
|---|---|---|
| 1 | [Diament: khu bàn, nhìn ngang](https://klubdiament.pl/wp-content/uploads/2022/02/klub-diament-1-1-scaled.jpg) | Bàn xếp hàng, cụm 3 chụp đèn trên bàn, thảm đỏ đô, cột tối, đèn chùm phía xa |
| 2 | [Diament: khu bàn nhìn về quầy bar](https://klubdiament.pl/wp-content/uploads/2024/03/D2-1-1.jpg) | Bàn đặt trước quầy bar, đèn chụp nón đen treo trên thanh, sofa dọc tường gạch |
| 3 | [Diament: quầy bar chính diện](https://klubdiament.pl/wp-content/uploads/2019/09/bilard-krakow.jpg) | Đèn chùm pha lê tròn, kệ chai có đèn nền, tường gạch hắt sáng |
| 4 | [Diament: quầy bar chéo góc](https://klubdiament.pl/wp-content/uploads/2019/09/bar-krakow.jpg) | Quầy dài, viền phát sáng, ghế cao, sàn gạch xám, chiều sâu phòng |
| 5 | [Diament: quầy whisky](https://klubdiament.pl/wp-content/uploads/2019/09/whisky-bar-krakow.jpg) | Đèn chùm thành hàng, trần đen, tủ lạnh kính sau quầy |
| 6 | [Diament: góc sofa và phi tiêu](https://klubdiament.pl/wp-content/uploads/2022/02/slajd-2-do-galerii-1-scaled.jpg) | Sofa da đen, gối đỏ, vàng, navy, máy phi tiêu dọc tường gạch |
| 7 | [Diament: tường gạch sau bàn](https://klubdiament.pl/wp-content/uploads/2024/03/D1-1-1.jpg) | Gạch và mạch vữa nhìn gần, đèn hắt ấm |
| 8 | [Diament: kệ chai](https://klubdiament.pl/wp-content/uploads/2024/03/D3-1-1.jpg) | Kệ chai nhiều tầng có đèn |
| 9 | [Jac's on Bond, New York (Dezeen)](https://www.dezeen.com/2023/11/18/jacs-on-bond-bar-noho-new-york-gachot-studios/) | Quầy gỗ tối, mặt đá, đèn tường đồng: hướng thay thế ấm hơn |
| 10 | [Houzz: đèn treo trên bàn bida](https://www.houzz.in/photos/pool-table-lighting-phbr0lbl-bl~l_161035?fi=36) | Kiểu và chiều cao đèn treo hàng ba |

Ảnh 1–8 lấy từ [thư viện ảnh của Diament](https://klubdiament.pl/en/about-us/gallery/). Quán có thêm [tour ảo 360°](https://klubdiament.pl/en/virtual-tour/).

## Bảng màu

![Bảng màu](phong-bida/bang-mau.svg)

Cách ra số: lấy mẫu màu trên ảnh 1, 3, 4 và 6. Ảnh chụp dưới đèn vàng, nên tôi kéo các số về màu vật liệu dưới ánh sáng trung tính. Ví dụ gạch đo được từ `#991704` (chỗ tối) tới `#C55E25` (chỗ đèn hắt), chọn `#9A4A2C`.

Không dùng màu tối hơn `#1C1B20`. Màu đen tuyền trong URP làm vật thể mất khối khi bake sáng.

| Vật liệu | BaseColor | Dùng cho |
|---|---|---|
| Gạch tường nhấn | `#9A4A2C` | Tường sau quầy bar, hai tường X |
| Xám than | `#2E2F33` | Tường còn lại, cột, chân tường |
| Trần | `#1C1B20` | Trần, ống, dầm |
| Thảm đỏ đô | `#5C1E28` | Sàn khu bàn |
| Sàn gạch xám | `#46474A` | Sàn khu bar |
| Gỗ tối | `#3A2A20` | Mặt quầy, bàn nhỏ, khung bảng điểm |
| Da đen | `#221E1C` | Sofa, ghế cao |
| Đồng thau | `#B08D57` | Tay vịn quầy, khung đèn chùm (metallic) |
| Gối đỏ / vàng / navy | `#A3242B` / `#D9A62E` / `#1F2A4A` | Điểm nhấn trên sofa |

| Đèn | Nhiệt độ màu | Ghi chú |
|---|---|---|
| Đèn trên bàn | 4500 K | Trung tính, để màu bi đúng |
| Đèn chùm quầy bar | 2700 K | Ấm |
| Đèn hắt tường gạch | 2400 K | Rất ấm, chỉ chiếu lên tường |

## Mặt bằng

![Mặt bằng](phong-bida/mat-bang.svg)

Toạ độ Unity, đơn vị mét. Gốc (0, 0) ở tâm bàn chính, X dọc bàn, Z ngang bàn. Camera mặc định ở (0; 2,932; −2,226) nhìn về +Z, nên bàn phụ và quầy bar nằm phía sau bàn chính trong khung hình.

| Thứ | X | Z | Ghi chú |
|---|---|---|---|
| Phòng | −5,00 … 5,00 | −3,30 … 9,20 | 10,0 × 12,5 m, trần cao 3,4 m |
| Bàn chính | −1,54 … 1,54 | −0,83 … 0,83 | Mặt ngoài 3,08 × 1,66 m |
| Vùng trống quanh bàn chính | −3,04 … 3,04 | −2,33 … 2,33 | 1,5 m mỗi phía, không đặt gì |
| Bàn phụ 1 / 2 | tâm ∓2,29 | tâm 4,66 | Cách nhau 1,5 m, cách bàn chính 3,0 m |
| Ghế cao | −3,60 … 3,60 | 6,69 … 7,14 | Cách bàn phụ 1,2 m |
| Quầy bar | −3,80 … 3,80 | 7,14 … 7,74 | Cao 1,10 m |
| Lối pha chế | −3,80 … 3,80 | 7,74 … 8,69 | Rộng 0,95 m |
| Kệ chai | −3,80 … 3,80 | 8,69 … 9,20 | Sát tường cuối |
| Sofa | −3,50 … 3,50 | −3,30 … −2,50 | 2 sofa 3 chỗ, bàn tròn ở giữa; sau lưng camera mặc định |
| Giá cơ | tường X = −5 | −0,65 … 0,25 | Treo tường, cao 0,50 … 1,93 m, nhô 0,08 m, 8 chỗ |
| Bảng điểm | tường X = −5 | 1,50 … 2,70 | Treo cao 1,6 m |
| Máy phi tiêu | tường X = +5 | −2,43 … −0,57 | 2 máy, sâu 0,6 m |
| Máy xoay thưởng (chỉ scene Menu) | đè lên máy phi tiêu bên trái, (5; 0; −0,95), xoay Y 90° | | Task 63. Prefab `PrizeWheel`, không static, không có trong CaromTable |
| Biển neon Billiard | tường X = +5 | 0,62 … 2,83 | Cao 1,45 … 2,65 m, chữ xanh, khung hồng, ba bi trắng, đỏ, vàng |
| Tranh tường | tường X = −5 | 3,82 … 5,51 | Cao 1,25 … 2,35 m, có tên game |
| Cửa ra vào | tường X = +5 | 6,00 … 7,20 | Gần quầy bar |

Đèn:

- **Bàn chính:** 3 chụp nón đen, đường kính 0,5 m, đặt tại X = −1, 0, +1 và Z = 0. Đáy chụp cao 1,76 m, tức 1,0 m trên mặt vải.
- **Bàn phụ:** cùng kiểu đèn với bàn chính.
- **Quầy bar:** 5 đèn chùm tại X = −3; −1,5; 0; 1,5; 3 và Z = 7,44.
- **Đèn rọi trần:** 9 đèn ống đen, cao 3,3 m, nguồn sáng Baked. 5 đèn rọi tường gạch tại X = ±4,65; 4 đèn trên 2 ray rọi sofa tại X = ±1,25 và ±2,7, Z = −2,45.
- **Gối sofa:** nằm trong `Carom_Room_Sofa.fbx`, vật liệu riêng `MAT_Room_Pillow`. FBX này mang sẵn UV ánh sáng (kênh thứ hai) và tắt Generate Lightmap UVs, để giữ ánh sáng đã bake. Xuất lại sofa thì giữ kênh đó, nếu không phải bake lại.

Các số trên do `phong-bida/mat-bang.py` kiểm tra và in ra:

- Không món đồ nào lấn vào vùng trống 1,5 m quanh bàn chính, và vùng này nằm trọn trong phòng.
- Từ camera mặc định, tia đi qua mép dưới chụp đèn chạm mặt bi ở Z = 1,39 trở ra, ngoài mép băng xa (Z = 0,71). Đèn không che mặt bàn.
- Bàn phụ cách tường X 1,17 m, dưới 1,5 m. Bàn phụ chỉ để trang trí, không ai đánh trên đó nên chấp nhận được.

Chạy lại sau khi sửa số:

```powershell
$env:PYTHONIOENCODING = "utf-8"; python docs/phong-bida/mat-bang.py docs/phong-bida
```

## Còn mở

- **Camera:** task 16 sẽ cho camera xoay quanh bàn. Nếu camera ra xa tâm bàn hơn 3,0 m thì cần kiểm tra lại tường X = ±5 và sofa ở Z = −2,5.
- **Kích thước phòng:** phòng rộng 125 m². Nếu lightmap trên điện thoại quá nặng (task 39) thì rút chiều Z bằng cách bỏ lối pha chế, đưa kệ chai sát quầy.
