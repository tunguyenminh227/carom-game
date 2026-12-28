# Carom Game

Game mobile 3D học carom 3 băng: giải thế bi mỗi ngày, bài học, Elo.
Unity (C#, URP), Android trước, iOS sau. Team 2 người. Trả lời bằng tiếng Việt.

## Phân vùng

| Đường dẫn | Phụ trách | Nội dung |
|---|---|---|
| `Assets/Core/` | A | Vật lý, bộ giải, máy đấu, Elo. C# thuần, không dùng `UnityEngine` |
| `tests/Core.Tests/`, `tools/` | A | Test và công cụ .NET cho Core, chạy không cần mở Unity |
| `Assets/App/` | B | Scene, prefab, điều khiển cảm ứng, giao diện, bài học |
| `server/` | B | Server đấu online PVP (việc 59). C# thuần, build riêng như `tools/` |
| `Assets/Shared/` | Chung | Kiểu dữ liệu A và B trao đổi. C# thuần |
| `Assets/Puzzles/` | Chung | Mỗi thế bi một file JSON, để ít xung đột |
| `Packages/`, `ProjectSettings/` | Chung | Báo người kia trước khi đổi |

Thư mục nào chưa có thì tạo khi bắt đầu viết phần đó.

## Kỹ thuật

- Vật lý bi tự viết trong Core, tính theo sự kiện: nhảy thẳng tới lần va chạm kế tiếp,
  không chia bước thời gian. Thiết kế ở `docs/vat-ly-core.md`. Không dùng PhysX hay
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

## Quy tắc dữ liệu chung (`Assets/Shared`)

Chốt ở task 1 theo lựa chọn của A. Muốn đổi mục nào thì hai người thống nhất trước.

**Quy ước**

- C# thuần, không `UnityEngine`. Dùng `Vec3` riêng, App tự đổi sang kiểu Unity khi vẽ.
- Mét, giây, radian, kiểu `double`. Độ và % chỉ để hiển thị.
- Gốc ở giữa bàn, x theo chiều dài, z theo chiều rộng. y là độ cao so với lúc bi nằm
  trên vải; bản đầu y luôn bằng 0. Trong scene, tâm bi cao `0.79075 + y`.
- Góc 0 là +x, tăng về phía +z, trong khoảng [0, 2π). Đổi sang Unity bằng một hàm chung
  trong Shared: yaw (độ) = 90 − góc × 180/π.
- Kích thước bàn, bi, ma sát, độ nảy, lực tối đa, sai số và `physicsVersion` nằm ở
  `TableSpec`, không viết cứng nơi khác. Đổi vật lý thì tăng `physicsVersion`.
- Sai số: 1e-6 m cho vật lý, 0.1 mm cho vị trí hợp lệ. Test so kết quả theo sai số và
  `scored`, không đòi giống từng bit giữa .NET và điện thoại.

**Bi và cú đánh**

- `BallId`: White = 0, Yellow = 1, Red = 2. Không đổi số vì JSON lưu bằng số.
- `BallLayout` có ba trường `white`, `yellow`, `red`. Một hàm chung kiểm tra vị trí hợp lệ khi
  soạn thế bi: hai tâm bi cách nhau ít nhất 2R + 0.1 mm, tâm bi cách mép băng ít nhất
  0.030183. Màn soạn thế tự đẩy bi về chỗ hợp lệ gần nhất.
- `Shot`: `cueBall` (trắng hoặc vàng), `angle`, `speed`, `sideSpin`, `topSpin`,
  `elevation` (bản đầu luôn bằng 0).
- `speed` là vận tốc ban đầu của bi cái (m/s), tối đa 8, không lưu %.
- `sideSpin` (trái −, phải +) và `topSpin` (cúp −, trô +) tính theo bán kính bi, 1 là mép
  bi. Giới hạn hình tròn: side² + top² ≤ 0.5². Giao diện không cho chọn xa hơn.

**Kết quả (`ShotResult`)**

- Đường đi tách riêng từng bi, 60 điểm mỗi giây tính từ lúc chạm cơ. Mỗi điểm có thời
  gian, vị trí, quaternion (x, y, z, w). App nội suy cho màn hình 90/120 Hz.
- Va chạm xếp theo thời gian: thời gian, bi nào, chạm bi hay băng nào, vị trí, độ mạnh.
  `CushionId`: Top (+z), Bottom (−z), Left (−x), Right (+x).
- Chỉ Core tính `scored` và lý do không ăn điểm (enum): không chạm bi nào, không chạm bi
  thứ hai, chạm bi thứ hai khi chưa đủ 3 băng. App không tính lại.
- Vị trí khi dừng lưu riêng bằng `BallLayout`, phải trùng điểm cuối đường đi.
- Xem lại cú đánh: lưu `Shot`, `BallLayout` ban đầu và `physicsVersion` rồi tính lại.

**Thế bi (`Assets/Puzzles/*.json`)**

- `id` dạng chữ, trùng tên file, ví dụ `the-001`. Không dùng lại id đã xóa.
- Trường: `version` (từ 1), `physicsVersion`, `nameVi`, `nameEn`, `hintVi`, `hintEn`,
  `layout`, `cueBall`, `attempts`, `solutions`, `difficulty`, `difficultyOverride`.
- `solutions` là mảng `Shot`, phần tử đầu là đáp án hiện cho người chơi. Mọi lời giải phải
  ra `scored = true`; test chạy lại mỗi khi đổi vật lý.
- `difficulty` do bộ giải đo, `difficultyOverride` do người soạn ghi đè; 0 là chưa có.
- Game đọc bằng `JsonUtility`, công cụ .NET bằng `System.Text.Json` với
  `IncludeFields = true`. Kiểu lưu JSON dùng `[Serializable]`, trường public, tên trường
  camelCase cả trong C# lẫn JSON. Không dùng property, `Dictionary`, nullable hay mảng ở
  gốc file.
- Thế bi ngày lấy từ bảng lịch ngày → id trên server, đổi ngày theo giờ Việt Nam (UTC+7).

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
