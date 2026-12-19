# Âm thanh chữ khen (task 60)

`Assets/App/Audio/SFX/praise_*_01.wav` do nhóm tự tổng hợp bằng Web Audio, không lấy từ thư viện
ngoài nên không vướng giấy phép. Công thức giống hệt artboard "Bộ chữ khen" trên canvas UI prototype
task 48 (trang Task 60), chỉ bỏ tiếng "tách" giả làm tiếng chạm bi và tiếng "tinh" theo hạt sao.

Cả bộ dùng hợp âm Sol trưởng: NICE 2 nốt celesta, GREAT 3 nốt + ly thuỷ tinh, PERFECT thêm nốt cao
và đàn hạc lướt lên, BRILLIANT 4 nốt + nền hợp âm ấm. Nốt đầu bắt đầu ngay đầu file; ShotPraise phát
đúng lúc bi cái chạm bi thứ hai.

Xuất lại sau khi sửa công thức trong `praise-sfx.html`:

```
python -I tools/sfx/save_server.py
```

Mở http://127.0.0.1:8766/praise-sfx.html trong trình duyệt, đợi trang báo xong, file nằm ở
`tools/sfx/out/`. Chép đè vào `Assets/App/Audio/SFX/` (giữ file `.meta`) rồi xoá `out/`.
Trang phải mở qua server này vì nó gửi file WAV về bằng POST `/save`.
