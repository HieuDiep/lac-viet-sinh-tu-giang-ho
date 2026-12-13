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

## Milestone 2 — Chiến đấu và bot (nhánh `feature/T-020-m2-combat-bots`, dựa trên nhánh M1)
| ID | Nhiệm vụ | Owner | Trạng thái | Vòng sửa | Tiêu chí chấp nhận / Ghi chú |
|---|---|---|---|---|---|
| T-020 | Module Core: `IDamageable`, `DamageInfo`, `IActionInputSource`, `IMotorState`, `IAerialMotor` | architect | REVIEW | 5/5 | Compile sạch trong Unity; ADR-011 |
| T-021 | Sát thương + giáp, thể lực, combo (đệm phím, nhịp nối), đòn nặng (giữ nút), đỡ, phản đòn, choáng, hitbox có kiểm tra tầm nhìn (không đánh xuyên tường), soft lock | combat | REVIEW | 5/5 | EditMode logic 45/45 qua (chạy ngoài Unity, xem PROGRESS); PlayMode TC-M2-01→09, 19, 20 chưa chạy |
| T-022 | 6 binh khí (kiếm, đao, thương, côn, song đao, quạt sắt) + tay không, `WeaponConfig`; nhặt (E), đổi (Tab), 2 ô + tay không, rơi vũ khí khi đầy ô/khi chết | combat | REVIEW | 5/5 | TC-M2-10; preset hợp lệ (test) |
| T-023 | Khinh công: nội lực, nhảy đôi, bay lượn (giữ Nhảy), `QingGongConfig`; hook tối thiểu trong `CharacterMotor` | combat (+ gameplay cho hook) | REVIEW | 5/5 | TC-M2-13. Lướt mặt nước/chạy tường để M3 (cần nước, tường bản đồ) |
| T-024 | Bot đối kháng: FSM Wander/SeekWeapon/Chase/Fight/Retreat, phản xạ theo độ khó (Dễ/Thường/Khó), đỡ/né sau thời gian phản xạ, combo, đi vòng, chống đứng yên + chống kẹt, `BotConfig` | bot | REVIEW | 5/5 | EditMode 10/10 qua (ngoài Unity); PlayMode TC-M2-14→18 chưa chạy |
| T-025 | Glue gameplay: `CombatCharacter`, `CombatInputGate` (khóa di chuyển khi đánh/choáng, chậm khi đỡ, thể lực chạy/né), `PlayerActionInput` (PC, gamepad, cảm ứng) | gameplay | REVIEW | 5/5 | TC-M2-11, 12 |
| T-026 | Scene `M2_Combat` (dựng từ code: arena M1 + 3 bot + 7 vũ khí + nút cảm ứng Đánh/Đỡ/Nhặt/Đổi + hồi sinh) | gameplay | IN_TEST | 1/5 | Chạy `M2SceneBuilder`, chơi thử 5 phút, 0 lỗi Console |
| T-027 | Animator chiến đấu (tham số trong ARCHITECTURE §6) thay màu debug `FighterDebugVisual`; bot dùng nhân vật T-009; vũ khí cầm tay | character | REVIEW | 1/5 | `CombatAnimatorBuilder` → `Fighter.controller` (16 state); TC-M2-25→27 qua trong Unity; ảnh `Docs/Evidence/T-027/`; đăng ký U-015, U-016 |
| T-028 | Bot dùng NavMesh khi có bản đồ M3 (hiện lái thẳng + dò vật cản) | bot | TODO | 0/5 | Bot đi từ làng ra bến không kẹt |
| T-029 | Layer `Character`, gán `hurtboxMask`/`obstacleMask` (giảm truy vấn vật lý) | architect | TODO | 0/5 | Profiler: số collider mỗi truy vấn giảm |
| T-030 | QA M2: compile Unity, chạy EditMode + PlayMode, chơi thử TC-M2-21→24, review lại | qa, reviewer | IN_TEST (test tự động xong, còn chơi thử) | 5/5 | `Logs/*.xml` + báo cáo |

> Ghi chú 2026-12-10: toàn bộ code M2 **chưa được Unity biên dịch**. Đã kiểm tra kiểu bằng mono (C# 7.2) với thư viện tham chiếu Unity 2021.3 + stub Input System/UI/Editor: 0 lỗi. Logic thuần đã chạy 55 test ngoài Unity (xem PROGRESS). Không task nào DONE cho tới khi có kết quả Unity Test Runner.

## Milestone 3 — Bản đồ Hạ Long (nhánh `claude/project-thread-q83xgm`)
| ID | Nhiệm vụ | Owner | Trạng thái | Vòng sửa | Tiêu chí chấp nhận / Ghi chú |
|---|---|---|---|---|---|
| T-060 | Module `LacViet.World`: hàm độ cao đảo ~1 km (bờ biển, bãi cát, đồi, ruộng bậc thang, nền phẳng, hồ, suối), terrain low-poly chia 100 chunk sinh lúc load, `HaLongMapConfig` | world | DONE | 1/5 | EditMode TC-M3-01→16 (75/75 logic test qua trên mono); ảnh `Docs/Evidence/T-060/map_overview_logic.png`; Unity 6000.3.30f1: EditMode 155/155, PlayMode 61/61 (`Docs/Evidence/T-065/`) |
| T-061 | Mô hình mới (artgen): nhà bè Cửa Vạn, chùa một cột + cầu dẫn, cầu tàu, cầu gỗ, vòm đá Hang Xuyên Thủy, thuyền thúng, thuyền nan, ruộng lúa, nhà ba gian biến thể B (nội thất khác) | world | DONE | 1/5 | `python Tools/artgen/test_artgen.py` ALL PASS (27 props); Unity 6000.3.30f1: EditMode 155/155, PlayMode 61/61 (`Docs/Evidence/T-065/`) |
| T-062 | Bố trí 12 địa danh, nội thất, cầu qua suối, tre, thông, lúa, cỏ, đá; 16 điểm hồi sinh (dùng cho M4) | world | DONE | 1/5 | TC-M3-07→15; Unity 6000.3.30f1: EditMode 155/155, PlayMode 61/61 (`Docs/Evidence/T-065/`) |
| T-063 | Tên địa danh hiện khi đi tới (`LandmarkToast`), tường biên vô hình, `OutOfBoundsGuard` | world + gameplay | DONE | 1/5 | TC-M3-24, 25; Unity 6000.3.30f1: EditMode 155/155, PlayMode 61/61 (`Docs/Evidence/T-065/`) |
| T-064 | `M3SceneBuilder` → `Scenes/Maps/M3_HaLong.unity` (lấy người chơi, bot, vũ khí từ M2), ánh sáng nắng chiều, sương 90→520 m, LODGroup | world | DONE | 1/5 | Dựng scene exit 0; PlayMode TC-M3-20→27; Unity 6000.3.30f1: EditMode 155/155, PlayMode 61/61 (`Docs/Evidence/T-065/`) |
| T-043 | LOD1 cho tre (1.0k–2.5k tam giác) | world | IN_TEST | 0/5 | Dùng trong LODGroup của M3 |
| T-065 | QA M3 trong Unity + chụp ảnh + build Web | qa | DONE (Web build chưa chạy) | 1/5 | EditMode 155/155, PlayMode 61/61 `Docs/Evidence/T-065/`; 6 ảnh `Docs/Evidence/T-060/m3_*.png` |
| T-066 | Đo FPS bản đồ M3 trên Android tầm trung | optimization | TODO | 0/5 | Chỉ ghi số đo thật |
| T-028 | Bot dùng NavMesh trên bản đồ M3 | bot | TODO | 0/5 | Bot đi từ làng ra bến không kẹt |

## Mỹ thuật (song song M1–M3)
| ID | Nhiệm vụ | Owner | Trạng thái | Vòng sửa | Tiêu chí chấp nhận / Bằng chứng |
|---|---|---|---|---|---|
| T-040 | Chốt hướng mỹ thuật, tìm và tải asset CC0, tự dựng asset Việt, shader toon/nước/trời, hậu kỳ mobile, scene trưng bày | world + character | IN_REVIEW | 0/5 | `python Tools/artgen/test_artgen.py` ALL PASS (15 props); ảnh `Docs/Evidence/T-040/`. Chưa biên dịch Unity → T-041 |
| T-041 | Mở dự án trên máy có Unity: chạy `LacViet/Art/1→4`, biên dịch 3 shader, chạy EditMode `LacViet.Art.Tests.Editor`, chụp ArtShowcase trong Game view | qa | IN_PROGRESS | 1/5 | Đã chạy `ArtSetup.RunAllFromCommandLine`, 3 shader biên dịch, 13 test art EditMode PASS (sau khi bỏ `enableGPUInstancing`, BUG-004). Còn thiếu ảnh ArtShowcase |
| T-042 | Trang phục Việt cho thân Quaternius: võ sĩ áo giao lĩnh + khăn đóng, nữ hiệp áo tứ thân + yếm + khăn mỏ quạ, búi tóc (nhánh `feature/T-042-vietnamese-costumes`) | character | DONE | 2/5 | Prefab `Assets/_Project/Prefabs/Characters/VN_Male_VoSi.prefab`, `VN_Female_NuHiep.prefab`; trang phục ≤ 15k tam giác, 1 material palette; EditMode `CostumeTests` PASS; ảnh `Docs/Evidence/T-042/`. Nón lá, giáp vảy làm ở T-045 |
| T-045 | Trang phục v2: nón lá đội đầu, giáp vảy (lá giáp đồng chồng lớp + giáp vai), cổ áo/yếm mượt hơn; thêm prefab `VN_Male_TuongQuan`, `VN_Female_NonLa` (nhánh `feature/T-045-armor-hats-beasts`) | character | IN_PROGRESS | 0/5 | 4 prefab nhân vật; EditMode `CostumeTests` PASS; ảnh `Docs/Evidence/T-045/` |
| T-046 | Thú hoang tự dựng low-poly: hổ, trâu rừng, khỉ, rắn, boss Thuồng Luồng; 1 mesh skinned + `BeastRig` hoạt ảnh thủ tục (đi, tấn công, chết) | character + world | IN_PROGRESS | 0/5 | Prefab `Assets/_Project/Prefabs/Beasts/`; mỗi thú 1 draw call, ≤ 3k tam giác (boss ≤ 6k); EditMode `BeastTests` PASS; ảnh `Docs/Evidence/T-046/` |
| T-043 | LOD cho tre (LOD1 ~3k tam giác, billboard xa) và núi đá vôi (LOD1) | world | IN_TEST | 0/5 | Tre LOD1 xong (xem Milestone 3); núi đá vôi chưa |
| T-044 | Animator nhân vật dùng clip UAL (Idle/Walk/Jog/Sprint/Jump/Roll) nối với CharacterMotor M1 | character | IN_REVIEW | 1/5 | Làm chung với T-009: `PlayerAnimatorBridge`, `Animations/Player.controller`, test TC-M1-ANIM-01..03 PASS |

## Sinh Tử: một mạng, lò rèn, mãnh thú (nhánh `claude/project-thread-crv9je`, ADR-013)
| ID | Nhiệm vụ | Owner | Trạng thái | Vòng sửa | Tiêu chí chấp nhận / Bằng chứng |
|---|---|---|---|---|---|
| T-080 | Thiết kế vòng chơi Sinh Tử (GAME_DESIGN §11, ADR-013) | director | DONE | 0/5 | Tài liệu trong commit |
| T-081 | `LacViet.Progression`: lò rèn 4 cấp, 4 bậc kim loại, 6 bí kíp, tinh luyện, kho/hành trang, cấp + công phu, thoát hiểm cất đồ, tử trận xóa đời, thoát app = tử trận, lưu PlayerPrefs | gameplay | DONE | 0/5 | 21 test `ProgressionServiceTests` + 10 `LootAndConfigTests`; Unity 6000.3.30f1: EditMode 136/136, PlayMode 53/53 (`Docs/Evidence/T-081/2026-12-12_sinhtu_*.xml`) |
| T-082 | `LacViet.Beasts`: `BeastBrain` (hung dữ/giữ lãnh thổ/nhút nhát, xích hang, bỏ chạy, không đứng yên), `BeastController`, 5 mãnh thú (khỉ, hươu sao, trâu rừng, hổ, thuồng luồng), hồi sinh tại hang | bot | DONE | 1/5 | 9 test `BeastBrainTests` + PlayMode TC-SURV-25..27; Unity 6000.3.30f1: EditMode 136/136, PlayMode 53/53 (`Docs/Evidence/T-081/2026-12-12_sinhtu_*.xml`); sửa BUG collider thuồng luồng |
| T-083 | `LacViet.Survival`: `MatchSession`, rơi đồ/chum/nhặt tự động, `ExtractionPoint`, HUD trận + màn Tử trận/Thoát hiểm, màn Lò rèn (5 tab, nút thật ≥ 88 px) | gameplay + mobile-ui | DONE | 0/5 | PlayMode `SurvivalPlayModeTests` TC-SURV-20..24; Unity 6000.3.30f1: EditMode 136/136, PlayMode 53/53 (`Docs/Evidence/T-081/2026-12-12_sinhtu_*.xml`) |
| T-084 | `SurvivalSceneBuilder`: config assets, scene `LoRen_Hub` + `SinhTu_Arena`, Build Settings | gameplay | DONE | 0/5 | Builder batchmode exit 0, 0 lỗi Console (`Docs/Evidence/T-081/2026-12-12_sinhtu_scene_builder_tail.log`); M1/M2 scene không đổi |
| T-085 | Thay placeholder mãnh thú bằng mô hình T-046: `BeastRigDriver` (vồ/chết/hồi sinh), thêm rắn hổ mang thay hang hươu sao (chưa có mô hình hươu), bot mặc trang phục VN (`M2SceneBuilder.BotModelFor`); sửa danh sách màu `PaletteSwatch` thiếu 8 màu thú của T-046 | character | DONE | 0/5 | Logic test mono 114/114; Unity 6000.3.30f1: builder M2/Sinh Tử/M3 exit 0, 0 lỗi Console; EditMode 169/169, PlayMode 62/62; `SinhTu_Arena` có 7 `BeastRigDriver`, 0 `PH_BeastBody`; ảnh `Docs/Evidence/T-085/arena_*.png` |
| T-086 | Chơi thử Sinh Tử 10 phút trên PC + Android: rèn → vào trận → thoát/tử trận → lò rèn | qa | TODO | 0/5 | 0 lỗi Console; ghi cảm nhận cân bằng |
| T-087 | Đưa Sinh Tử lên bản đồ Hạ Long (M3) + 15 bot + chướng khí (M4): mãnh thú theo vùng, nhiều bến thuyền | gameplay + world | IN_PROGRESS | 0/5 | Phần bản đồ + mãnh thú theo vùng xong ở T-093; còn 15 bot + chướng khí (M4), nhiều bến |


## Bản đồ lớn + mini map chỉ đường (nhánh `claude/project-thread-elfpfm`, ADR-014)
Chủ dự án (2026-12-13): "bản đồ quá hẹp, cho rộng gấp 20 lần lên, có mini map chỉ đường". Bản Web mở Lò Rèn → `SinhTu_Arena` là sân thử 80 × 80 m; đảo Hạ Long (M3) có trong build nhưng không có đường vào.
| ID | Nhiệm vụ | Owner | Trạng thái | Vòng sửa | Tiêu chí chấp nhận / Bằng chứng |
|---|---|---|---|---|---|
| T-090 | Chốt kích thước: trận Sinh Tử chuyển lên đảo Hạ Long (ADR-014) | director | DONE | 0/5 | Đất khô trong biên 0,612 km² = 96 lần sân 80 m (test `PlayArea_IsAtLeastTwentyTimesTheOldArena`); ảnh `Docs/Evidence/T-090/sinhtu_halong_plan.png` |
| T-091 | `LacViet.Minimap`: mini map tròn góc phải (bắc lên trên, mũi tên theo camera), điểm đánh dấu theo loại, bản đồ lớn chạm mở/phím M, ảnh bản đồ nướng sẵn từ height field (`MinimapBaker`), giao diện theo `MinimapStyle` | mobile-ui + world | IN_TEST | 0/5 | Logic test mono 127/127 (`Docs/Evidence/T-090/logic-tests.xml`); kiểm tra kiểu runtime với UnityEngine 2021.3 OK; chờ Unity |
| T-092 | Chỉ đường: `RouteGraph` (đường đất + trung tâm địa danh, Dijkstra, đi tắt tính phí 1,6×), `RouteGuide` (tính lại khi đi, khoảng cách còn lại, mũi tên hướng đi), chấm lộ trình trên mini map và bản đồ lớn, chạm địa danh để đổi đích | gameplay | IN_TEST | 0/5 | TC-MAP-05..10 PASS (mono); PlayMode TC-MAP-22..24 chờ Unity |
| T-093 | `SinhTu_Arena` dựng trên `M3_HaLong`: 6 hiệp khách (3 bot + 3 bản sao, có binh khí cạnh trại), 9 hang thú, boss ở Cửa Vạn, 10 chum, bến thoát hiểm ở Bãi Ti Tốp (476 m từ cổng làng), mini map chỉ tới bến (`SinhTuSites`) | gameplay + world | IN_TEST | 0/5 | TC-MAP-13 PASS (mono); PlayMode TC-MAP-20..21 chờ Unity |
| T-094 | Hiệu năng điện thoại: `HaLongTerrain` ẩn chunk ngoài sương (+1 chunk), `MobileViewDistance` thu sương và far clip còn 70 % trên mobile | optimization | IN_TEST | 0/5 | PlayMode TC-MAP-25 chờ Unity; FPS iPhone chưa đo |
| T-095 | Build Web + đăng gh-pages, chơi thử trên iPhone Safari | qa | TODO | 0/5 | Bản Web mở Lò Rèn → vào trận trên đảo Hạ Long; mini map chỉ đường hoạt động |
