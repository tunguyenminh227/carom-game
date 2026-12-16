# 14 cú mẫu đo từ video (việc 13)

Nguồn: 14 video quay từ trên xuống, có chữ chìm "Yeu Bida 3C". Repo công khai nên không đưa
video lên đây; trường `source` chỉ để đối chiếu với bản lưu riêng.

- `cu-XX.json`: mỗi cú một file. Tên trường theo `Assets/Shared`, đơn vị mét, giây, radian.
- `chuan.json`: cú đánh đã dò cho từng cú và kết quả chuẩn, do test `PhysicsGolden` đọc.
- `tong-hop.png`: đường bi vẽ lại từ dữ liệu (bi đặc là lúc đầu, vòng rỗng là lúc cuối).

## Test `PhysicsGolden`

Chạy: `dotnet test tests/Core.Tests --filter PhysicsGolden`. Test đánh lại 14 cú bằng lõi vật lý rồi so:

| So với | Đạt khi |
|---|---|
| Kết quả chuẩn | Ăn điểm hay không và số băng từng bi giống hệt, điểm dừng lệch không quá 1 mm |
| Video, 3 giây đầu | Lệch (rms, cả ba bi) không quá `videoLimitMm`; ít nhất 8/10 cú chính dưới 15 mm |

Cú đánh trong `chuan.json` được dò lại quanh số đo trong `cu-XX.json` bằng vật lý phiên bản 2, vì
số đo trong video không đủ chính xác để đánh thẳng. Lệch với video hiện tại, mm:

| Cú | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Lệch | 11,2 | 14,9 | 13,8 | **18,3** | 9,8 | **27,7** | 11,6 | 2,5 | **38,4** | 12,5 | 11,1 | 5,9 | **48,8** | 5,1 |
| Cho phép | 15 | 15 | 15 | 20 | 15 | 30 | 15 | 15 | 40 | 15 | 15 | 15 | 50 | 15 |

Cú 4, 6, 9, 13 chưa khớp video. Mức cho phép của chúng chỉ để lõi vật lý không tệ hơn, không có
nghĩa là đúng. Test cũng chưa đòi đúng thứ tự va chạm như video.

Khi cố ý đổi vật lý và đã xác nhận đường bi mới đúng hơn:

1. Tăng `TableSpec.PhysicsVersion`.
2. Ghi lại kết quả chuẩn rồi chạy lại test. PowerShell:
   `$env:CAROM_GHI_CHUAN=1; dotnet test tests/Core.Tests --filter PhysicsGolden; $env:CAROM_GHI_CHUAN=$null`.
   Lần chạy này luôn báo hỏng, để không nhầm với đạt.
3. Phần so với video vẫn dùng cú đánh dò bằng vật lý cũ. Nếu nó hỏng thì phải dò lại cú đánh trước,
   đừng nới mức cho phép. Công cụ dò nằm ở bản lưu riêng, chưa có trong repo.

## Trường trong file

| Trường | Ý nghĩa |
|---|---|
| `role` | `main`: 10 cú đề xuất dùng để chỉnh. `check`: cú 1, 2, 4, 13, để dành kiểm |
| `layout` | Tâm ba bi trước cú đánh, đọc thẳng được vào `BallLayout` |
| `shot` | Đọc thẳng được vào `Shot`. `sideSpin`, `topSpin` là số **ước lượng** |
| `shotError` | Sai số ước lượng của góc, tốc độ, điểm chạm |
| `tipMark` | Chấm điểm chạm vẽ trong video, theo bán kính bi. Phải +, trên + |
| `measured.*Path` | Tâm bi theo thời gian, tính từ lúc chạm cơ. Điểm bi bị che đã bỏ |
| `measured.collisions` | `kind` 0 là chạm bi, 1 là chạm băng; số bi và băng theo `BallId`, `CushionId` |
| `measured.scored` | Đủ 3 băng trước bi thứ hai, nhìn thấy trong video |
| `measured.stopped` | Bi đã dừng hẳn khi video hết hay chưa. Nhiều video hết trước khi bi dừng |

## Độ tin cậy

| Đại lượng | Sai số | Cách biết |
|---|---|---|
| Vị trí bi | khoảng 3 mm, có thể hơn lúc bi đi nhanh | 28 nút trên băng khớp 1,4 mm; hai bi chạm nhau đo 58–61 mm, đúng ra 61,5 |
| Thời gian | 0,02 s | Một khung gốc. Nhịp khung của cả video đều, khớp 94–100% số khung |
| Tốc độ đầu | 3%; cú 6 và 7 là 8% | Đoạn bi chạy trước va chạm đầu. Cú 6, 7 chạm bi quá sớm nên suy từ mô phỏng |
| Góc | 0,1–0,2°; cú 6 và 7 là 1,5° | Như trên, cú 6 và 7 đối chiếu thân cơ |
| Điểm chạm | ±0,15 bán kính | Xem dưới |

## Giả định cần biết

1. **Cỡ bàn 2,84 × 1,42 m, bi 61,5 mm.** Không ai đo bàn này. Bàn đúng tỷ lệ 2:1 và cỡ bi đo
   được hợp với cỡ này, không hợp với bàn 2,54 m.
2. **Video gốc 50 hình/giây.** Phần lớn video bị phát chậm, khoảng một nửa. Thời gian ở đây đã
   quy về tốc độ thật bằng cách đếm khung gốc. Sau khi quy đổi, cả 14 cú cho cùng một cỡ hệ số lăn
   (0,0045–0,007), trước đó lệch nhau 3–4 lần. Nếu video gốc không phải 50 hình/giây thì mọi
   tốc độ sai cùng một tỷ lệ.
3. **Điểm chạm.** Chấm trong video phần lớn nằm ở 0,70–0,75 bán kính, xa hơn giới hạn 0,5 của game,
   nên không thể dùng thẳng. `shot` lấy chấm × 0,65 và chặn ở 0,5. Hệ số 0,65 rút từ ba cú khớp tốt
   nhất (8, 12, 14), nên khi chỉnh hằng số phải để điểm chạm tự do trong ±0,15.
4. Không biết loại nỉ và bàn có sưởi hay không.

## Điều cần chú ý từng cú

- Cú 1: tốc độ 6,5 m/s, cú mạnh nhất trong bộ. Bi trắng
  chạm vàng và băng trái gần như cùng lúc.
- Cú 2, 4, 13: chạm bi và băng gần như cùng lúc; cú 4 bi đỏ bị người che khoảng 0,2 s.
- Cú 9: bi cái là bi vàng.
- Cú 11: video hết trước khi bi trắng tới bi đỏ, nên `scored = false`. Ba băng đầu không vướng bi nào,
  rất tốt để chỉnh băng.
- Cú 12: bi trắng chỉ chạm rất nhẹ bi đỏ ở cuối.
- Thời điểm chạm cơ suy ngược từ đường bi. Thứ tự các va chạm cách nhau dưới 0,03 s là soát bằng mắt.

## Gợi ý đã dùng cho việc 14

- Ma sát trượt đo trực tiếp ở các cú có đoạn trượt dài: khoảng 0,23–0,28 (game 0,2).
- Hệ số lăn 0,0045 lúc chậm, khoảng 0,0065 ở 1,3 m/s (game 0,01). Bi trong game dừng sớm hơn thật.
- Khớp thử bằng lõi hiện tại: cú chậm (8, 12) lệch 2 mm trong 2,5 s đầu. Cú nhanh (5, 11) lệch
  12–16 mm từ sau băng đầu. Đo lại ở việc 14: lệch do công thức băng và các hệ số ma sát, không
  cần độ nảy thay đổi theo tốc độ.

## Đã sửa

- Thời gian của cú 1, 2, 4, 5, 6, 8, 9, 10, 12, 13, 14. Bản đầu đoán thời gian từng khung theo
  chuyển động của bi nên sai khi bi chậm: cú 1, 5, 6, 8, 14 bị kéo dài gấp đôi sau va chạm
  cuối, các cú còn lại lệch 0,02–0,08 s. Nay tính theo nhịp khung đều của cả video. Vị trí bi,
  cú đánh và thứ tự va chạm không đổi.
