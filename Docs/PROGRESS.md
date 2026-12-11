# PROGRESS

Chủ sở hữu: director. Ghi theo phiên, mới nhất ở trên. Chỉ ghi điều đã kiểm chứng; điều chưa kiểm chứng ghi rõ "chưa kiểm tra".

## Phiên 2026-12-11 (đêm) — Nhân vật người chơi M1 mặc trang phục Việt, nhánh `feature/T-009-costume-player`

### Đã làm
- Nhánh tách từ `origin/feature/T-042-vietnamese-costumes` (đã chứa T-009).
- `M1SceneBuilder.CharacterModelPath` đổi sang `Prefabs/Characters/VN_Male_VoSi.prefab`. Cùng bộ xương nên Animator, `PlayerAnimatorBridge` và kiếm đeo lưng (`spine_03`) giữ nguyên. Nhân vật đo 1,94 m, scale 0,930 về chiều cao 1,8 m của controller.
- Code art/shader của T-042 biên dịch sạch, không cần sửa.
- Máy chủ Web phục vụ bản sao `Builds/Web_live` (không bị build mới ghi đè), chạy tách khỏi phiên làm việc nên không tắt khi phiên kết thúc.

### Kết quả kiểm thử (đo thật)
| Bộ test | Kết quả | Bằng chứng |
|---|---|---|
| EditMode | 41/41 qua (35 cũ + 6 test trang phục T-042) | `Docs/Evidence/T-009/2026-12-11_costume_editmode.xml` |
| PlayMode | 19/19 qua (gồm TC-M1-ANIM-01..03 với nhân vật mới) | `Docs/Evidence/T-009/2026-12-11_costume_playmode.xml` |
| Build Web | Thành công, 20,5 MB, 1053 s | `Logs/build_web.log` (không commit) |
| Chơi bản Web trên Chrome | Chạy, nhảy, quay mặt; áo giao lĩnh xanh, thắt lưng đỏ, khăn/búi tóc hiển thị đúng; Console không lỗi | `Docs/Evidence/T-009/30_web_costume_running.jpg`, `31_web_costume_jump_village.jpg`, `32_web_costume_closeup.png` |

### Chưa làm
- Nhân vật nữ `VN_Female_NuHiep` chưa dùng trong scene (dành cho bot/skin).
- FPS chưa đo trên thiết bị thật; chưa build lại APK.

## Phiên 2026-12-11 (tối) — T-042 trang phục Việt, nhánh `feature/T-042-vietnamese-costumes`

### Đã làm
- Công cụ `LacViet/Characters/Build Vietnamese Costumes` (`Assets/_Project/Art/Editor/Costumes/`): sinh trang phục skinned trên thân Quaternius từ `CostumeSpec`, gắn tóc búi `Hair_Buns`, lưu prefab `Assets/_Project/Prefabs/Characters/VN_Male_VoSi.prefab` (áo giao lĩnh chàm, khăn đóng) và `VN_Female_NuHiep.prefab` (áo tứ thân, yếm đỏ, khăn mỏ quạ). Một mesh + một material palette cho cả bộ trang phục.
- Thêm 8 màu vải vào palette (hàng 5). Xóa `__pycache__` lỡ commit ở T-040.

### Kết quả kiểm thử (đo thật trên máy dev, Unity 6000.3.30f1)
- `CostumeBuilder.BuildFromCommandLine` exit 0, không lỗi biên dịch.
- EditMode `LacViet.Art.Tests`: 19/19 PASS (`Docs/Evidence/T-042/editmode_art.xml`).
- Ảnh Unity: `Docs/Evidence/T-042/unity_costumes_front.png`, `_back.png`, `_close.png`. 2 vòng sửa (lấy mẫu animation idle khi chụp ảnh).

### Chưa làm / hạn chế
- Prefab chưa thay nhân vật trong scene M1/M2 (việc của nhánh T-009/M2). Chưa build Android/Web với trang phục, chưa đo FPS.
- Lỗi thẩm mỹ nhỏ: mép yếm hơi răng cưa, khăn nữ hơi thấp, vài tam giác lẻ ở cổ tay. Chưa có nón lá đội đầu và giáp vảy.

## Phiên 2026-12-11 (khuya) — T-009/T-044 nhân vật có hoạt ảnh và cảnh làng Việt, nhánh `feature/T-009-character-visuals`

Lý do: chủ dự án xem ảnh bản M1 (capsule xanh, khối trơn) và nhận xét "đây mà là game à".

### Đã làm
- Ghép nhánh art (`claude/project-thread-yk0g8s`) vào nhánh mới tách từ `feature/T-005-m1-movement`. Sửa lỗi biên dịch code art (BUG-004), chạy `ArtSetup` dựng vật liệu, hậu kỳ và scene ArtShowcase.
- `PlayerAnimatorBridge` + `CharacterAnimationConfig` (ScriptableObject): đọc vận tốc, trạng thái chạm đất, sự kiện Nhảy/Né từ `CharacterMotor` và đẩy vào Animator.
- `PlayerAnimatorBuilder` sinh `Animations/Player.controller`: blend tree đứng/đi/chạy/chạy nhanh theo tốc độ thật trong `MovementConfig`, nhảy bắt đầu/rơi/tiếp đất, lộn né co giãn theo thời gian né.
- `M1SceneBuilder`: thay capsule bằng nhân vật Quaternius cao 1,8 m (xoay đúng hướng chạy), kiếm đeo sau lưng, vật liệu StylizedLit, trời gradient, sương xa, hậu kỳ mobile.
- `M1SceneDressing`: đảo giữa vịnh, nước, 11 núi đá vôi, rặng tre bao quanh, nhà ba gian, đình, cổng làng, giếng, chum, trống đồng, cỏ hoa bụi đá. Nhà, đá, bụi, khóm tre trong sân có collider. `M1WallDressing`: tường đá ong có bệ đá, mái ngói (collider tường giữ nguyên).
- Khu test dốc/bậc/hầm ở giữa giữ nguyên để các test di chuyển không đổi.
- Sửa BUG-005 sau khi xem ảnh render (kiếm 5 m, nhân vật chạy lùi, núi đá lơ lửng, tường trơn).

### Kết quả kiểm thử (đo thật)
| Bộ test | Kết quả | Bằng chứng |
|---|---|---|
| EditMode | 35/35 qua (22 cũ + 13 test art) | `Logs/editmode.xml` |
| PlayMode | 19/19 qua (16 cũ + 3 test hoạt ảnh TC-M1-ANIM-01..03) | `Logs/playmode.xml` |
| Build Web | Thành công, 20,2 MB, 900 s | `Logs/build_web.log` (không commit) |
| Chạy bản Web trên Chrome | Nhân vật có hoạt ảnh, shader stylized hiển thị đúng, Console không lỗi | `Docs/Evidence/T-009/20_web_chrome_idle.jpg` và các ảnh `2x_web_*` |
| Ảnh render từ camera game | 6 ảnh 1600×900 | `Docs/Evidence/T-009/10_…15_*.png` |

### Chưa làm / hạn chế
- Nhân vật là thân trần, chưa có trang phục Việt (T-042).
- Khu test giữa sân vẫn là khối trơn (đã đổi vật liệu, chưa thay mô hình).
- FPS chưa đo trên thiết bị thật. Chưa build lại APK Android cho T-009.

## Phiên 2026-12-11 (tối) — Biên dịch, test và build Web M1, nhánh `feature/T-005-m1-movement`

### Môi trường (đã kiểm tra thật trên máy dev)
| Hạng mục | Kết quả |
|---|---|
| Unity Editor | 6000.3.30f1 tại `D:\Unity\Editors\6000.3.30f1\Editor\Unity.exe`, có module Android, Web, Windows; license Personal |
| Batchmode | Tạo dự án, compile, chạy test, build đều chạy được qua dòng lệnh |
| Git / LFS / GitHub | Git 2.56.1, Git LFS 3.8.1, GCM 2.9.1; repo private, clone/push qua đăng nhập GCM của chủ dự án |
| Máy | Windows 10, CPU 2 nhân: compile lần đầu và build Web rất chậm |

### Đã làm
- Tạo dự án URP từ template Universal 3D (`com.unity.template.3d-cross-platform-17.0.14`), chép `Packages/`, `ProjectSettings/` và `Assets/Settings/` (URP Mobile/PC) vào gốc repo. Active Input Handling = Input System Package. Đặt product name, company name.
- Bỏ khỏi build settings scene mẫu `SampleScene` và tham chiếu `InputSystem_Actions` của template (repo không chứa các file này; input tạo bằng code).
- Compile lần đầu: **0 lỗi** (116 s).
- Sửa 3 lỗi: BUG-001 (test dốc/cầu thang đo sai thời điểm), BUG-002 (bản Web không vẽ gì do lược shader sai target), BUG-003 (font mất dấu tiếng Việt). Chi tiết trong `BUGS.md`.
- `BuildScripts`: chuyển active build target trước khi build, bỏ qua scene trong build settings không còn file.
- Thêm test `M1SceneSmokeTests` nạp scene thật `M1_Movement`.
- Nhúng font Inter (OFL 1.1) cho nhãn UI.

### Kết quả kiểm thử (đo thật)
| Bộ test | Kết quả | Bằng chứng |
|---|---|---|
| EditMode | 22/22 qua | `Docs/Evidence/2026-12-11_editmode.xml` |
| PlayMode | 16/16 qua (15 test cũ + 1 smoke test) | `Docs/Evidence/2026-12-11_playmode.xml` |
| Build Web (WebGL, gzip) | Thành công, 16,3 MB, 303 s; lần build đầu sau khi tạo dự án mất 2006 s | `Logs/build_web.log` (không commit) |
| Chạy bản Web trên Chrome | Thấy sàn, tường, dốc, thùng, nhân vật capsule xanh, bóng đổ; joystick và nút Nhảy/Né/Chạy có dấu; Console không có lỗi | `Docs/Evidence/2026-12-11_web_before_fix.jpg`, `Docs/Evidence/2026-12-11_web_after_fix.jpg` |
| Điều khiển trên bản Web | Kéo chuột xoay camera được. Phím và joystick do công cụ tự động gửi chỉ làm nhân vật nhích nhẹ vì sự kiện quá ngắn. **Chưa kiểm thử thủ công**, cần chủ dự án chơi thử | — |
| FPS | **Chưa đo** | — |

### Chưa làm / còn mở
- Review code (reviewer) cho T-005, T-006.
- Chơi thử thủ công trên Web (bàn phím/chuột) và trên điện thoại Android.
- Cài APK lên điện thoại Android thật: chưa làm vì không có máy nào cắm vào (`adb devices` trống).

### Build Android (đo thật)
| Hạng mục | Kết quả |
|---|---|
| Kết quả | Thành công, `Builds/Android/LacViet-M1.apk` (không commit, có trong `.gitignore`) |
| Kích thước APK | 33,5 MB (ARM64, IL2CPP, release). BuildReport ghi 690,2 MB vì đó là tổng gồm file trung gian, không phải kích thước APK |
| Thời gian | 2279 s cả phiên Unity (build 1838 s, gồm Gradle 9.3.1) trên máy 2 nhân |
| Công cụ | JDK, SDK (build-tools 36.0.0), NDK đi kèm Unity 6000.3.30f1; không lỗi SDK/NDK |
| Chạy trên thiết bị | **Chưa kiểm tra** |

## Phiên 2026-12-11 — Milestone 1: code điều khiển nhân vật (T-003 → T-008), nhánh `feature/T-005-m1-movement`

### Đã làm (đã viết, **chưa biên dịch, chưa chạy**)
- Input: `IInputSource`, `PlayerInputSource` (bàn phím/chuột, gamepad, cảm ứng gộp chung), joystick nổi, vùng vuốt camera, nút Nhảy/Né/Chạy thật, safe area. Thông số trong `InputConfig`.
- Nhân vật: `CharacterMotor` trên `CharacterController`: đi, chạy nhanh, nhảy có coyote time và jump buffer, né có cooldown và i-frame, chạm trần dừng nhảy. Thông số trong `MovementConfig`.
- Camera: `ThirdPersonCamera` xoay 360°, giới hạn góc dọc, chống xuyên tường. Thông số trong `CameraConfig` (ADR-009).
- Editor: `M1SceneBuilder` dựng scene `M1_Movement` (dốc 30°/50°, bậc 0.3/0.5 m, đường hầm 2.2/1.5 m, khe 1.0/0.6 m, bục 1/2 m, tường mỏng, góc tường thử camera) và UI cảm ứng; `BuildScripts` cho Web, Android, Windows.
- Test: 22 EditMode + 15 PlayMode (xem TEST_PLAN mục "Test tự động đã viết cho M1").
- Ghi ADR-009 (camera tự viết), ADR-010 (bản offline với bot trước, multiplayer sau).

### Kiểm thử
- **Chưa chạy**: máy dev chưa có Unity Editor (đang cài Unity 6000.3 + Android + Web). Chưa có bằng chứng, không task nào DONE.

### Việc tiếp theo
1. Tạo dự án Unity (URP template) tại gốc repo, thêm `com.unity.inputsystem`, `com.unity.test-framework`.
2. Biên dịch, chạy `M1SceneBuilder`, chạy EditMode + PlayMode, sửa lỗi (tối đa 5 vòng/nhiệm vụ).
3. Build Web và Android, ghi kích thước và kết quả thật.

## Phiên 2026-12-10 — Khởi tạo AI Agent Studio (T-000)

### Đã làm
- Tạo 12 subagent trong `.claude/agents/`: director, architect, gameplay, combat, world, character, bot, mobile-ui, network, qa, optimization, reviewer.
- Tạo `CLAUDE.md`, `AGENTS.md`, `README.md`, `.gitignore` (Unity), `.gitattributes` (Git LFS cho asset nhị phân).
- Tạo `Docs/`: GAME_DESIGN, ARCHITECTURE, ROADMAP, TASKS, BUGS, PROGRESS, ART_STYLE, DECISIONS, TEST_PLAN, ASSET_REGISTER.

### Kiểm thử
- Script `Tools/validate_agents.py` (chạy: `python Tools/validate_agents.py`) kiểm tra 12 file agent và 13 tài liệu: mỗi file có frontmatter `name`, `description`, `tools` và đủ các mục Vai trò, Phạm vi, Công cụ, Tiêu chuẩn hoàn thành, Tránh xung đột, Quy trình báo cáo. Kết quả: 12/12 đạt.
- Chưa có code Unity nên chưa có test Unity.

### Môi trường (kiểm tra sơ bộ từ xa, chưa đầy đủ)
| Hạng mục | Kết quả | Cách kiểm tra |
|---|---|---|
| Máy dev | Windows x64 (`win32`), máy desktop của chủ dự án | Thông tin thiết bị qua Claude desktop app |
| Unity Editor | Có ít nhất 2 thư mục dự án Unity trong thư mục người dùng (có `Assets`, `ProjectSettings`) → Unity nhiều khả năng đã cài. **Phiên bản: chưa kiểm tra** | Liệt kê tên thư mục |
| Android SDK | Có thư mục `.android` trong thư mục người dùng. **Android Build Support trong Unity: chưa kiểm tra** | Liệt kê tên thư mục |
| iOS Build Support | **Chưa kiểm tra**; build iOS cần máy Mac + Xcode | — |
| Git / Git LFS trên máy dev | **Chưa kiểm tra** | — |
| GitHub | Repo `HieuDiep/lac-viet-sinh-tu-giang-ho` (Public), clone và push nhánh thành công | git clone/push |
| Unity CLI / batchmode / Unity MCP | **Chưa kiểm tra** | — |
| Play Mode, Console, test | **Chưa kiểm tra** (chưa có dự án Unity trong repo) | — |
→ Kiểm tra đầy đủ là nhiệm vụ T-001.

### Chưa hoàn thành
- Toàn bộ Milestone 1 (T-001 → T-011).

## 2026-12-10 — T-040 Mỹ thuật (nhánh `claude/project-thread-yk0g8s`)
- Chốt hướng mỹ thuật ADR-011 (stylized low-poly "Hạ Long nắng chiều"), viết lại `Docs/ART_STYLE.md`.
- Tải 5 gói CC0 của Quaternius qua trình duyệt trên máy chủ dự án (được chủ dự án đồng ý), lọc còn 134 MB file Unity cần: 2 thân nhân vật humanoid + 8 kiểu tóc, 86 animation (đủ 24 clip gameplay cần, xem `ArtPaths.RequiredClips`), 68 mô hình cây cỏ đá, 24 vũ khí.
- Tự dựng 15 mô hình Việt bằng `Tools/artgen` (tre ×4, núi đá vôi ×4, nhà ba gian, đình, cổng làng, nón lá, chum, giếng, trống đồng) dùng 1 bảng màu.
- Viết 3 shader URP (`StylizedLit`, `StylizedWater`, `GradientSky`), công cụ Editor (import tự động, material, hậu kỳ High/Low, URP mobile, builder scene `ArtShowcase`), 12 EditMode test.
- Bằng chứng: `Docs/Evidence/T-040/artgen_test.log` (ALL PASS 15/15, 0 tam giác suy biến; lần chạy đầu phát hiện tam giác suy biến ở đỉnh nón/mái và đã sửa), ảnh render thử WebGL `Docs/Evidence/T-040/*.png`.
- **Chưa kiểm chứng**: biên dịch shader/C# trong Unity, EditMode test Unity, FPS. Lý do: máy dev chưa cài Unity, môi trường đám mây không có Unity. Việc này là T-041.
