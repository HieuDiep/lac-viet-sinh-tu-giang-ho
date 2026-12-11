# TASKS

Chủ sở hữu: director. Trạng thái: `TODO`, `IN_PROGRESS`, `IN_TEST`, `IN_REVIEW`, `NEEDS_FIX`, `BLOCKED`, `DONE` (chỉ khi có bằng chứng).
Cột Vòng sửa: số vòng FIX đã dùng / tối đa 5.

## Milestone 0 — Studio
| ID | Nhiệm vụ | Owner | Trạng thái | Vòng sửa | Bằng chứng / Ghi chú |
|---|---|---|---|---|---|
| T-000 | Tạo 12 subagent, CLAUDE.md, AGENTS.md, README, Docs/* | director | IN_REVIEW | 0/5 | PR đầu tiên; kiểm tra frontmatter 12 agent bằng script |

## Milestone 1 — Nền tảng điều khiển
| ID | Nhiệm vụ | Owner | Trạng thái | Vòng sửa | Tiêu chí chấp nhận |
|---|---|---|---|---|---|
| T-001 | Kiểm tra môi trường máy dev: OS, Unity Hub/Editor (dự án cũ dùng 6000.1.8f1), module Android/Web, Git, Git LFS, chạy Unity batchmode | director | TODO | 0/5 | Bảng kết quả trong `PROGRESS.md` với lệnh và output thật |
| T-002 | Tạo dự án Unity URP trong repo, cài Input System, Cinemachine, Test Framework, AI Navigation | architect | DONE | 0/5 | Mở dự án không lỗi; `Packages/manifest.json` commit; compile sạch. Unity 6000.3.30f1 URP 17.3.0 (template Universal 3D), Input System 1.20.1, Test Framework 1.6.0, AI Navigation 2.0.17; không dùng Cinemachine (ADR-009); compile 0 lỗi |
| T-003 | Cấu trúc `Assets/_Project`, asmdef, interface `IInputSource`, `ICharacterMotor` | architect | DONE | 0/5 | Compile sạch, EditMode test rỗng chạy được. Bằng chứng 2026-12-11: `Logs/editmode.xml` 22/22, `Logs/playmode.xml` 16/16 (Unity 6000.3.30f1) |
| T-004 | Scene `M1_Movement` với sàn, dốc 30°/50°, bậc 0.3 m, tường, khe hẹp, bục (dựng bằng `M1SceneBuilder`) | gameplay | DONE | 0/5 | Scene mở không lỗi Console. `M1SceneBuilder` dựng scene không lỗi; `M1SceneSmokeTests` qua; bản Web hiển thị đúng |
| T-005 | `CharacterMotor` + `PlayerController`: đi, chạy, nhảy (coyote, buffer), né (i-frame, cooldown), `MovementConfig` | gameplay | IN_REVIEW | 1/5 | PlayMode test: di chuyển, nhảy đạt độ cao cấu hình ±5%, né đúng khoảng, không xuyên tường khi lao thẳng 100 lần. Bằng chứng 2026-12-11: `Logs/editmode.xml` 22/22, `Logs/playmode.xml` 16/16 (Unity 6000.3.30f1); chờ reviewer |
| T-006 | Camera người thứ ba 360° (tự viết, ADR-009), chống xuyên tường, độ nhạy cấu hình | gameplay | IN_REVIEW | 0/5 | Test camera không nằm trong collider sau 100 lần xoay sát tường. Bằng chứng 2026-12-11: `Logs/editmode.xml` 22/22, `Logs/playmode.xml` 16/16 (Unity 6000.3.30f1); chờ reviewer |
| T-007 | Input Actions: bàn phím/chuột + gamepad | gameplay | IN_TEST | 0/5 | Thủ công + test input giả lập. Code compile và chạy trên Web; chờ chủ dự án chơi thử bằng bàn phím/chuột |
| T-008 | Điều khiển cảm ứng: joystick trái, vùng xoay camera, nút Nhảy/Né, safe area | mobile-ui | IN_TEST | 1/5 | Device Simulator 16:9 & 19.5:9; máy Android thật. Joystick và nút hiện đúng trên Web, nhãn có dấu (BUG-003 đã sửa); chưa thử trên máy Android thật |
| T-009 | Nhân vật humanoid + Animator (Idle/Walk/Jog/Sprint/Jump/Fall/Land/Roll), dựng cảnh làng Việt quanh sân test M1 | character | IN_REVIEW | 3/5 | EditMode 35/35, PlayMode 19/19 (TC-M1-ANIM-01..03); ảnh `Docs/Evidence/T-009/`; build Web chạy trên Chrome. Nhánh `feature/T-009-character-visuals` |
| T-010 | Build Android thử nghiệm M1 | optimization | IN_TEST | 0/5 | APK cài được, chạy được; ghi thiết bị; FPS chỉ ghi nếu đo. 2026-12-11: APK build thành công 33,5 MB (ARM64, IL2CPP); chưa cài lên máy thật |
| T-012 | Thử build Web (WebGL2) scene M1: đo kích thước tải, thời gian tải, FPS trên Chrome desktop và Chrome Android | optimization | IN_PROGRESS | 1/5 | Số liệu đo thật ghi vào PROGRESS; làm cơ sở chốt ADR-008. Build Web chạy được: 16,3 MB, build 303 s (máy 2 nhân); FPS chưa đo |
| T-011 | QA tổng M1 + review | qa, reviewer | TODO | 0/5 | Báo cáo PASS/FAIL đầy đủ |

> Ghi chú 2026-12-11 (nhánh `feature/T-005-m1-movement`): đã biên dịch và chạy test thật trên máy dev bằng Unity 6000.3.30f1. Xem PROGRESS phiên "Biên dịch, test và build Web M1". T-005/T-006 chờ reviewer nên chưa DONE.

## Mỹ thuật (song song M1–M3)
| ID | Nhiệm vụ | Owner | Trạng thái | Vòng sửa | Tiêu chí chấp nhận / Bằng chứng |
|---|---|---|---|---|---|
| T-040 | Chốt hướng mỹ thuật, tìm và tải asset CC0, tự dựng asset Việt, shader toon/nước/trời, hậu kỳ mobile, scene trưng bày | world + character | IN_REVIEW | 0/5 | `python Tools/artgen/test_artgen.py` ALL PASS (15 props); ảnh `Docs/Evidence/T-040/`. Chưa biên dịch Unity → T-041 |
| T-041 | Mở dự án trên máy có Unity: chạy `LacViet/Art/1→4`, biên dịch 3 shader, chạy EditMode `LacViet.Art.Tests.Editor`, chụp ArtShowcase trong Game view | qa | IN_PROGRESS | 1/5 | Đã chạy `ArtSetup.RunAllFromCommandLine`, 3 shader biên dịch, 13 test art EditMode PASS (sau khi bỏ `enableGPUInstancing`, BUG-004). Còn thiếu ảnh ArtShowcase |
| T-042 | Trang phục Việt cho thân Quaternius: võ sĩ áo giao lĩnh + khăn đóng, nữ hiệp áo tứ thân + yếm + khăn mỏ quạ, búi tóc (nhánh `feature/T-042-vietnamese-costumes`) | character | IN_PROGRESS | 0/5 | Prefab `Assets/_Project/Prefabs/Characters/VN_Male_VoSi.prefab`, `VN_Female_NuHiep.prefab`; trang phục ≤ 15k tam giác, 1 material palette; EditMode `CostumeTests` PASS; ảnh `Docs/Evidence/T-042/`. Còn sau: nón lá đội đầu, giáp vảy |
| T-043 | LOD cho tre (LOD1 ~3k tam giác, billboard xa) và núi đá vôi (LOD1) | world | TODO | 0/5 | Draw call/tam giác ArtShowcase giảm, đo bằng Frame Debugger |
| T-044 | Animator nhân vật dùng clip UAL (Idle/Walk/Jog/Sprint/Jump/Roll) nối với CharacterMotor M1 | character | IN_REVIEW | 1/5 | Làm chung với T-009: `PlayerAnimatorBridge`, `Animations/Player.controller`, test TC-M1-ANIM-01..03 PASS |
