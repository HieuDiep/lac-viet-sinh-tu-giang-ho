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
| T-002 | Tạo dự án Unity URP trong repo, cài Input System, Cinemachine, Test Framework, AI Navigation | architect | TODO | 0/5 | Mở dự án không lỗi; `Packages/manifest.json` commit; compile sạch |
| T-003 | Cấu trúc `Assets/_Project`, asmdef, interface `IInputSource`, `ICharacterMotor` | architect | TODO | 0/5 | Compile sạch, EditMode test rỗng chạy được |
| T-004 | Scene `M1_Movement` với sàn, dốc 30°/50°, bậc 0.3 m, tường, khe hẹp, bục | gameplay | TODO | 0/5 | Scene mở không lỗi Console |
| T-005 | `CharacterMotor` + `PlayerController`: đi, chạy, nhảy (coyote, buffer), né (i-frame, cooldown), `MovementConfig` | gameplay | TODO | 0/5 | PlayMode test: di chuyển, nhảy đạt độ cao cấu hình ±5%, né đúng khoảng, không xuyên tường khi lao thẳng 100 lần |
| T-006 | Camera người thứ ba 360° (Cinemachine), chống xuyên tường, độ nhạy cấu hình | gameplay | TODO | 0/5 | Test camera không nằm trong collider sau 100 lần xoay sát tường |
| T-007 | Input Actions: bàn phím/chuột + gamepad | gameplay | TODO | 0/5 | Thủ công + test input giả lập |
| T-008 | Điều khiển cảm ứng: joystick trái, vùng xoay camera, nút Nhảy/Né, safe area | mobile-ui | TODO | 0/5 | Device Simulator 16:9 & 19.5:9; máy Android thật |
| T-009 | Nhân vật placeholder humanoid + Animator (Idle/Walk/Run/Jump/Fall/Dodge) | character | TODO | 0/5 | Không trạng thái kẹt; đăng ký `PLACEHOLDER` |
| T-010 | Build Android thử nghiệm M1 | optimization | TODO | 0/5 | APK cài được, chạy được; ghi thiết bị; FPS chỉ ghi nếu đo |
| T-012 | Thử build Web (WebGL2) scene M1: đo kích thước tải, thời gian tải, FPS trên Chrome desktop và Chrome Android | optimization | TODO | 0/5 | Số liệu đo thật ghi vào PROGRESS; làm cơ sở chốt ADR-008 |
| T-011 | QA tổng M1 + review | qa, reviewer | TODO | 0/5 | Báo cáo PASS/FAIL đầy đủ |

## Mỹ thuật (song song M1–M3)
| ID | Nhiệm vụ | Owner | Trạng thái | Vòng sửa | Tiêu chí chấp nhận / Bằng chứng |
|---|---|---|---|---|---|
| T-040 | Chốt hướng mỹ thuật, tìm và tải asset CC0, tự dựng asset Việt, shader toon/nước/trời, hậu kỳ mobile, scene trưng bày | world + character | IN_REVIEW | 0/5 | `python Tools/artgen/test_artgen.py` ALL PASS (15 props); ảnh `Docs/Evidence/T-040/`. Chưa biên dịch Unity → T-041 |
| T-041 | Mở dự án trên máy có Unity: chạy `LacViet/Art/1→4`, biên dịch 3 shader, chạy EditMode `LacViet.Art.Tests.Editor`, chụp ArtShowcase trong Game view | qa | TODO | 0/5 | Console 0 lỗi; 12 test PASS; ảnh chụp Game view |
| T-042 | Trang phục Việt cho thân Quaternius: áo giao lĩnh, áo tứ thân, khăn vấn, nón lá đội đầu, giáp vảy | character | TODO | 0/5 | ≤ 15k tam giác/nhân vật; đúng ART_STYLE mục 4 |
| T-043 | LOD cho tre (LOD1 ~3k tam giác, billboard xa) và núi đá vôi (LOD1) | world | TODO | 0/5 | Draw call/tam giác ArtShowcase giảm, đo bằng Frame Debugger |
| T-044 | Animator nhân vật dùng clip UAL (Idle/Walk/Jog/Sprint/Jump/Roll) nối với CharacterMotor M1 | character | TODO | 0/5 | Không trạng thái kẹt; phối hợp T-009 |
