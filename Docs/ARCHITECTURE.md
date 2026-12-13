# ARCHITECTURE

Chủ sở hữu: architect. Mọi thay đổi lớn cần ADR trong `DECISIONS.md`.

## 1. Công nghệ
| Thành phần | Lựa chọn | Trạng thái |
|---|---|---|
| Engine | Unity 6 (máy đang có 6000.1.8f1), URP | Chốt phiên bản ở T-001 |
| Nền tảng | Android + Web trước, iOS sau | ADR-007 |
| Input | Input System (`com.unity.inputsystem`) | Đề xuất |
| Camera | `ThirdPersonCamera` tự viết (`LacViet.CameraSystem`) | ACCEPTED (ADR-009) |
| Nhân vật | `CharacterController` + motor tự viết | Đề xuất (ADR-004) |
| UI | uGUI + TextMeshPro (HUD); UI Toolkit cân nhắc cho menu | Đề xuất |
| AI | NavMesh (`com.unity.ai.navigation`) + FSM tự viết | Đề xuất |
| Test | Unity Test Framework (EditMode, PlayMode) | Đề xuất |
| Mạng | Netcode for GameObjects 2.9 + Unity Transport; Unity Multiplayer Services 2.2 (Lobby + Relay, gói miễn phí) | ACCEPTED (ADR-070) |

Tất cả package trên miễn phí.

## 2. Cấu trúc thư mục
```
Assets/
  _Project/
    Scripts/
      Core/          (LacViet.Core)        interface, event bus, service locator nhẹ, utils
      Input/         (LacViet.Input)       IInputSource, PlayerInputSource, TouchInputSource
      Player/        (LacViet.Player)      CharacterMotor, PlayerController, trạng thái di chuyển
      CameraSystem/  (LacViet.CameraSystem)
      Combat/        (LacViet.Combat)      logic thuần C# + adapter MonoBehaviour
      Weapons/       (LacViet.Weapons)
      AI/            (LacViet.AI)
      Gameplay/      (LacViet.Gameplay)    game mode, zone, loot, match flow
      UI/            (LacViet.UI)
      Network/       (LacViet.Network)     (M5)
    Config/          ScriptableObject asset: Movement, Combat, Weapons, AI, Zone, Loot
    Scenes/Test/  Scenes/Maps/
    Art/  Animations/  Prefabs/  UI/  Settings/
    Tests/
      EditMode/  PlayMode/
  ThirdParty/        asset bên thứ ba, mỗi nguồn một thư mục
```

## 3. Phụ thuộc giữa assembly (không được tạo vòng)
```
Core  <- Input <- Player <- CameraSystem
Core  <- Combat <- Weapons
Core  <- AI (dùng Input.IInputSource, Combat interfaces)
Core  <- Gameplay (dùng Player, Combat, AI qua interface)
Core  <- UI (chỉ đọc qua event/interface)
Network (M5) phụ thuộc Core, Combat logic thuần
Tests.* phụ thuộc module tương ứng
```

## 4. Interface cốt lõi (khung, chi tiết khi triển khai)
- `IInputSource`: `Vector2 Move`, `Vector2 Look`, `bool JumpPressed`, `bool DodgePressed`, `bool SprintHeld`, (M2) `AttackPressed`, `BlockHeld`, `Interact`. Người chơi và bot đều cấp input qua interface này.
- `ICharacterMotor`: `Move(Vector3 dir, float speed)`, `Jump()`, `Dodge(Vector3 dir)`, `IsGrounded`, `Velocity`.
- `IDamageable`: `ApplyDamage(DamageInfo)`, `IsAlive`.
- `DamageCalculator` (C# thuần): tính sát thương từ `WeaponConfig`, `CombatConfig`, trạng thái đỡ/phản. Chạy được không cần Unity scene → dùng lại trên server.

## 5. Dữ liệu cấu hình
Mọi thông số cân bằng là ScriptableObject trong `Assets/_Project/Config/`. Code chỉ giữ tham chiếu. Không có số "ma thuật" về cân bằng trong logic.

## 6. Tham số Animator dùng chung
| Tên | Kiểu | Ý nghĩa |
|---|---|---|
| `Speed` | float | Tốc độ ngang (m/s) |
| `IsGrounded` | bool | Đứng đất |
| `VerticalSpeed` | float | Vận tốc dọc |
| `Jump` | trigger | Bắt đầu nhảy |
| `Dodge` | trigger | Bắt đầu né |
| `Attack` | trigger | Bắt đầu đòn nhẹ (M2) |
| `HeavyAttack` | trigger | Bắt đầu đòn nặng |
| `ComboIndex` | int | Bước combo hiện tại (0..4, -1 = đòn nặng) |
| `WeaponType` | int | `LacViet.Combat.WeaponType` |
| `Blocking` | bool | Đang đỡ |
| `Stunned` | bool | Đang choáng |
| `Hit` | trigger | Trúng đòn (không đỡ được) |
| `Parried` | trigger | Phản đòn thành công (người đỡ) |
| `Dead` | bool | Đã gục |
`FighterAnimatorBridge` chỉ ghi tham số có trong controller.

## 6b. M2: module chiến đấu (ADR-011)
```
Core      IDamageable, DamageInfo, IActionInputSource, IMotorState, IAerialMotor
Combat    Logic/ (C# thuần: DamageCalculator, ComboController, GuardState, Health, ResourcePool, QingGongState)
          Config/ (CombatConfig, WeaponConfig, QingGongConfig, WeaponPresets)  Unity/ (Fighter, QingGongController, FighterAnimatorBridge)
Weapons   WeaponInventory (thuần), WeaponPickup, WeaponHolder            -> Core, Combat
AI        BotBrain (thuần), BotConfig, BotController                     -> Core, Input, Combat, Weapons
Gameplay  CombatCharacter, CombatInputGate, PlayerActionInput, adapter   -> tất cả ở trên + Player
```
Thứ tự chạy mỗi frame (`DefaultExecutionOrder`): PlayerInputSource/PlayerActionInput -100 → BotController -90 → CombatCharacter -80 → QingGongController -50 → CharacterMotor 0 → WeaponHolder 5 → Fighter 10.
Mọi component có `AutoTick` + `Tick(dt)` để test (và server sau này) tự bước mô phỏng.

## 6c. M3: module bản đồ `LacViet.World` (ADR-012)
```
World/Logic   (C# thuần) MapPoint, ValueNoise, HaLongMapSettings, HaLongHeightField, TerrainChunkBuilder,
              PaletteSwatch, HaLongLayout (địa danh, vật thể, spawn), LandmarkTracker
World         HaLongMapConfig (SO), HaLongTerrain (sinh chunk + MeshCollider lúc load), LandmarkToast (UI tên địa danh)
Gameplay      OutOfBoundsGuard (đưa nhân vật rơi/ra ngoài biên về spawn gần nhất)
Editor/World  M3SceneBuilder → Scenes/Maps/M3_HaLong.unity (mở M2_Combat, thay sân M1 bằng đảo)
```
World không phụ thuộc module gameplay nào. Xem trước bản đồ không cần Unity: `Tools/MapPreview/run_map_preview.sh`.

## 7. Ngân sách hiệu năng ban đầu (giả thuyết, sẽ hiệu chỉnh sau khi đo thiết bị thật)
| Hạng mục | Mục tiêu mobile tầm trung |
|---|---|
| FPS | 30 ổn định (sau đó 60) |
| Draw call / SetPass | ≤ 150 / ≤ 80 |
| Tam giác trên màn hình | ≤ 300k |
| Nhân vật | ≤ 15k tam giác, ≤ 2 material |
| Bộ nhớ | ≤ 1.5 GB |
| GC alloc mỗi frame trong trận | 0 B ở code nóng |

## 8. Hướng tới multiplayer (M5)
- Logic chiến đấu, zone, loot viết dạng C# thuần, dữ liệu xác định (deterministic khi có thể).
- Input tách khỏi hiển thị, để server nhận input và quyết định kết quả.
- Không để client tự quyết sát thương.

## 8b. Triển khai multiplayer (ADR-070)
| Assembly | Thư mục | Nội dung |
|---|---|---|
| `LacViet.Network` | `Scripts/Network/` | `NetInputFrame`/`NetInputCodec` (gói input), `NetInputCollector` (client gom input), `NetworkInputSource` (server: IInputSource + IActionInputSource từ gói mạng), `NetworkPlayer` (mô phỏng trên server, NetworkVariable máu/thể lực/vũ khí/điểm, hồi sinh), `LocalInputRig` (thiết bị + camera của người chơi máy này, autopilot `-mpBot`), `MultiplayerBootstrap` (LAN/máy chủ riêng, phòng internet, Quick Join, dòng lệnh test), `MultiplayerUI` (menu + HUD), `MatchRules`, `MpLaunchArgs`, `NetworkMatchConfig` |
| `LacViet.Editor.Network` | `Editor/Network/` | `MPSceneBuilder` (arena M2 → `MP_Arena` + prefab `NetPlayer`), `NetworkBuildScripts` (Windows/Web/Android chỉ chứa scene MP) |

- Luồng: thiết bị (`PlayerInputSource`, `PlayerActionInput` trên `LocalInput`) → `NetInputCollector` → RPC `SubmitInputRpc` mỗi tick → server `NetworkInputSource` (-110) → `CombatCharacter`/`QingGong`/`CharacterMotor`/`Fighter` như offline → `NetworkTransform`/`NetworkAnimator`/`NetworkVariable` → client.
- Trên client các thành phần mô phỏng bị tắt (`NetworkPlayer.SetSimulationEnabled(false)`); chỉ hiển thị.

## 9. Triển khai M1 (nhánh `feature/T-005-m1-movement`)
| Assembly | Thư mục | Nội dung |
|---|---|---|
| `LacViet.Input` | `Scripts/Input/` | `IInputSource`, `InputConfig`, `PlayerInputSource` (Input System, actions tạo bằng code), `Touch/` (joystick nổi, vùng vuốt camera, nút cảm ứng, safe area) |
| `LacViet.Player` | `Scripts/Player/` | `MovementConfig`, `MovementMath`, `JumpTimer` (coyote + buffer), `DodgeState` (né, cooldown, i-frame), `CharacterMotor` |
| `LacViet.CameraSystem` | `Scripts/CameraSystem/` | `CameraConfig`, `OrbitMath`, `ThirdPersonCamera` |
| `LacViet.Editor` | `Editor/` | `M1SceneBuilder` (dựng scene + tạo config), `BuildScripts` (Web, Android, Windows) |
| `LacViet.Tests.EditMode` / `.PlayMode` | `Tests/` | Test logic thuần và test tích hợp có hình học thật |

- Thứ tự chạy: `PlayerInputSource` (-100) → `CharacterMotor` (Update) → `ThirdPersonCamera` (LateUpdate, 100).
- `CharacterMotor.Tick(dt)` và `ThirdPersonCamera.Tick(look, dt)` gọi được thủ công: test và (sau này) server chạy mô phỏng với bước cố định.
- Widget cảm ứng nằm trong `LacViet.Input` (không phải `Scripts/UI`) để tránh phụ thuộc vòng Input ↔ UI; HUD ở M4 vẫn thuộc `LacViet.UI`.
- Chưa có `LacViet.Core`: M1 chưa cần kiểu dùng chung; tạo khi M2 cần `IDamageable`/event bus.

## 10. Sinh Tử: tiến trình một mạng và mãnh thú (ADR-013)
```
Progression  Config/ (ProgressionConfig, ProgressionPresets, dữ liệu Cost/Tier/Blueprint/Talent/LootTable)   -> Core, Combat
             Logic/  (ProgressionService, SaveData, MatchLoot, LootRoller, IProfileStore, ILootSource) — C# thuần
             Unity/  (PlayerPrefsProfileStore, ForgedWeaponFactory)
Beasts       BeastBrain (thuần), BeastConfig, BeastPresets, BeastController, BeastVisual (placeholder)  -> Core, Input, Player, Combat, Progression
Survival     SurvivalGame, MatchSession, LootPickup, LootDropper, ExtractionPoint, UI/ (UiKit, ForgeHubScreen, SurvivalHud)
             -> Core, Input, Player, Combat, Weapons, AI, Progression, Beasts, UI, InputSystem
Editor.Survival  SurvivalSceneBuilder (configs + LoRen_Hub + SinhTu_Arena)
```
- Mãnh thú đi qua đúng đường của người chơi/bot: `BeastController` cài `IInputSource` + `IActionInputSource`, `CombatCharacter` khóa di chuyển khi đánh, `Fighter` xử lý sát thương. Đội `BeastController.BeastTeam = 100` nên mãnh thú không đánh nhau.
- `MatchSession` chạy sớm (-300) để áp công phu/binh khí trước `Start` của các component khác.
- UI Sinh Tử dựng bằng code lúc chạy (không prefab), uGUI + Input System UI module, canvas tham chiếu 1920×1080, nằm trong `SafeArea`.
- Lưu: `PlayerPrefs` khóa `lacviet.survival.save` (JSON `SaveData`). Mỗi thay đổi lưu ngay.

