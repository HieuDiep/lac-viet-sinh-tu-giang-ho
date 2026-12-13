# BUGS

Chủ sở hữu: qa (ghi lỗi), director (trạng thái, blocker).
Mức độ: `CRITICAL` (crash, mất tiến trình, không chơi được), `MAJOR` (sai tính năng chính, xuyên tường, camera mất kiểm soát), `MINOR` (hiển thị, tinh chỉnh).
Trạng thái: `OPEN`, `IN_FIX`, `FIXED` (chờ retest), `VERIFIED`, `BLOCKED`, `WONTFIX` (cần chủ dự án duyệt).

## Mẫu
```
### BUG-xxx: <tiêu đề ngắn>
- Nhiệm vụ: T-xxx | Mức độ: | Trạng thái: | Người phát hiện: | Người sửa:
- Môi trường: (Editor/Android/iOS, phiên bản, thiết bị)
- Bước tái hiện:
  1.
- Kết quả thực tế:
- Kết quả mong đợi:
- Bằng chứng: (log, ảnh, đường dẫn test)
- Vòng sửa: 0/5
```

## Lỗi đã sửa (chờ chủ dự án xác nhận)

### BUG-001: Test dốc 30° và cầu thang đo sai thời điểm
- Nhiệm vụ: T-005 | Mức độ: MINOR (lỗi test, không phải lỗi game) | Trạng thái: VERIFIED | Người phát hiện: qa | Người sửa: gameplay
- Môi trường: Unity 6000.3.30f1, PlayMode batchmode, Windows
- Bước tái hiện: chạy `Slope30_IsClimbable_Slope50_IsNot` và `Stairs_0_3m_AreClimbable`.
- Kết quả thực tế: y cuối = 0.04, test FAIL. Nhân vật đi 3.5 m/s trong 3–4 s (10–14 m), vượt quá đầu dốc (z≈9.9) và đỉnh cầu thang (z=4), rơi xuống sàn trước khi test đo.
- Kết quả mong đợi: đo việc leo được lên đỉnh.
- Cách sửa: đo độ cao lớn nhất đạt được trong lúc đi (giống nửa 50° của cùng test). Ngưỡng giữ nguyên (> 3 m, > 1.7 m), không nới lỏng.
- Bằng chứng: `Logs/playmode.xml`, 16/16 qua.
- Vòng sửa: 1/5

### BUG-002: Bản Web không vẽ địa hình và nhân vật (chỉ thấy bầu trời)
- Nhiệm vụ: T-012 | Mức độ: CRITICAL | Trạng thái: VERIFIED | Người phát hiện: qa | Người sửa: optimization
- Môi trường: WebGL, Chrome (Claude browser pane), build 2026-12-11
- Bước tái hiện: build Web bằng `BuildScripts.BuildWebGL` khi build target đang active là Windows, mở trang.
- Kết quả thực tế: chỉ thấy skybox. Console: `GL_INVALID_OPERATION: glDrawElements: Mismatch between texture format and sampler type` cho mọi lệnh vẽ.
- Nguyên nhân: Unity lược shader theo quality level của target đang active (Standalone → chỉ `PC_RPAsset`), nhưng WebGL chạy quality `Mobile` (`Mobile_RPAsset`), nên thiếu biến thể shader bóng đổ phù hợp.
- Cách sửa: `BuildScripts.Build` chuyển active build target trước khi build. Lệnh batchmode truyền `-buildTarget WebGL`/`Android`. Log build mới ghi "2 URP assets included".
- Bằng chứng: ảnh chụp trình duyệt thấy sàn, tường, dốc, nhân vật và bóng đổ; Console không còn lỗi GL.
- Vòng sửa: 1/5

### BUG-003: Nhãn nút mất dấu tiếng Việt ("Nhảy" hiện "Nhy", "Chạy" hiện "Chy")
- Nhiệm vụ: T-008 | Mức độ: MINOR | Trạng thái: VERIFIED | Người phát hiện: qa | Người sửa: mobile-ui
- Nguyên nhân: font dựng sẵn `LegacyRuntime.ttf` thiếu ký tự Latin Extended Additional; WebGL không dùng được font hệ điều hành.
- Cách sửa: nhúng Inter Regular (SIL OFL 1.1, ASSET_REGISTER U-006) và dùng trong `M1SceneBuilder`.
- Bằng chứng: ảnh chụp bản Web hiện "Nhảy", "Né", "Chạy".
- Vòng sửa: 1/5

### BUG-004: Code đồ họa (nhánh art) không biên dịch trên Unity 6.3
- Nhiệm vụ: T-041 | Mức độ: MAJOR | Trạng thái: VERIFIED | Người phát hiện: qa | Người sửa: character
- Kết quả thực tế: `ArtSetup.cs` lỗi CS1061, `Material.enableGPUInstancing` không còn trong Unity 6000.3.
- Cách sửa: bỏ 3 dòng gán `enableGPUInstancing = true` (URP dùng SRP Batcher, không cần). Không đổi gì khác trong code art.
- Bằng chứng: compile 0 lỗi; 13 test art EditMode PASS trong `Logs/editmode.xml` (35/35).
- Vòng sửa: 1/5

### BUG-005: Ảnh xem trước T-009: kiếm dài 5 m, nhân vật chạy lùi, núi đá vôi lơ lửng, tường trơn
- Nhiệm vụ: T-009 | Mức độ: MAJOR (hình ảnh) | Trạng thái: VERIFIED | Người phát hiện: qa (ảnh render) | Người sửa: character + world
- Nguyên nhân: bone tay mang hệ số đơn vị FBX nên kiếm phóng to 5,05 m; mô hình Quaternius quay mặt về -Z còn motor dùng +Z; pivot núi đá không ở đáy; tường là khối trơn màu be.
- Cách sửa: kiếm co về 0,95 m và đeo chéo sau lưng (bone `spine_03`), sẽ rút ra tay ở M2 khi có clip kiếm; xoay mô hình 180°; dìm chân núi đá dưới mặt nước; tường đá ong có bệ đá và mái ngói (chỉ phần hình, collider tường giữ nguyên); hoa nhỏ lại.
- Test thêm: TC-M1-ANIM-01 kiểm tra hướng thân trùng hướng chạy.
- Bằng chứng: `Docs/Evidence/T-009/10_run_arena.png`, `15_overview.png`; PlayMode 19/19.
- Vòng sửa: 2/5

### BUG-T082-01: Collider thuồng luồng sai kích thước
- Phát hiện: 2026-12-12, EditMode `ConfigTests.ProjectConfigAssets_IfPresent_AreValid` báo `Beast_thuong_luong_Movement.asset`: "height must be >= 2 * radius" (height 1.4, radius 0.8).
- Sửa: `BeastPresets.cs` radius 0.8 → 0.65 (vừa thân cao 1.3 m), tạo lại asset. EditMode 136/136 sau khi sửa.
- Vòng sửa: 1/5

### BUG-M5-01: Trận mạng LAN: 2 người xuất hiện cùng chỗ, sau đó đứng hai bên tường không đánh trúng nhau (T-073) — ĐÃ SỬA, chờ test lại
- Phát hiện: test LAN 1 máy chủ + 2 client bot (`Docs/Evidence/T-073`, `run2`).
- Nguyên nhân 1: duyệt kết nối đếm người đã spawn; 2 client vào cùng lúc nhận cùng điểm. Sửa: giữ chỗ điểm xuất hiện vừa cấp (602a207).
- Nguyên nhân 2: điểm xuất hiện (0, 10) nằm sau `ThinWall` (z = 8) của arena M1; bot đi thẳng bị tường chặn, mọi đòn có `los=False` (đúng luật: không đánh xuyên tường). Logic chiến đấu không lỗi. Sửa: điểm xuất hiện trên nền trống, bot test tự né sang ngang khi bị kẹt.
- Vòng sửa: 1/5

## Lỗi đang mở
(Chưa có)

## Blocker
(Chưa có)
