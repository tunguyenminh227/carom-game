# Bộ số 3 băng trên bàn của game (task 73)

Bảng số dùng để soạn bài học 74–84. Đo bằng `tools/NumberSystems`, **`physicsVersion` 2**. Đổi vật lý thì phải đo lại.

Trạng thái: cả ba nhóm Cơ bản, Trung cấp, Nâng cao **đã duyệt** ngày 02/01/2027.

Mỗi điều ghi một trong ba loại:

- **[Nguồn]** có trong tài liệu dẫn kèm.
- **[Đo]** tự suy ra từ đo trên bàn của game, không phải của tác giả bộ số.
- **[Chưa biết]** chưa tìm được, không đoán.

## Quy ước chung

| Mục | Quy ước |
|---|---|
| Điểm đầu, điểm đánh | Đường ngắm kéo dài tới **hàng nút trên gỗ**, không phải mép băng. [Đo] cả ba bộ Cơ bản và các bộ Trung cấp theo công thức nguồn đều lệch ít nhất khi đọc kiểu này |
| Số ở góc bàn | Đường ngắm đi qua đúng góc của mép băng |
| Điểm trúng | Chỗ tâm bi chạm băng thứ 3 (A-băng Ngắn - Dài: băng 2, A-băng đảo: băng 2, A-băng 3 dài và Bộ 50 băng 4: băng 4, Lăng: băng 5), chiếu thẳng ra băng. [Nguồn 1] cũng đọc ở cạnh băng, không theo tia đâm vào nút |
| Nút | 20 nút, cách nhau 0,355 m. Độ lệch ghi theo **nút** để so được giữa các bộ |
| Ép phê, trô | Tính theo bán kính bi như `Shot`; ép dương là thuận chiều đi |
| 1 ép phê | [Đo] = 0,15 bán kính: 1 ép dời điểm trúng khoảng nửa nút, 2 ép (0,30) một nút, khớp [Nguồn 2] |
| Giới hạn | Game chỉ cho ép tới 0,5, nên 3 ép (0,45) chỉ được khoảng 1,3 nút, không phải 1,5; 4 ép không đánh được |
| Cách đo | Chỉ có bi cái, chạm băng trước. Cú chạm cadre trước thì bi mất lực và đổi xoáy, **chưa đo** |

Trong bảng: "điểm lập bảng" là các số dùng để tìm mức bù; "điểm kiểm" nằm giữa các số đó, không dùng khi lập bảng.

## Bảng chốt 3 bộ Cơ bản

| | Bộ 50 | 3 băng con (chia đôi) | 0 - 3 - 6 |
|---|---|---|---|
| Đường đi | Dài - Ngắn - Dài | Dài - Ngắn - Dài | Ngắn - Dài - Ngắn |
| Ngắm vào | đầu − trúng, rồi bù | nửa số nút, rồi lùi (trúng − 1) nút | đầu − trúng |
| Lực | 3,5 m/s | 3 m/s | 3,5 m/s |
| Ép phê | 0,30 (2 ép) thuận | 0,30 (2 ép) thuận | 0 |
| Trô | 0,2 | 0,2 | 0,4 |
| Vùng dùng | đầu 30–70, trúng 10–40 | đầu 2–8, trúng 0,5–3 | đầu 4–8, trúng 1–6 (đầu 1–3 cần bảng bù) |
| Công thức gốc lệch (rms / lớn nhất) | 0,11 / 0,26 nút | 0,50 / 0,95 nút | 0,34 / 1,41 nút, 12/55 cú hỏng |
| Sau khi bù, điểm kiểm (rms / lớn nhất) | 0,07 / 0,18 nút | 0,06 / 0,15 nút | 0,05 / 0,13 nút |
| Lực lệch ±20% | 0,08 nút | 0,07 nút | 0,09 nút |
| Ép lệch ±0,05 | 0,16 nút | 0,15 nút | **0,29 nút** |

Hai dòng cuối là rms của điểm kiểm khi đánh lệch. Lực gần như không ảnh hưởng, **ép phê mới là thứ phải đánh chuẩn**,
nhất là bộ 0 - 3 - 6. Từ 2 m/s trở lên bi đi được ít nhất 4 băng.

## 1. Bộ 50

![Bộ 50](bo-so/bo-50.svg)

- **Đánh số** [Nguồn 1, hình]: điểm đầu ở góc là 50; theo băng dài mỗi nút bớt 5 (45, 40, 35…); theo băng ngắn là 60, 70 ở nút 1,
  2, rồi 80, 90, 100 mỗi nửa nút. Điểm đánh và điểm trúng tính từ góc, mỗi nút 10, tới 50 và 40; xa hơn thì số dày hơn.
- **Công thức** [Nguồn 1, 3]: điểm đánh = điểm đầu − điểm trúng.
- **Ép phê** [Nguồn 1, 3]: 2 ép khi tính tới băng 3, 3 ép khi tính tới băng 4.
- **Lực** [Nguồn 3]: lực êm. **Trô** [Chưa biết] trong tài liệu; 0,2 là [Đo].
- **Bảng bù trong tài liệu** [Nguồn 1, 3]: đầu 45/40/35/30/20 là −1/−2/−3/−4/−6, đầu 60/70/80/90 là +3/+5/+7…8/+9…10.
  Nguồn 3 ghi rõ bảng này **chỉ cho băng 4**, tới băng 3 thì không bù. Game tính ở băng 3 nên không dùng bảng này.
  Băng 4 và băng 5 ở mục 10.

**Bảng bù của game** [Đo], cộng vào điểm đánh:

| Trường hợp | Bù |
|---|---|
| Điểm trúng tới 30 | 0 |
| Điểm trúng 35 | −2 |
| Điểm trúng 40 | −4 |
| Điểm đầu 50–55 và điểm trúng tới 25 | +1,5 |
| Điểm đầu 70 | 0, kể cả khi trúng 35–40 |

Ví dụ: đầu 50, trúng 40 thì 50 − 40 − 4 = ngắm 6. Đầu 50, trúng 20 thì 50 − 20 + 1,5 = ngắm 31,5.

Điểm trúng lệch bao nhiêu **số** khi chưa bù (10 số = 1 nút; trống là ngoài vùng dùng):

| Đầu \ Trúng | 10 | 15 | 20 | 25 | 30 | 35 | 40 |
|---|---|---|---|---|---|---|---|
| 30 | −0,6 | 0,1 | 0,6 | 1,3 | | | |
| 35 | −0,3 | 0,2 | 0,4 | 0,4 | 0,3 | | |
| 40 | 0,0 | 0,4 | 0,5 | 0,2 | −0,4 | | |
| 45 | 0,4 | 0,6 | 0,6 | 0,1 | −0,7 | −1,8 | |
| 50 | 2,0 | 2,1 | 1,8 | 1,2 | 0,3 | −0,9 | −2,4 |
| 55 | 1,0 | 1,4 | 1,4 | 0,9 | 0,2 | −1,0 | −2,4 |
| 60 | −1,6 | −0,4 | 0,1 | 0,0 | −0,5 | −1,4 | −2,7 |
| 65 | −0,3 | −1,9 | −0,9 | −0,5 | −0,6 | −1,3 | −2,4 |
| 70 | 1,8 | 0,4 | −1,3 | −0,3 | −0,1 | −0,5 | −1,4 |

Lưu ý khi soạn bài 74:

- Bài thật là `bai-hoc-4` (3,5 m/s, ép 0,30, trô 0,2). Bài chỉ ra đề ở đầu 35–45 và 60–70, chỉ dạy bù cho điểm trúng 35 và 40. Mức +1,5
  của đầu 50–55 và ngoại lệ đầu 70 không nhắc trong bài.
- Đầu 50 là góc bàn, không có nút, và game đọc ra 50 cho cả một khoảng hướng ngắm gần góc. Nên ra đề ở 35–45 trước.
- Bi cái nên cách băng đánh tới ít nhất nửa đường; gần hơn thì bi chưa kịp lăn đều, lệch tới 0,3 nút.

## 2. 3 băng con: chia đôi

![Chia đôi](bo-so/chia-doi.svg)

- **Đánh số** [Nguồn 2, hình]: điểm đầu và điểm trúng mỗi nút 1, tính từ góc mà bi sẽ về. Điểm đánh mỗi nút 2.
- **Công thức gốc** [Nguồn 2]: điểm đánh = điểm đầu − điểm trúng, **không ép phê**. Đánh vào nửa số nút thì về góc.
- **Ép phê** [Nguồn 2]: về góc rồi thì mỗi ép phê thêm nửa nút.

**[Đo]** Trên bàn của game công thức gốc không ép lệch nhiều: trúng 2 thì thiếu khoảng 0,8 nút, trúng 3 thì thiếu 1,3 nút. Ép
phê thì đúng như nguồn, và không phụ thuộc điểm đầu (ngắm nửa số nút, điểm trúng theo nút):

| Ép | Đầu 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|
| 0,15 (1 ép) | 0,57 | 0,56 | 0,55 | 0,55 | 0,57 | 0,58 | 0,70 |
| 0,30 (2 ép) | 0,97 | 0,96 | 0,96 | 0,98 | 1,01 | 1,04 | 1,19 |
| 0,45 (3 ép) | 1,31 | 1,29 | 1,30 | 1,33 | 1,36 | 1,41 | 1,57 |

**Cách dùng đề xuất** [Đo]: giữ nguyên ép 0,30.

1. Ngắm vào **nửa số nút** của điểm đầu: bi về nút 1.
2. Muốn trúng xa thêm bao nhiêu nút thì **lùi điểm ngắm bấy nhiêu nút** về phía góc; gần hơn thì tiến lên.

Ví dụ: đầu 6, trúng 2. Nửa của 6 là nút 3, lùi 1 nút, ngắm nút 2. Đo được 2,04.

Bài thật là `bai-hoc-5`: điểm đánh đếm mỗi nút 1, chỉ ra đề ở đầu 4–7, trúng 1–3. Lời khuyên bi cái gần giữa bàn thì dùng bộ này, sát băng ngắn
thì dùng Bộ 50 là của game, không có trong nguồn.

Phần "ép 0,30 về nút 1 rồi lùi từng nút" là cách rút gọn của game, không phải lời của Nguồn 2.

## 3. Bộ 0 - 3 - 6

![0 - 3 - 6](bo-so/0-3-6.svg)

- **Đường đi** [Nguồn 4]: Ngắn - Dài - Ngắn, **không ép phê**, hợp với thế đánh băng trước.
- **Đánh số** [Nguồn 4, hình]: điểm đầu trên băng dài, mỗi nút 1, tính từ góc gần băng ngắn sẽ đánh vào. Điểm đánh trên băng
  ngắn: giữa băng là 0, mỗi nút 3, nên nút kế là 3 và góc xa là 6 (phía bi cái là số âm). Điểm trúng trên băng ngắn kia: mỗi nút 2, từ 0 tới 8.
- **Công thức** [Nguồn 4]: điểm đánh = điểm đầu − điểm trúng.
- **Trô** [Nguồn 4, hình]: điểm chạm ở phía trên tâm. 0,4 là [Đo].
- **Lực** [Chưa biết] trong tài liệu; 3,5 m/s là [Đo].
- Không phải "bộ số cộng": bộ cộng là bộ khác, đi Ngắn - Dài - Dài, 2 ép phê, đầu + đánh = trúng [Nguồn 5].

**[Đo]** Đầu 4–8 dùng thẳng công thức gốc: rms 0,17 nút, 95% dưới 0,32 nút. Đầu 1–3 thì phải bù.

Bảng bù, cộng vào điểm đánh (3 số = 1 nút):

| Đầu \ Trúng | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|
| 1 | −3 | −2,5 | −1,5 | −1 | −0,5 | +0,5 | +1 |
| 2 | −1,5 | −1 | −1 | −0,5 | 0 | +0,5 | +1 |
| 3 | −0,5 | −0,5 | −0,5 | 0 | +0,5 | +0,5 | +1 |
| 4 | 0 | 0 | 0 | 0 | +0,5 | +0,5 | +1 |
| 5 | 0 | 0 | 0 | 0 | 0 | +0,5 | +0,5 |
| 6 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 7, 8 | −0,5 | −0,5 | −0,5 | −0,5 | −0,5 | −0,5 | −0,5 |

Đề xuất cho bài Cơ bản: chỉ ra đề ở đầu 4–6, trúng 1–5, không cần dạy bảng bù.

## Đã duyệt cho Cơ bản

1. 3 băng con dùng chia đôi, không dùng Bola Hàn Quốc [Nguồn 6]: Bola tính bằng độ dày chạm bi cadre, khung bài chưa có chỗ dạy.
   Bola chưa đo.
2. 3 băng con đi Dài - Ngắn - Dài theo Nguồn 2, 7. Ngắn - Dài - Ngắn là "3 băng cha" [Nguồn 8].
3. 0 - 3 - 6 đi Ngắn - Dài - Ngắn không ép phê, không phải hệ cộng.

## Bảng chốt Trung cấp

| | Tuzul | Plus (bộ số cộng) | A-băng Ngắn - Dài - Dài | A-băng Dài - Dài - Dài | Cúp bê | Cúp bê ép nghịch |
|---|---|---|---|---|---|---|
| Đường đi | Ngắn - Dài - Ngắn | Ngắn - Dài - Dài | Ngắn - Dài, cadre, Dài | Dài - Dài - Dài | Dài - Dài - Ngắn | Dài - Dài - Ngắn |
| Ngắm vào | đầu + 10 − trúng, rồi bù | trúng − đầu | đầu × số trúng mới | đầu + khoảng cách ÷ 3 | đầu × số trúng mới | như cúp bê, rồi bớt 4–6 |
| Lực | 3,5 m/s | 3,5 m/s | 3,5 m/s | **5 m/s** | 2,5 m/s | 2,5 m/s |
| Ép phê | 0,30 thuận | **0,15** thuận | 0 | 0 | 0 | 0,30 nghịch |
| Trô | 0,2 | 0,2 | 0,2 | 0,4 | 0,2 | 0,2 |
| Vùng dùng | đầu 5–30, trúng 2,5–17,5 | đầu 20–50, trúng 50–75 | đầu 1,5–4, trúng 2–4,5 | khoảng cách 0,5–6 nút | đầu 4–7, trúng 5,25–6,75 | đầu 5–7, trúng 5,25–6,5 |
| Gốc lệch (rms / lớn nhất) | 0,31 / 0,63 nút, 1/39 hỏng | 0,19 / 0,46 nút | 0,87 / 1,45 nút | 0,04 / 0,05 nút | 0,35 / 0,86 nút, 4/28 hỏng | không có công thức nguồn |
| Sau bù, điểm kiểm | 0,03 / 0,07 nút | 0,09 / 0,17 nút | 0,10 / 0,19 nút | 0,04 / 0,05 nút | 0,07 / 0,15 nút | 0,09 / 0,14 nút |
| Lực lệch ±20% | 0,06 nút | 0,11 nút | 0,21 nút | **0,41 nút** | 0,21 nút | 0,15 nút |
| Ép lệch ±0,05 | 0,29 nút | 0,39 nút | **1,08 nút, 5/25 hỏng** | 0,36 nút | **0,61 nút, 3/18 hỏng** | 0,16 nút |

Hai dòng cuối lấy chiều lệch nặng hơn. Các bộ **không ép phê** đòi đánh đúng tâm: lệch ép 0,05 là sai nửa nút tới một nút. Khi
soạn bài, game nên khóa sẵn ép phê ở các bước đầu. Cúp bê ép nghịch thì ngược lại, ít nhạy hơn hẳn cúp bê không ép.

## 4. Tuzul

![Tuzul](bo-so/tuzul.svg)

- **Đánh số** [Nguồn 9, hình]: điểm đầu trên băng ngắn 0–20, mỗi nút 5; sang băng dài là 24, 26, 28, 30 (giữa bàn), 32, 34.
  Điểm đánh trên băng ngắn kia 0–40, mỗi nút 10. Điểm trúng cùng băng với điểm đầu, 0–20. Số 0 ở phía bi chạy về.
- **Công thức** [Nguồn 9]: ép phê × 5 − điểm trúng = điểm đánh − điểm đầu. Với 2 ép: **đánh = đầu + 10 − trúng**.
- **Cách đọc** [Nguồn 9]: nguồn đọc điểm trúng theo tia; game đọc ở chỗ bi chạm băng như các bộ khác, phần khác nhau nằm trong bảng bù.
- **Lực, trô** [Chưa biết] trong tài liệu; số ở trên là [Đo].
- Nguồn 10 có Tuzul không ép phê tính ở băng 4; chưa đo.

Bảng bù [Đo], cộng vào điểm đánh (10 số = 1 nút):

| Đầu \ Trúng | 2,5 | 5 | 7,5 | 10 | 12,5 | 15 | 17,5 |
|---|---|---|---|---|---|---|---|
| 5 | +2,5 | +1 | +0,5 | +0,5 | +1 | +1,5 | +1,5 |
| 10 | +3 | +2 | +1 | +0,5 | 0 | −0,5 | −0,5 |
| 15 | +3,5 | +2,5 | +1,5 | +0,5 | −1,5 | −2 | −2,5 |
| 20 | +4 | +3 | +2 | +0,5 | −1 | −2,5 | −3,5 |
| 25 | +1,5 | +0,5 | 0 | −1 | −2,5 | −3,5 | −5 |
| 30 | −1,5 | −1,5 | −1,5 | −1,5 | −1,5 | −2 | −2,5 |

Ví dụ: đầu 15, trúng 7,5 thì 15 + 10 − 7,5 + 1,5 = ngắm 19. **Trúng 10 với đầu 5–20 gần như không cần bù**, nên ra đề ở đó trước.

## 5. Plus (bộ số cộng)

![Plus](bo-so/plus.svg)

- **Tên** [Nguồn 5, 11, 12]: "bộ số cộng" của Nguồn 5 và hệ Plus của Nguồn 11, 12 là một: băng ngắn trước, đầu + đánh = trúng.
- **Valencia** [Chưa biết]: tìm tiếng Việt, Anh và Tây Ban Nha không thấy bộ số nào mang tên này.
- **Đánh số** [Nguồn 5, hình]: điểm đầu và điểm trúng trên cùng một băng dài, mỗi nút 10, tính từ góc gần băng ngắn sẽ đánh vào.
  Điểm đánh trên băng ngắn: góc xa là 10, ba nút là 30, 50, 90; giữa nút 50 và 90 là 60, 70, 80 cách đều một phần tư nút.
- **Công thức** [Nguồn 5, 11]: điểm đánh = điểm trúng − điểm đầu.
- **Ép phê** [Nguồn 5, 11]: 2 ép. **[Đo]** Trên bàn của game 2 ép (0,30) làm bi về ngắn, phải ngắm thêm 6–16 số; **1 ép (0,15) thì
  công thức đúng sẵn**. Đề xuất dùng 1 ép.
- **Bù** [Đo]: chỉ điểm đầu 20 thì cộng 4, tới 25 là hết.
- Đầu dưới 20 không dùng. Nguồn 11 cũng ghi vùng này phải có bảng bù riêng khi trúng trên 40.
- Nguồn 13 đánh số băng ngắn theo cách khác (từ bàn pool), không dùng.

Ví dụ: đầu 30, trúng 60 thì ngắm 30. Đo được 60,2.

## 6. A-băng Ngắn - Dài - Dài

![A-băng Ngắn - Dài](bo-so/a-bang-ngan-dai.svg)

- **Đường đi** [Nguồn 14]: băng ngắn, băng dài, chạm cadre đứng sát băng dài đó, bật lại băng dài rồi tới bi thứ hai. Bộ số chỉ tính tới **băng
  thứ 2**; băng thứ 3 có được nhờ cadre sát băng. Công cụ chạy không có cadre nên đoạn sau băng 2 chưa đo.
- **Đánh số** [Nguồn 14, 15, hình]: điểm đầu trên băng ngắn 0–4, mỗi nút 1. Điểm đánh trên băng ngắn kia 0–40, mỗi nút 10. Cả
  hai tính từ phía băng dài sẽ chạm. Điểm trúng trên băng dài: 0 ở góc, 1, 2, rồi 2,5, 3, 3,5, 4, 4,5, 5 mỗi nút.
- **Công thức** [Nguồn 14, 15]: điểm đánh = điểm đầu × điểm trúng, **không ép phê**, lực 3 băng. Nguồn 15 có bản thêm ép: (đầu + ép) × trúng; chưa đo.
- **[Đo]** Trên bàn của game bi về gần góc hơn nguồn, tới 0,7 đơn vị. Độ lệch gần như chỉ phụ thuộc điểm trúng, nên chỉ cần **đổi số ghi trên băng
  trúng**, không phải cộng trừ thêm:

| Nút trên băng dài, tính từ góc gần băng ngắn đánh vào | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|
| Số của nguồn | 2 | 2,5 | 3 | 3,5 | 4 | 4,5 |
| **Số dùng trong game** | 1,85 | 2,75 | 3,5 | 4,1 | 4,6 | 5 |

Ví dụ: đầu 3, muốn trúng nút 4 (số mới 3,5) thì ngắm 10,5.

## 7. A-băng Dài - Dài - Dài

![A-băng 3 dài](bo-so/a-bang-3-dai.svg)

- **Cách tính** [Nguồn 16]: đo khoảng cách theo nút từ bi cái tới hai bi kia, khi cả ba nằm gần cùng một băng dài.
  - Không ép phê, cao cơ: ngắm lệch **một phần ba khoảng cách** so với điểm vuông góc.
  - Đánh vuông góc, ép cùng phía hai bi: 3 ép đi 3 nút, 4 ép đi 4 nút.
- **Lực** [Nguồn 16]: nguồn nhắc lực ảnh hưởng nhiều, không ghi số. 5 m/s là [Đo], ở lực đó quy tắc một phần ba đúng gần tuyệt đối.
- **[Đo]** Đánh vuông góc ở 4,5 m/s, trô 0,2 (nên đánh mạnh vừa đủ 4 băng):

| Ép | 0,15 | 0,20 | 0,25 | 0,30 | 0,35 | 0,40 | 0,45 |
|---|---|---|---|---|---|---|---|
| Khoảng cách (nút) | 1,7 | 2,1 | 2,6 | **3,0** | 3,4 | 3,8 | **4,1** |

Trong game là **2 ép đi 3 nút, 3 ép đi 4 nút**. Bài này phải dạy lực: nhẹ đi 20% thì bi chạy xa thêm khoảng nửa nút.

## 8. Cúp bê, cúp gãy

![Cúp bê](bo-so/cup-be.svg)

- **Tên** [Nguồn 17, 18, 19]: cúp bê ("1 băng 2 gãy") đi **Dài - Dài - Ngắn**. Nguồn 18 dùng cả hai tên cho đường này. Cúp gãy ở
  Nguồn 19 là cùng đường đi tiếp tới băng dài (băng 4). Cả hai thường chạm cadre trước.
- **Cúp bê, đánh số** [Nguồn 17, hình]: điểm đầu trên băng dài, mỗi nút 1, từ 0 tới 8. Điểm đánh trên băng dài kia, mỗi nút 10. Điểm trúng trên
  băng ngắn: 5 ở góc phía điểm đầu, mỗi nút 0,5, tới 7.
- **Công thức** [Nguồn 17]: điểm đánh = điểm đầu (chỗ chạm) × điểm trúng, không ép phê.
- **[Đo]** Như A-băng Ngắn - Dài, chỉ cần đổi số ở băng trúng:

| Số của nguồn | 5,25 | 5,5 | 5,75 | 6 | 6,25 | 6,5 | 6,75 |
|---|---|---|---|---|---|---|---|
| **Số dùng trong game** | 5,2 | 5,45 | 5,7 | 5,95 | 6,1 | 6,25 | 6,45 |

Ví dụ: đầu 6, trúng giữa băng ngắn thì 6 × 5,95 = ngắm 35,7. Không dùng đầu 8 vì đó là góc bàn.

- **Ép nghịch** [Chưa biết] trong Nguồn 17 (chỉ ghi là số sẽ khác). **[Đo]** Ép nghịch 0,30: tính như trên rồi **bớt 6 / 5 / 4** khi điểm đầu là 5 / 6 / 7.
- **Cúp gãy Hàn Quốc** [Nguồn 19]: chạm cố định 1/4 bi cadre, **ép phê = cadre + điểm trúng − góc bi cái**. Cadre và điểm trúng trên
  băng dài, mỗi nút 1 tính từ góc bi sẽ về; góc bi cái là 0 ở giữa băng dài kia, 4 ở góc, rồi 5, 6, 8 trên băng ngắn.
- **[Đo]** Cúp gãy chạy với **bi cadre thật**, chạm đúng 1/4, 3 m/s, trô 0,2, cadre cách băng 0,1 m (điểm trúng đo được):

| Cadre, góc | Muốn 1 | 1,5 | 2 | 2,5 |
|---|---|---|---|---|
| 3,5 và 3 | 0,61 | 1,26 | 2,08 | 3,41 |
| 3,5 và 5 | 0,35 | 0,95 | 1,75 | 2,86 |
| 4 và 4 | 0,31 | 1,04 | 1,88 | 2,80 |
| 4 và 5 | 0,28 | 0,97 | 1,93 | 3,03 |
| 4 và 6 | 0,22 | 0,93 | 1,90 | 3,05 |

Công thức đúng quy luật: đổi cadre hay góc mà ép theo công thức thì điểm trúng gần như giữ nguyên. Khớp nhất khi muốn trúng khoảng 2; muốn 1 thì về ngắn
khoảng 0,7 nút. Cadre 3 với góc 6 thì sai đường. **Chưa lập bảng bù**, và chưa đo khi chạm dày, mỏng hơn 1/4.

## Đã duyệt cho Trung cấp

1. Plus dùng 1 ép thay vì 2 ép như nguồn.
2. Bỏ tên "Valencia", chỉ gọi Plus.
3. Bài Trung cấp dạy cúp bê Dài - Dài - Ngắn (không ép, rồi ép nghịch). Cúp gãy Hàn Quốc để sau.

## Bảng chốt Nâng cao

| | A-băng đảo | Bộ 50 tới băng 4 | Lăng 5 băng |
|---|---|---|---|
| Đường đi | Dài - Ngắn, cadre ở góc | Dài - Ngắn - Dài - Ngắn | Dài - Ngắn - Dài - Ngắn - Dài |
| Ngắm vào | tra bảng ở mục 9 | đầu − trúng + sai số + 4 | đầu − trúng + sai số |
| Lực | 3,5 m/s | 4 m/s | 4 m/s, ít nhất 2 m/s |
| Ép phê | 0,45 **nghịch** | 0,30 thuận | 0,30 thuận |
| Trô | 0,2 | 0,2 | 0,2 |
| Vùng dùng | đầu 4–8, trúng 5–17,5 | đầu 40–70, trúng 25–50 | đầu 40–70, trúng 25–50 |
| Công thức nguồn lệch (rms / lớn nhất) | 0,57 / 2,07 nút, 3/54 hỏng | 0,26 / 0,39 nút | 0,07 / 0,21 nút |
| Dùng số của game, điểm kiểm | 0,01 / 0,03 nút | 0,08 / 0,20 nút | 0,05 / 0,14 nút |
| Lực lệch ±20% | 0,08 nút | 0,09 nút, 1/25 hỏng | 0,08 nút |
| Ép lệch ±0,05 | 0,01 nút (chỉ thử ép nhẹ hơn) | 0,17 nút | 0,15 nút |

Kobayashi và Murat Yaris: **[Chưa biết]**, xem mục 12.

## 9. Đảo (ép phê nghịch)

![A-băng đảo](bo-so/dao.svg)

**Tên.** "Đảo" là kéo bi cái vào băng rồi để ép phê làm bi đổi hướng ngược lại, ép gần tối đa [Nguồn 21]. **"Góc lớn", "góc nhỏ" [Chưa
biết]**: không trang nào đọc được định nghĩa hai tên này.

**Một băng: góc nào thì bi quay lại.** [Nguồn 22] trên băng ngắn, 1 ép nghịch khử góc 1 nút, 2 ép khử góc 2 nút, bi bật thẳng ra; 4 ép khử góc 3 nút.
[Đo] ở 3,5 m/s, trô 0,2, góc vào (nút) mà bi bật thẳng ra:

| Ép nghịch | 0,15 | 0,30 | 0,45 |
|---|---|---|---|
| Vào băng ngắn, xiên tính trên cả chiều dài bàn | 1,1 | 2,4 | 3,0 |
| Vào băng dài, xiên tính trên cả chiều rộng bàn | 0,6 | 1,3 | 1,55 |

Vào hẹp hơn số trong bảng thì bi **bật ngược lại**, rộng hơn thì bi vẫn đi tiếp. Ép 0,45 ở băng dài: vào 0,5 nút thì lùi 1,35 nút, vào
1 nút thì lùi 0,7, vào 2 nút thì đi tiếp 0,65, vào 3 nút thì đi tiếp 2,3.

**Hai băng: A-băng đảo** [Nguồn 20]. Bi cái vào băng dài, băng ngắn, chạm cadre ở góc, nhờ ép phê nghịch mà bật ra khỏi góc.

- **Đánh số** [Nguồn 20, hình]: điểm đầu trên băng ngắn phía bi cái, tính từ băng dài không đánh vào: 3 ở góc, 4, 6, 8 ở ba nút (5 và 7 ở nửa nút).
  Điểm đánh trên băng dài, mỗi nút 20 tính từ góc có cadre. Điểm trúng trên băng ngắn kia, mỗi nút 10 tính từ cùng góc đó.
- **Công thức** [Nguồn 20]: điểm đánh = điểm đầu × điểm trúng, 4 ép nghịch. Game không đánh được 4 ép, dùng 3 ép (0,45).
- **[Đo]** Trên bàn của game phép nhân lệch nhiều, nhất là khi trúng 15 trở lên. Cộng bù không gọn hơn nên ghi thẳng **số phải ngắm**:

| Đầu \ Trúng | 5 | 7,5 | 10 | 12,5 | 15 | 17,5 |
|---|---|---|---|---|---|---|
| 4 | 10 | 25 | 37 | 46 | 54 | 61 |
| 4,5 | 12 | 28 | 41 | 50 | 59 | 65 |
| 5 | 15 | 32 | 45 | 55 | 63 | 70 |
| 5,5 | 18 | 36 | 50 | 60 | 68 | 75 |
| 6 | 22 | 41 | 55 | 65 | 74 | 80 |
| 6,5 | 26 | 47 | 61 | 72 | 80 | 87 |
| 7 | 32 | 53 | 68 | 79 | 87 | 93 |
| 7,5 | 38 | 61 | 76 | 86 | 94 | 101 |
| 8 | 46 | 70 | 85 | 95 | 102 | 107 |

Nếu muốn dạy bằng phép nhân thì chỉ ra đề ở **trúng 10, đầu 4–6,5**: đầu × 10, rồi bớt 4 (đúng trong khoảng 1 số).

- **Chưa đo đoạn chạm cadre.** Không có cadre, bi chỉ tự bật về băng dài khi trúng gần góc (khoảng 5–9); xa hơn thì chạy ngược về đầu bàn bên kia.
- Maestro có thêm ba bộ đảo [Nguồn 22, 23, 24], nhưng thang số nằm trong hình, video nên chưa khai được. Nguồn 23 đi Dài - Dài - Ngắn:
  đánh = đầu + trúng − mức bù.

## 10. Bộ 50 tới băng 4, và Lăng 5 băng

![Bộ 50 tới băng 4](bo-so/bo-50-bang-4.svg)
![Lăng 5 băng](bo-so/lang-5-bang.svg)

- **Đánh số** [Nguồn 1, hình]: điểm đầu, điểm đánh như Bộ 50. Băng 4 (băng ngắn phía bi cái): 20 ở góc trên, 50 ở giữa băng, 90 ở nút cách góc dưới
  một nút. Băng 5 (băng dài đánh đầu tiên): 30, 50, 90 ở nút 1, 2, 3 tính từ góc phía bi cái. Số 20 ở góc băng 5 là [Đo], kéo dài từ thang đó.
- **Công thức** [Nguồn 1, 3]: điểm đánh = điểm đầu − điểm trúng + **sai số theo điểm đầu**:

| Điểm đầu | 40 | 45 | 50 | 60 | 70 |
|---|---|---|---|---|---|
| Sai số | −2 | −1 | 0 | +3 | +5 |

- **Ép phê**: nguồn ghi 3 ép cho băng 4, 4 ép cho băng 5. **[Đo]** Trên bàn của game 2 ép (0,30) đúng nhất: ở băng 5, ép 0,30 lệch 0,07 nút, ép 0,45 lệch 0,30 nút.
- **Băng 4** [Đo]: cộng thêm **4** cho mọi cú. Đầu 65, trúng 25 thì hỏng vì bi vào sát góc; nên ra đề ở trúng 30–45.
- **Băng 5** [Đo]: dùng thẳng công thức, không cộng gì.
- Ví dụ: đầu 60, trúng 35. Lăng: 60 − 35 + 3 = ngắm 28. Tính tới băng 4: ngắm 32.
- **Hiệu 25** [Nguồn 25]: cứ đầu − đánh = 25 thì bi sau băng 3 đi cùng một đường. **[Đo]** Đúng ở băng 3 (về 28–30 dù đầu 35 hay 70, ép 0,45);
  ở băng 5 thì trôi dần từ 27 tới 34.

**Kiểm bi đủ lực đi 5 băng** [Đo], ép 0,30, trô 0,2, bi không chạm cadre:

| Lực | Kết quả |
|---|---|
| 1,5 m/s | không tới băng 5 |
| 1,6–1,8 m/s | vừa chạm băng 5, tùy đường |
| **2 m/s** | mọi đường trong bảng đều tới băng 5 |
| 2,5–4,5 m/s | số ở băng 5 ổn định, lệch dưới 0,12 nút |
| từ 5 m/s | bắt đầu có cú sai đường |

Cú thật chạm cadre trước nên mất lực; chưa đo mất bao nhiêu. Bài học nên đặt 4 m/s để còn dư.

## 11. Băng non, băng già: bù theo lực

**[Chưa biết]** trong tài liệu: không trang nào đọc được có số. Toàn bộ mục này là **[Đo]**, hiểu "non/già" là đánh nhẹ hay mạnh hơn lực chuẩn của bộ.

**Không cần bù** từ 2,5 tới 4 m/s (lệch không quá 0,14 nút): Bộ 50, chia đôi, 0 - 3 - 6, Tuzul, Plus, Bộ 50 tới băng 4, Lăng. Trên 5 m/s thì bắt đầu hỏng
vài cú.

**Phải bù**, cộng vào điểm đánh (10 số = 1 nút, riêng đảo 20 số = 1 nút):

| | 2,5 m/s | 3 | 3,5 | 4 | 4,5 | Không bù ở 4,5 | Có bù |
|---|---|---|---|---|---|---|---|
| A-băng Ngắn - Dài - Dài | +0,25 | +0,25 | 0 | 0 | −0,25 | 0,29 nút | 0,20 |
| Cúp bê | 0 | −0,5 | −0,75 | −1,25 | −1,75 | 0,80 nút | 0,13 |
| Cúp bê ép nghịch | 0 | −0,25 | −0,5 | −1 | −1,5 | 0,69 nút | 0,07 |
| A-băng đảo | +3 | +2 | 0 | −2 | −5 | 0,14 nút | 0,02 |

A-băng 3 dài thì đổi **phần** khoảng cách phải ngắm lệch:

| Lực | 3,5 m/s | 4 | 4,5 | 5 | 6 |
|---|---|---|---|---|---|
| Ngắm lệch | 0,28 | 0,29 | 0,31 | **0,33** | 0,37 khoảng cách |

Quy luật chung để dạy: **đánh mạnh thì ngắm gần góc hơn, đánh nhẹ thì ngắm xa góc hơn**; A-băng 3 dài thì mạnh phải ngắm lệch nhiều hơn.

## 12. Kobayashi và Murat Yaris

**[Chưa biết].** Tìm tiếng Việt, Anh, Nhật không thấy bộ số nào mang hai tên này. Kobayashi chỉ ra tiểu sử cơ thủ; "Murat Yaris" không có kết quả nào. Không có công
thức nên không đo và không đặt tên theo.

## Đã duyệt cho Nâng cao

1. Đảo góc nhỏ là bi bật ngược lại (vào băng dài xiên dưới 1,5 nút, ép 0,45). Đảo góc lớn là bi còn đi tiếp, dùng bảng A-băng đảo ở mục 9.
   Cách chia này là của game, không có nguồn.
2. Bỏ hai bài Kobayashi và Murat Yaris, thay bằng "Bộ 50 tới băng 4" và "bù theo lực".
3. Lăng dùng 2 ép (0,30) thay vì 4 ép như nguồn.

## Nguồn

Đọc ngày 02/01/2027. Lời và hình trong tài liệu này tự viết, tự vẽ.

1. Bộ 50: https://vncarom.com/bo-nut-so-50-bida-3-bang
2. 3 băng con, chia đôi: https://vncarom.com/bo-nut-so-chuyen-tri-ba-bang-con
3. Bộ 50, sai số băng 4: https://caromzone.com/vi/bo-so-50-bida-3c-cong-thuc-tinh-ky-thuat-va-vi-du-minh-hoa/ (chưa xem hình)
4. 0 - 3 - 6: https://vncarom.com/bo-nut-so-0-3-6-ngan-dai-ngan-khong-ep-phe
5. Bộ cộng: https://vncarom.com/bo-so-cong-bida-3-bang
6. Bola Hàn Quốc: https://vncarom.com/huong-dan-danh-ba-bang-con-bang-bo-nut-so-bola-han-quoc
7. Bola 12, 3 băng con: https://vncarom.com/bo-nut-so-bola-p2-nhom-hinh-3-bang-con-d-n-d
8. Bola 12, 3 băng cha: https://vncarom.com/bo-nut-so-bola-p1-gioi-thieu-co-ban-va-ap-dung-the-bi-3-bang-cha-n-d-n (mới đọc tên và đoạn tóm tắt)
9. Tuzul Ngắn - Dài - Ngắn: https://caromzone.com/vi/nut-so-tuzul-ngan-dai-ngan-trong-3c-cong-thuc-va-vi-du-minh-hoa/
10. Tuzul băng 4, các bộ 0 ép phê: https://vncarom.com/cac-bo-nut-so-0-ep-phe-thuong-dung
11. Plus: https://maestrodelbillar.com/en/2026/07/the-bible-of-the-plus-system/
12. Plus, cộng điểm đầu và điểm đánh: http://carambolbillard-grundlagen.de/plus-001.htm
13. Plus Two: https://3ball.app/es/blog/plus-2-system-explained
14. A-băng Ngắn - Dài - Dài: https://vncarom.com/bo-nut-so-a-bang-ngan-dai-dai
15. A-băng Ngắn - 2 Dài, có ép phê: https://vncarom.com/bo-sung-bo-nut-so-a-bang-ngan-2-dai
16. A-băng 3 dài: https://vncarom.com/3-bo-nut-so-a-bang-dai-dai-dai-a-3-dai
17. Cúp bê: https://vncarom.com/bo-nut-so-cup-be-1-bang-2-gay
18. Cúp Dài - Ngắn - Dài, mở rộng cúp bê/cúp gãy: https://vncarom.com/bo-nut-so-cup-dai-ngan-dai
19. Cúp gãy Hàn Quốc: https://vncarom.com/bo-nut-so-cup-gay-han-quoc-sieu-de-nho
20. A-băng đảo: https://vncarom.com/bo-nut-so-a-bang-dao-cho-the-bi-goc-dau
21. Cú đảo: https://yeuthethaovn.blogspot.com/2011/11/ao-nhoi-trong-bida-3-bang.html (chưa xem hình)
22. Ép nghịch trên một băng: https://maestrodelbillar.com/en/2022/02/the-secret-of-reverse-spin-in-three-cushion-billiards/ (chưa xem hình)
23. Ép nghịch Dài - Dài - Ngắn: https://maestrodelbillar.com/en/2020/07/reverse-spin-systems-for-three-cushion-billiards/ (chưa xem hình)
24. Chia đôi với ép nghịch tối đa: https://maestrodelbillar.com/en/2022/02/the-halves-system-with-reverse-spin/ (mức bù chỉ có trong video, chưa xem)
25. Năm băng, hiệu 25: https://maestrodelbillar.com/en/2023/07/how-to-play-five-cushion-shots-with-pattern-25/ (chưa xem hình)
26. Năm băng theo lực: https://maestrodelbillar.com/en/2023/08/five-cushion-shots-speed-stroke-and-aiming-system/ (đánh mạnh thì giảm điểm ngắm; không ghi số lực)

Không đọc được: billiards.colostate.edu (bài Plus của Dr. Dave, trang từ chối truy cập tự động). Nguồn 11, 12, 13 đọc phần chữ, chưa xem hình.

## Chạy lại

```
dotnet run -c Release --project tools/NumberSystems
dotnet run -c Release --project tools/NumberSystems -- ve docs/bo-so
dotnet test tests/Core.Tests --filter NumberSystemTests
```

Thêm bộ mới: khai trong `tools/NumberSystems/Catalog.cs`, thêm vào `NumberCatalog.All` và đường mẫu trong `NumberSystemTests`.
