# Carom Game

Game mobile 3D học carom 3 băng: giải thế bi mỗi ngày, bài học, Elo.
Unity (C#, URP), Android trước, iOS sau. Team 2 người. Trả lời bằng tiếng Việt.

## Phân vùng

| Đường dẫn | Phụ trách | Nội dung |
|---|---|---|
| `Assets/Core/` | A | Vật lý, bộ giải, máy đấu, Elo. C# thuần, không dùng `UnityEngine` |
| `tests/Core.Tests/`, `tools/` | A | Test và công cụ .NET cho Core, chạy không cần mở Unity |
| `Assets/App/` | B | Scene, prefab, điều khiển cảm ứng, giao diện, bài học |
| `Assets/Shared/` | Chung | Kiểu dữ liệu A và B trao đổi. C# thuần |
| `Assets/Puzzles/` | Chung | Mỗi thế bi một file JSON, để ít xung đột |
| `Packages/`, `ProjectSettings/` | Chung | Báo người kia trước khi đổi |

Thư mục nào chưa có thì tạo khi bắt đầu viết phần đó.

## Kỹ thuật

- Vật lý bi tự viết trong Core với bước thời gian cố định. Không dùng PhysX hay
  `Rigidbody` cho bi, vì lời giải và thế bi ngày cần kết quả lặp lại được.
- `Core` và `Shared` có asmdef riêng với `noEngineReferences: true`.
- Cả hai máy dùng đúng bản Unity trong `ProjectSettings/ProjectVersion.txt`.
  Không tự nâng cấp.

## Quy tắc team

- Trước khi sửa code: chạy `/sync`.
- Không commit trên `main`. Nhánh là `a/<việc>` hoặc `b/<việc>`, sống tối đa 2 ngày.
- Mỗi nhánh một việc. Không sửa vùng của người kia nếu người dùng chưa đồng ý.
- Đổi `Shared/` phải là PR riêng và được người kia duyệt.
- Cập nhật nhánh bằng `git merge origin/main`, không rebase nhánh đã push.
- Có xung đột: dừng, cho người dùng xem cả hai phía rồi hỏi. Không tự bỏ code của ai.
- Không force-push, không dùng `--no-verify`.
- Trước khi mở PR: chạy `node scripts/check-meta.mjs` và test Core nếu đã có.
- Chỉ commit, push, gộp PR khi người dùng yêu cầu. Cuối buổi, nhắc họ push nhánh
  (chưa xong thì mở draft PR).

## Quy tắc Unity

- Mỗi scene hoặc prefab chỉ một người sửa tại một thời điểm, nhắn nhau trước.
  Tách thành prefab nhỏ thay vì dồn vào một scene.
- File trong `Assets/` luôn commit cùng file `.meta`. Đổi tên, di chuyển trong Unity
  Editor để giữ GUID.
- Không sửa tay GUID hay fileID. Xung đột trong `.unity`, `.prefab`: chọn một bản rồi
  làm lại phần kia trong Editor, không ghép từng dòng.
- Lưu và đóng Unity trước khi đổi nhánh hoặc merge.
- Repo công khai: không commit keystore, khóa dịch vụ, hay asset mua từ Asset Store.

## Quy tắc model 3D

- Bật **Bake Axis Conversion** cho mọi FBX: Blender X, Y, Z thành Unity X, Z, Y.
  FBX xuất từ Blender với forward `-Z`, up `Y`, 1 đơn vị = 1 m, scale 1.
- `Carom_Cue.fbx` xuất kiểu khác nên đầu cơ nằm ở −X, prefab `Cue` đã bù. Không đổi
  trục file này nếu chưa sửa prefab cùng lúc.
- Code chỉ điều khiển gốc prefab, không đụng mesh hay object con `Visual`.
  Prefab `Cue`: gốc ở đầu cơ, cơ chỉ theo +Z, ngắm bằng `forward`.
- Kích thước (mét): vùng chơi 2.84 × 1.42 giữa hai mép băng, mặt vải cao 0.76, bi bán
  kính 0.03075, mép băng cao hơn mặt vải 0.037, cơ dài 1.40.
- Khi bi lăn chạm băng, tâm bi cách mép băng 0.030183, không phải 0.03075.
- Model nằm ở `Assets/App/Art/<Tên>/` với `Models/`, `Materials/`, `Textures/`. Không
  đưa file `.blend` vào `Assets/`. Thay model thì ghi đè file cũ và giữ `.meta`.
- Model mới đặt tên `SM_` (mesh), `COL_` (collider), `MAT_` (vật liệu), `T_` (texture).
- Texture URP: `_BaseColor` bật sRGB, `_Normal` là Normal map, `_MetallicSmoothness`
  tắt sRGB. Giữ ít vật liệu và ít tam giác vì game chạy trên mobile.
- Không dùng logo hay tên hãng thật trên model.
