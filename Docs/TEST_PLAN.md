# TEST PLAN

Chủ sở hữu: qa.

## 1. Loại kiểm thử
| Loại | Công cụ | Khi nào |
|---|---|---|
| EditMode (unit) | Unity Test Framework | Mỗi thay đổi logic thuần (công thức, cấu hình, state machine) |
| PlayMode (tích hợp) | Unity Test Framework | Di chuyển, va chạm, camera, combat, bot trong scene test |
| Thủ công | Checklist bên dưới | Mỗi nhiệm vụ có tương tác người chơi |
| Thiết bị | Android thật (iOS khi có Mac) | Mỗi milestone, và khi chạm hiệu năng/cảm ứng |
| Soak | Chạy tự động N phút | Bot, Battle Royale |
| Hiệu năng | Unity Profiler kết nối thiết bị | M3, M4, M6 |

## 2. Lệnh chạy (Windows)
```powershell
$UNITY = "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe"
& $UNITY -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs\editmode.xml -logFile Logs\editmode.log
& $UNITY -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Logs\playmode.xml -logFile Logs\playmode.log
```
Bằng chứng hợp lệ: file `*.xml` kết quả (số test, pass/fail), log, ảnh chụp/video cho kiểm thử thủ công, thông tin thiết bị.

## 3. Quy tắc
- Không xóa, bỏ qua (`[Ignore]`), hay nới ngưỡng test để test qua. Test sai phải ghi BUG và được director duyệt sửa.
- Mỗi lỗi đã sửa cần một test hồi quy nếu có thể tự động hóa.
- Test thất bại → nhiệm vụ về `NEEDS_FIX`, tăng vòng sửa. Vòng 5 thất bại → `BLOCKED`.

## 4. Ca kiểm thử Milestone 1
| ID | Ca | Loại | Tiêu chí đạt |
|---|---|---|---|
| TC-M1-01 | Đi/chạy trên sàn phẳng | PlayMode | Tốc độ đạt giá trị `MovementConfig` ±5% |
| TC-M1-02 | Nhảy | PlayMode | Độ cao đỉnh ±5%; không nhảy liên tục giữa không trung |
| TC-M1-03 | Coyote time / jump buffer | PlayMode | Nhảy được trong cửa sổ cấu hình |
| TC-M1-04 | Né | PlayMode | Quãng đường ±10%; cooldown đúng; i-frame đúng thời lượng |
| TC-M1-05 | Lao thẳng vào tường 100 lần ở tốc độ tối đa và khi né | PlayMode | 0 lần xuyên tường |
| TC-M1-06 | Leo dốc 30° được, dốc 50° trượt xuống | PlayMode | Đúng hành vi |
| TC-M1-07 | Bước bậc 0.3 m | PlayMode | Lên được, không giật |
| TC-M1-08 | Camera xoay 360° sát tường | PlayMode | Camera không nằm trong collider; không lật quá giới hạn dọc |
| TC-M1-09 | Bàn phím/chuột | Thủ công | Mọi phím trong GAME_DESIGN hoạt động |
| TC-M1-10 | Cảm ứng trong Device Simulator 16:9, 19.5:9 | Thủ công | Joystick, vuốt camera, nút Nhảy/Né hoạt động, nằm trong safe area |
| TC-M1-11 | Cảm ứng trên máy Android thật | Thiết bị | Như TC-M1-10; ghi tên máy |
| TC-M1-12 | Animator | Thủ công | Không kẹt trạng thái qua mọi chuyển động |
| TC-M1-13 | Console | Tự động/Thủ công | 0 lỗi, 0 exception khi chơi 5 phút |

### Test tự động cho M1 (đã chạy bằng Unity 6000.3.30f1 batchmode, kết quả ở PROGRESS)
| Ca | Test |
|---|---|
| TC-M1-01 | `MotorPlayModeTests.Walk_ReachesConfiguredSpeed`, `Sprint_ReachesConfiguredSpeed` |
| TC-M1-02 | `MotorPlayModeTests.Jump_ReachesConfiguredHeightAndLands`, `Jump_CannotJumpAgainMidAir`; EditMode `JumpVelocity_*`, `JumpTimer_NoDoubleJumpInAir` |
| TC-M1-03 | `MotorPlayModeTests.Jump_CoyoteTimeOffLedge`; EditMode `JumpTimer_*` (buffer, coyote, hết hạn) |
| TC-M1-04 | `MotorPlayModeTests.Dodge_CoversConfiguredDistance`, `Dodge_RespectsCooldown`; EditMode `Dodge_*` (quãng đường, cooldown, cửa sổ i-frame) |
| TC-M1-05 | `MotorPlayModeTests.Wall_NeverPassedThrough_100Attempts` (100 lần, góc ngẫu nhiên có seed, chạy nhanh + né, tường dày 0.2 m) |
| TC-M1-06 | `MotorPlayModeTests.Slope30_IsClimbable_Slope50_IsNot` (đo độ cao lớn nhất đạt được, vì nhân vật đi tiếp và rơi khỏi đầu dốc; BUG-001) |
| TC-M1-07 | `MotorPlayModeTests.Stairs_0_3m_AreClimbable` (đo độ cao lớn nhất, cùng lý do) |
| TC-M1-SMOKE | `M1SceneSmokeTests.M1Scene_PlayerStandsOnFloor_CameraFollows_GeometryRenders`: nạp scene thật `M1_Movement`; sau 2 s nhân vật đứng trên sàn, camera cách dưới 8 m, mọi MeshRenderer có material và shader được hỗ trợ, nhân vật nằm trong khung hình |
| TC-M1-ANIM-01 | `PlayerAnimationPlayModeTests.Idle_ThenRunning_BlendsLocomotionBySpeed`: đứng yên Speed≈0; chạy nhanh 1,2 s vẫn ở state Locomotion, Speed > walkSpeed, IsGrounded; hướng thân humanoid trùng hướng chạy (dot > 0,7) |
| TC-M1-ANIM-02 | `PlayerAnimationPlayModeTests.Dodge_PlaysRoll_ThenReturnsToLocomotion`: né thì vào state Roll trong 0,4 s, rồi về Locomotion trong 2,5 s |
| TC-M1-ANIM-03 | `PlayerAnimationPlayModeTests.Jump_GoesThroughJumpStates_AndLandsBackInLocomotion`: nhảy vào JumpStart/JumpLoop, tiếp đất và về Locomotion trong 3 s (không kẹt state) |
| TC-M1-08 | `CameraPlayModeTests.Camera_NeverInsideGeometry_RotatingInCorner` (400 bước, 4 vòng 360°), `Camera_PitchIsClamped`, `Camera_UnobstructedKeepsFullDistance`, `Camera_FullRevolution_ReturnsToStartYaw` |
| Bổ sung | `LowCeiling_StopsJumpWithoutClipping`; EditMode `ConfigTests` (giá trị mặc định và asset config hợp lệ, OrbitMath) |

Test PlayMode tự gọi `Tick(dt)` với bước 1/60 s nên kết quả không phụ thuộc FPS máy chạy test.

### Lệnh dựng scene và build (Windows)
```powershell
& $UNITY -batchmode -quit -projectPath . -executeMethod LacViet.EditorTools.M1SceneBuilder.BuildFromCommandLine -logFile Logs\scene.log
& $UNITY -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod LacViet.EditorTools.BuildScripts.BuildWebGL -logFile Logs\build_web.log
& $UNITY -batchmode -quit -projectPath . -buildTarget Android -executeMethod LacViet.EditorTools.BuildScripts.BuildAndroid -logFile Logs\build_android.log
```
Luôn truyền `-buildTarget` khớp với bản build: Unity lược shader theo build target đang active (BUG-002). `$UNITY` trên máy dev: `D:\Unity\Editors\6000.3.30f1\Editor\Unity.exe`.

### Kiểm thử bản Web trên máy
```powershell
python -m http.server 8080 --bind 127.0.0.1 --directory Builds\Web
```
Mở http://127.0.0.1:8080/ trong Chrome. Kiểm tra: thấy sàn, tường, dốc và nhân vật màu xanh; nhãn nút có dấu (Nhảy, Né, Chạy); Console trình duyệt không có `GL_INVALID_OPERATION`.

## 4b. Ca kiểm thử Milestone 2
| ID | Ca | Loại | Test tự động |
|---|---|---|---|
| TC-M2-01 | Đòn nhẹ trúng mục tiêu trước mặt, đúng sát thương, mỗi lần chém trúng 1 lần | PlayMode | `CombatPlayModeTests.LightAttack_HitsTargetInFront_ExactlyOnce` |
| TC-M2-02 | Không đánh xuyên tường; không trúng phía sau / ngoài tầm | PlayMode | `Attack_DoesNotHitThroughWall`, `Attack_MissesTargetBehindOrOutOfRange`; EditMode `Cone_*` |
| TC-M2-03 | Combo theo nhịp, bấm sớm/muộn | EditMode + PlayMode | `ComboControllerTests.*`, `Combo_TwoPressesInRhythm_HitTwice` |
| TC-M2-04 | Đỡ giảm sát thương, tốn thể lực, vỡ thế khi hết thể lực | EditMode + PlayMode | `DamageCalculatorTests.Block_*`, `Block_ReducesDamage` |
| TC-M2-05 | Phản đòn trong cửa sổ, chống spam | EditMode + PlayMode | `Parry_*`, `Guard_*`, `Parry_InWindow_NoDamage_AttackerStunned` |
| TC-M2-06 | Né có i-frame tránh sát thương | PlayMode | `DodgeInvulnerability_AvoidsDamage` |
| TC-M2-07 | Cùng đội không đánh nhau | PlayMode | `Teammates_DoNotHitEachOther` |
| TC-M2-08 | Chết, không nhận thêm sát thương | EditMode + PlayMode | `Health_*`, `LethalHit_Kills_AndDeadIgnoreDamage` |
| TC-M2-09 | Soft lock | PlayMode | `SoftLock_TurnsTowardEnemyOffToTheSide` |
| TC-M2-10 | Nhặt gần nhất, đổi vũ khí, rơi vũ khí khi đầy | EditMode + PlayMode | `Inventory_*`, `Interact_PicksUpNearestWeapon_AndEquipsIt`, `PickupWithFullSlots_*` |
| TC-M2-11 | Khóa di chuyển khi đánh, chậm khi đỡ | PlayMode | `Attacking_LocksMovement_BlockingSlowsIt` |
| TC-M2-12 | Né tốn thể lực, hủy hồi chiêu | PlayMode | `Dodge_CostsStamina_AndCancelsRecovery` |
| TC-M2-13 | Khinh công: nhảy đôi cao hơn, bay lượn giới hạn tốc độ rơi, tốn nội lực | EditMode + PlayMode | `AirJump_*`, `Glide_*`, `KhinhCong_*` |
| TC-M2-14 | Bot tiếp cận và gây sát thương | PlayMode | `Bot_ApproachesAndDamagesEnemy` |
| TC-M2-15 | Bot không đứng yên quá `maxIdleSeconds` | EditMode + PlayMode | `NoTarget_Wanders_*`, `IdleWatchdog_*`, `Bot_Alone_NeverStandsStillBeyondLimit` |
| TC-M2-16 | Bot tay không đi nhặt vũ khí | EditMode + PlayMode | `Unarmed_SeeksNearbyWeapon_*`, `Bot_Unarmed_PicksUpNearbyWeapon` |
| TC-M2-17 | Bot đi vòng tường thấp | PlayMode | `Bot_GetsAroundLowWall` |
| TC-M2-18 | Hai bot đánh nhau tới khi một bên gục | PlayMode | `TwoBots_FightEachOther_UntilOneFalls` |
| TC-M2-19 | Frame dài không bỏ sót đòn (hồi quy) | PlayMode | `LongFrame_SkippingActivePhase_StillHits` |
| TC-M2-20 | Vừa lùi vừa đỡ vẫn quay mặt về địch (hồi quy) | PlayMode | `Blocking_WhileBackingAway_KeepsFacingEnemy` |
| TC-M2-21 | Chơi thử scene `M2_Combat` bằng chuột/phím 5 phút | Thủ công | 0 lỗi Console; đánh, combo, giữ đòn nặng, đỡ, phản, nhặt/đổi, nhảy đôi, bay lượn |
| TC-M2-22 | Nút cảm ứng Đánh/Đỡ/Nhặt/Đổi trong Device Simulator | Thủ công | Nút hoạt động, trong safe area, không che joystick |
| TC-M2-23 | 3 bot Dễ/Thường/Khó: khác biệt cảm nhận được, không đứng yên | Thủ công | Ghi nhận xét |
| TC-M2-24 | Android thật | Thiết bị | Như TC-M2-22 |
| TC-M2-25 | Scene M2: người chơi + 3 bot dùng nhân vật Quaternius (Humanoid), `Fighter.controller`, có vũ khí cầm tay, không còn capsule/màu debug | PlayMode `CombatAnimationPlayModeTests` | Đúng 4 nhân vật đạt |
| TC-M2-26 | Tay không đánh → `Punch0`; cầm kiếm đánh → `Attack0`, `AttackSpeed` = 1 / thời lượng đòn; sau 2 s về `Locomotion` | PlayMode | Không kẹt trạng thái |
| TC-M2-27 | Trúng đòn → `Hit`; chết → `Death` và giữ nguyên dù có nhảy/lăn; hồi sinh → `Locomotion` | PlayMode | Như mô tả |

Kiểm tra sớm ngoài Unity (không thay Unity Test Runner): `Tools/LogicTests/run_logic_tests.sh` chạy test logic EditMode (Combat, AI, Progression, Beasts: 95 test) trên mono.
Dựng scene: `& $UNITY -batchmode -quit -projectPath . -executeMethod LacViet.EditorTools.M2SceneBuilder.BuildFromCommandLine -logFile Logs\scene_m2.log`

## 4c. Ca kiểm thử Milestone 3 (bản đồ Hạ Long)
EditMode `LacViet.Tests.World.EditMode` (`HaLongMapTests`, `LandmarkTrackerTests`; chạy được ngoài Unity bằng `Tools/LogicTests/run_logic_tests.sh`):
| ID | Nội dung | Test |
|---|---|---|
| TC-M3-01 | Cấu hình mặc định hợp lệ | `DefaultSettings_AreValid` |
| TC-M3-02 | Sinh bản đồ xác định theo seed | `Generation_IsDeterministic` |
| TC-M3-03 | Đảo rộng ≥ 850 m theo cả hai trục | `Island_IsWideEnoughToExplore` |
| TC-M3-04 | Tường biên nằm trong nước nông, terrain phủ quá biên | `Boundary_IsInWater_AndInsideTerrain` |
| TC-M3-05 | Không lỗ: mép chunk khớp tuyệt đối, mọi mặt hướng lên, đúng chiều | `TerrainChunks_AreWatertight_AndFaceUp` |
| TC-M3-06 | Ngân sách tam giác terrain ≤ 220k, index 16-bit | `Terrain_TriangleBudget` |
| TC-M3-07 | Nền làng phẳng dưới nhà (< 6°) | `Village_IsFlat_UnderBuildings` |
| TC-M3-08 | Suối và hồ có nước, suối chảy ra biển | `Stream_And_Pond_AreBelowWater` |
| TC-M3-09 | Công trình trên cạn, trong biên | `Buildings_OnDryLand_InsideBoundary` |
| TC-M3-10 | Công trình không chồng nhau | `Buildings_DoNotOverlap` |
| TC-M3-11 | Đường đi không bị cây/đá chắn | `Paths_AreClearOfObstacles` |
| TC-M3-12 | Có cầu ở mọi chỗ đường cắt suối | `Bridges_AtEveryRoadStreamCrossing` |
| TC-M3-13 | 16 điểm hồi sinh khô ráo, thoải, cách nhau ≥ 110 m | `Spawns_AreDry_Gentle_AndSpread` |
| TC-M3-14 | ≥ 12 địa danh có tên, đúng chỗ, có vật thể | `Landmarks_AreNamed_AndPlaced` |
| TC-M3-15 | Đường đi được (dốc < 38°, không ngập) | `Roads_AreWalkable` |
| TC-M3-16 | UV bảng màu C# khớp `palette.py` | `PaletteSwatches_MatchArtGenerator` |

PlayMode `LacViet.Tests.World.PlayMode` (`M3MapPlayModeTests`, nạp scene thật `M3_HaLong`):
| ID | Nội dung | Test |
|---|---|---|
| TC-M3-20 | Terrain sinh đủ chunk, tia dọc mỗi 7 m trong biên đều trúng mặt đất (không lỗ thủng) | `Terrain_Generated_NoHolesInsideBoundary` |
| TC-M3-21 | Người chơi đứng trên đất khô, camera theo | `Player_SpawnsGrounded` |
| TC-M3-22 | Tường sau mọi nhà trong làng chặn nhân vật | `HouseWalls_BlockCharacters` |
| TC-M3-23 | Đi vào được gian giữa nhà (nội thất) | `House_Interior_IsReachable` |
| TC-M3-24 | Tường biên giữ nhân vật trong bản đồ | `Boundary_StopsCharacters` |
| TC-M3-25 | Tên địa danh hiện khi tới chùa | `LandmarkName_ShowsOnArrival` |
| TC-M3-26 | Tre, lúa, cỏ có gió | `Foliage_HasWind` |
| TC-M3-27 | Bot không đứng yên trên bản đồ mới | `Bots_Move_OnTheMap` |
| TC-M3-30 | Chơi thử: đi hết 12 địa danh, leo Đỉnh Bài Thơ, qua Hang Xuyên Thủy, lên nhà bè | Thủ công |
| TC-M3-31 | FPS trên Android tầm trung | Thiết bị (T-066) |

Dựng scene: `& $UNITY -batchmode -quit -projectPath . -executeMethod LacViet.EditorTools.M3SceneBuilder.BuildFromCommandLine -logFile Logs\scene_m3.log`

### Sinh Tử (T-081..T-084)
| ID | Nội dung | Loại | Test / Tiêu chí |
|---|---|---|---|
| TC-SURV-01..12 | Đời mới, rèn, bậc/lò/kho, tinh luyện, hành trang, nung, thoát hiểm cất đồ + lên cấp + học bí kíp, mất binh khí làm rơi, tử trận xóa đời, thoát app = tử trận, khóa lò khi trong trận, công phu | EditMode | `ProgressionServiceTests` |
| TC-SURV-13 | Config mặc định hợp lệ, đường cong XP, bảng rơi đúng trọng số | EditMode | `LootAndConfigTests` |
| TC-BEAST-01..08 | Hung dữ đuổi/đánh có nhịp, giữ lãnh thổ, nhút nhát bỏ chạy, xích hang, bỏ chạy khi yếu (trùm không), không đứng yên, chết/hồi | EditMode | `BeastBrainTests` |
| TC-SURV-20..21 | Màn Lò rèn: nút thật rèn/nâng lò/tinh luyện/mang/công phu/Vào trận; nút ≥ 88 px; thông báo đời trước tử trận | PlayMode | `SurvivalPlayModeTests.Hub_*` |
| TC-SURV-22..24 | Trận: chết xóa đời + màn TỬ TRẬN; công phu và binh khí rèn áp vào nhân vật (asset gốc không đổi); nhặt đồ; thoát hiểm cất đồ; hạ hết đối thủ mở thuyền ngay | PlayMode | `SurvivalPlayModeTests.Match_*` |
| TC-SURV-25..27 | Hổ đuổi và gây sát thương; mãnh thú rơi đồ khi chết và hồi sinh tại hang; mãnh thú không đánh nhau | PlayMode | `SurvivalPlayModeTests.Tiger_*`, `Beast_*`, `Beasts_*` |
| TC-SURV-28 | Mô hình T-046 theo trận: vồ/mổ khi thú tấn công, ngã khi chết, về tư thế nghỉ khi hồi sinh tại hang | PlayMode | `SurvivalPlayModeTests.BeastModel_*` |
| TC-SURV-29 | Đấu trường dựng ra có mô hình thật cho hổ, trâu rừng, khỉ, rắn, thuồng luồng (không còn `PH_BeastBody`); bot mặc trang phục Việt | Thủ công (ảnh) | `Scenes/Survival/SinhTu_Arena.unity` |
| TC-SURV-30 | Chơi thử: rèn Kiếm Đồng → vào trận → săn rắn/khỉ → lên thuyền → lò rèn có đồ mới; lần sau chết → về đời mới | Thủ công PC + Android | 0 lỗi Console |

Dựng scene: `& $UNITY -batchmode -quit -projectPath . -executeMethod LacViet.EditorTools.SurvivalSceneBuilder.BuildFromCommandLine -logFile Logs\scene_survival.log`

## 4d. Ca kiểm thử bản đồ lớn + mini map (T-090..T-094)
EditMode `MinimapRouteTests` (chạy được ngoài Unity bằng `Tools/LogicTests/run_logic_tests.sh`):
| ID | Nội dung | Test |
|---|---|---|
| TC-MAP-01 | Khung ảnh bản đồ phủ hết biên, đổi qua lại tọa độ chính xác | `MapFrame_RoundTripsAndCoversBoundary` |
| TC-MAP-02 | Điểm xa bị ghim ở mép mini map | `ToView_PinsFarPointsToTheEdge` |
| TC-MAP-03 | Ảnh nướng: biển quanh đảo, làng là đất | `Bake_PaintsSeaAroundAndLandInTheMiddle` |
| TC-MAP-04 | Chỉ vẽ mái nhà cho công trình (không cây, đá) | `Roofs_AreBuildingsOnly` |
| TC-MAP-05 | Mạng đường liền một khối | `Graph_IsConnectedAcrossTheIsland` |
| TC-MAP-06 | Lộ trình làng → Bãi Ti Tốp đi theo đường, không dài hơn đi thẳng × 1,6 | `Route_FromVillageToTiTopBeach_FollowsRoads` |
| TC-MAP-07 | Tới được mọi địa danh | `Route_ReachesEveryLandmark` |
| TC-MAP-08 | Đích trùng chỗ đứng | `Route_ToSelf_IsTwoPoints` |
| TC-MAP-09 | Đi theo mũi tên tới nơi, khoảng cách giảm dần | `Guide_CountsDownAndArrives` |
| TC-MAP-10 | Hướng mũi tên đúng waypoint kế | `Guide_BearingPointsAtNextWaypoint` |
| TC-MAP-11 | Chỗ đặt đồ khô, thoải, không đè công trình | `OpenGround_IsDryGentleAndApart` |
| TC-MAP-12 | Diện tích chơi ≥ 20 lần sân 80 m | `PlayArea_IsAtLeastTwentyTimesTheOldArena` |
| TC-MAP-13 | Mọi thứ của trận Sinh Tử nằm trên đất khô, tới được, trải khắp đảo | `SinhTuSites_AllPlacedOnDryGroundAndReachable` |

PlayMode `SinhTuMapPlayModeTests` (nạp scene thật, save trong bộ nhớ):
| ID | Nội dung | Test |
|---|---|---|
| TC-MAP-20 | `SinhTu_Arena` là đảo Hạ Long, 6 đối thủ, bến cách người chơi > 300 m | `Arena_IsTheHaLongMap` |
| TC-MAP-21 | Người chơi, bot, thú đứng trên đất sau khi vào | `Actors_SpawnGrounded` |
| TC-MAP-22 | Mini map chỉ tới bến thoát hiểm: chấm lộ trình, biểu tượng, chữ "Bến thoát hiểm · N m" | `Minimap_RoutesToLanding` |
| TC-MAP-23 | Đi theo lộ trình thì khoảng cách giảm | `Route_GetsShorterWhenFollowed` |
| TC-MAP-24 | Bản đồ lớn mở/đóng, chọn địa danh để chỉ đường, về mục tiêu chính | `BigMap_PickLandmark` |
| TC-MAP-25 | Ẩn chunk địa hình xa; chế độ điện thoại thu sương | `FarTerrain_IsCulled_AndMobileViewShrinks` |
| TC-MAP-26 | Scene `M3_HaLong` có mini map + 12 địa danh, chọn đích được | `MapScene_HasMinimapWithLandmarks` |
| TC-MAP-30 | Chơi thử iPhone Safari: mini map rõ, chạm mở bản đồ lớn, chạm địa danh đổi đường, đi theo chấm vàng tới bến | Thủ công |

Dựng lại scene (thứ tự bắt buộc): M2SceneBuilder → M3SceneBuilder → SurvivalSceneBuilder.

## 5. Hiệu năng
Chỉ báo FPS đo trên thiết bị thật: ghi máy, chip, OS, scene, thời lượng (≥ 5 phút), FPS trung bình và 1% low, cấu hình chất lượng. FPS trong Editor ghi rõ "không đại diện cho mobile".
