# Danh sách thế bi

30 thế trong `Assets/Puzzles/`. Thế 1–10 từ task 22, thế 11–30 từ task 27.
Mọi thế đều được `tools/PuzzleSolver` xác nhận: `--check Assets/Puzzles` báo 30/30 đạt
với `physicsVersion` 2.

- **Độ khó**: bộ giải đo theo tỷ lệ vẫn ăn khi đánh lệch như người chơi (góc ±0,5°,
  lực ±8 %, điểm chạm ±0,08): 100 % là 1, 0 % là 10. Chưa có thế nào ghi `difficultyOverride`.
- **Kiểu đánh**: theo lời giải đầu (lời giải hiện cho người chơi). "Bi trước" là chạm bi mục
  tiêu đầu tiên rồi mới đi băng; "n băng trước" là đi n băng rồi mới chạm bi đầu tiên.
  Băng dài là Top/Bottom, băng ngắn là Left/Right.
- Mỗi thế cho 3 lượt (`attempts`). Bảng xếp theo `id`; trong game màn Chọn thế xếp từ dễ tới khó
  (`PuzzleSelectBuilder.SortedPuzzleFiles`), nên số thế người chơi thấy khác số trong `id`.

| # | id | Tên | Name | Bi cái | Độ khó | Còn ăn khi lệch | Kiểu đánh |
|---|---|---|---|---|---|---|---|
| 1 | the-001 | Băng gần | Near rail | Trắng | 8.4 | 18 % | 2 băng trước, ép phê trái |
| 2 | the-002 | Đi băng dài | Long rail run | Trắng | 5.7 | 48 % | Bi trước, dài–ngắn–dài, ép phê trái |
| 3 | the-003 | Ba băng trước | Three rails first | Vàng | 8.0 | 22 % | 3 băng trước, trô |
| 4 | the-004 | Thẳng hàng ngang | Across the width | Trắng | 6.8 | 35 % | 2 băng trước, trô |
| 5 | the-005 | Đường chéo dài | Long diagonal | Trắng | 7.2 | 32 % | 1 băng trước, ép phê trái |
| 6 | the-006 | Đỏ giữa tâm | Red in the middle | Vàng | 8.1 | 21 % | Bi trước, 4 băng |
| 7 | the-007 | Góc chạm đầu | First contact | Trắng | 7.8 | 25 % | Bi trước, dài–ngắn–dài, ép phê phải |
| 8 | the-008 | Từ đầu bàn | From the end | Vàng | 5.7 | 48 % | Bi trước, dài–ngắn–dài, ép phê trái |
| 9 | the-009 | Bậc thang | Staircase | Trắng | 7.0 | 34 % | 3 băng trước rồi chạm liền hai bi |
| 10 | the-010 | Ôn tập | Review | Vàng | 7.3 | 30 % | 2 băng trước, ép phê trái |
| 11 | the-011 | Góc chụm | Corner pair | Trắng | 1.8 | 91 % | 1 băng trước, hai bi mục tiêu chụm ở góc |
| 12 | the-012 | Băng mở đường | Opening rail | Trắng | 2.4 | 85 % | 1 băng trước, ép phê trái |
| 13 | the-013 | Dọc mép băng | Along the rail | Trắng | 3.4 | 73 % | 1 băng trước, bi sát băng |
| 14 | the-014 | Một đầu bàn | One end | Vàng | 3.6 | 71 % | 2 băng trước, trô, đánh mạnh |
| 15 | the-015 | Dọc chiều dài | Full length | Vàng | 4.0 | 67 % | 1 băng trước, chạy dọc bàn qua hai băng ngắn |
| 16 | the-016 | Ba băng nhẹ | Soft three | Trắng | 4.2 | 64 % | Bi trước, dài–ngắn–dài, trô, đánh nhẹ |
| 17 | the-017 | Băng trước cả vòng | Cushions first | Trắng | 4.4 | 62 % | 5 băng trước, hai bi chụm ở góc |
| 18 | the-018 | Vòng quanh bàn | Round the table | Vàng | 4.5 | 61 % | Bi trước, vòng bàn 5 băng |
| 19 | the-019 | Sát bi | Close contact | Trắng | 4.8 | 58 % | Bi trước, bi cái sát bi mục tiêu, trô |
| 20 | the-020 | Ba bi chụm | Tight cluster | Trắng | 5.4 | 52 % | Bi trước, ba bi chụm, đánh nhẹ |
| 21 | the-021 | Bốn băng về góc | Four to the corner | Trắng | 5.9 | 46 % | Bi trước, ngắn–dài–dài–ngắn, ép phê trái |
| 22 | the-022 | Bảy băng | Seven rails | Trắng | 6.0 | 44 % | Bi trước, 7 băng, bi sát băng, đánh mạnh |
| 23 | the-023 | Đi ngược | Reverse | Trắng | 6.3 | 41 % | Bi trước, đi ngược ngắn–dài–ngắn, ép phê phải |
| 24 | the-024 | Chụm giữa bàn | Center cluster | Vàng | 6.8 | 36 % | 5 băng trước, ba bi chụm giữa bàn |
| 25 | the-025 | Bi cái sát băng | Cue on the rail | Trắng | 6.9 | 34 % | Bi trước, bi cái sát băng ngắn, ép phê trái |
| 26 | the-026 | Cúp về sau | Draw back | Vàng | 7.6 | 26 % | Bi trước, cúp, bi sát băng, 4 băng |
| 27 | the-027 | Hai băng trước | Two rails first | Trắng | 7.7 | 25 % | 2 băng trước, trô |
| 28 | the-028 | Qua bàn rồi về | There and back | Trắng | 7.9 | 24 % | Bi trước, ngắn–dài–ngắn qua cả bàn, ép phê phải |
| 29 | the-029 | Băng ngắn mở màn | Short rail start | Vàng | 7.9 | 23 % | 2 băng trước (ngắn–dài), cúp |
| 30 | the-030 | Đường dài nhất | The long way | Vàng | 8.0 | 22 % | Bi trước, 7 băng |

## Thêm thế mới

Theo lệnh `/new-puzzle` (`.claude/skills/new-puzzle/SKILL.md`): ghi file nháp chưa có
`solutions`, chạy `dotnet run --project tools/PuzzleSolver -- Assets/Puzzles/<id>.json`, rồi
thêm một dòng vào bảng trên. Màn Chọn thế và `PuzzleLoader` lấy danh sách lúc dựng scene
trong Editor (`PuzzleSelectBuilder`), nên thêm file xong phải dựng lại hai phần đó trong Unity.
