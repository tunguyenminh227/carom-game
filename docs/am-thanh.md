# Âm thanh: nguồn và giấy phép

| File | Nguồn | Giấy phép |
|---|---|---|
| `Assets/App/Resources/Audio/hall_ambience_01.wav`, `hall_jazz_table_01.wav` | Nhóm tự tổng hợp bằng `tools/sfx/ambience.py` (task 44), không dùng mẫu thu âm nào | Của nhóm, dùng thương mại và để trong repo công khai được |
| `Assets/App/Audio/SFX/praise_*_01.wav` | Nhóm tự tổng hợp bằng Web Audio, `tools/sfx/praise-sfx.html` (task 60) | Như trên |

Thêm âm thanh từ nơi khác thì chỉ lấy CC0 hoặc giấy phép cho dùng thương mại và phân phối lại,
ghi thêm một dòng vào bảng này (tên file, đường dẫn trang gốc, tác giả, giấy phép). Không dùng asset
mua từ Asset Store vì repo công khai.

## Nhạc nền quán (task 44)

Jazz cổ như phát từ loa trong quán, mono, lặp liền: mọi thứ được tính trên một vòng tròn đúng
bằng độ dài file (tiếng vang là tích chập vòng, nốt tràn cuối thì cộng về đầu), nên không có chỗ
nối. Cùng vòng hợp âm 16 ô nhịp ii-V cung Si giáng (vòng thông dụng, không chép bài nào), mỗi
file đúng hai lượt. Làm cũ bằng dải tần hẹp 110–4200 Hz, méo nhẹ, tiếng rè lách tách của đĩa
than, cao độ chao nhẹ (wow).

| File | Phát ở | Nhạc |
|---|---|---|
| `hall_ambience_01.wav` (64 s, 22 050 Hz) | Menu | Swing 120 bpm: bass đi bộ, piano đệm, trống chổi và ride, lượt 2 có vibraphone ứng tác |
| `hall_jazz_table_01.wav` (90 s, 16 000 Hz) | Bàn chơi | 85 bpm cho người chơi tập trung: bass 2 nốt mỗi ô, piano rải hợp âm thưa và ngân dài, chỉ chổi gõ nhẹ phách 2 và 4 (không quét liên tục vì nghe thành tiếng xè), không vibraphone, không ride |

Màn Loading giữ bản đang phát; vào scene mới thì bản cũ nhỏ dần, bản mới to dần trong 2 giây.
Bản đầu có thêm tiếng quán (rì rầm, tiếng bi bàn khác, ly chén); người dùng chọn chỉ giữ nhạc.

File để ở khoảng −24 dBFS RMS. `HallAmbience` tự tạo khi game chạy, sống qua mọi scene, phát với
âm lượng = thanh **Nhạc nền** (`Sound.MusicVolume`, mặc định 40%) × 0,5, nên luôn nhỏ hơn tiếng bi.
Kéo thanh về 0% là dừng hẳn. Thanh **Tiếng bi** (`Sound.BallVolume`) không ảnh hưởng nhạc và
ngược lại.

Import: Vorbis quality 0.4, Compressed In Memory, Load In Background, Force To Mono, không
Normalize (để giữ mức đã chọn).

Tạo lại sau khi sửa công thức (cần `numpy`; hạt giống cố định nên ra đúng file cũ):

```
python -I tools/sfx/ambience.py
```

Script ghi đè hai file trong `Assets/App/Resources/Audio/`, giữ nguyên file `.meta`.
