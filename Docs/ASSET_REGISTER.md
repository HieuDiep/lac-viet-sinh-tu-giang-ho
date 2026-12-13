# ASSET REGISTER

Chủ sở hữu: world + character (chỉ thêm dòng, không xóa dòng của người khác). Mọi asset không do studio tự tạo phải được ghi ở đây **trước khi commit**.

Trạng thái: `PLACEHOLDER` (thay trước phát hành), `FINAL`, `IN_USE` (dùng được khi phát hành, có thể thay sau), `PENDING_APPROVAL` (asset trả phí hoặc giấy phép chưa rõ), `NOT_IN_REPO` (chỉ dùng cục bộ, không được đưa lên repo), `REMOVED` (cần chủ dự án duyệt).

Quy tắc:
- Chỉ dùng asset có giấy phép cho phép sử dụng thương mại trong game.
- Asset trả phí: không mua khi chưa có phê duyệt ghi trong `DECISIONS.md`.
- Không dùng asset, nhân vật, bản đồ, nhạc hay giao diện sao chép từ game khác.
- Repo đang **Public**: chỉ commit asset có giấy phép cho phép phân phối lại (CC0, CC-BY, OFL...). Asset chỉ cho phép dùng trong sản phẩm (Mixamo, Unity Asset Store, Synty) không được commit khi repo còn Public.

## Bên thứ ba (đã có trong repo)
| ID | Tên asset | Loại | Nguồn (URL) | Tác giả | Giấy phép | Chi phí | Đường dẫn trong dự án | Trạng thái | Ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| A-001 | Universal Animation Library [Standard] | 43 animation humanoid (đi, chạy, nhảy, lăn né, kiếm, đấm, trúng đòn, chết) | https://quaternius.itch.io/universal-animation-library | Quaternius | CC0 1.0 | 0 đ | `Assets/ThirdParty/Quaternius/AnimationLibrary/UAL1_Standard.fbx` | IN_USE | Bản không root motion. Tải 2026-12-10, file gốc 15.9 MB |
| A-002 | Universal Animation Library 2 [Standard] | 43 animation (combo kiếm A/B/C, đỡ, lướt, khinh công NinjaJump, trượt, leo 1 m, bị đẩy lùi) + Mannequin nữ | https://quaternius.itch.io/universal-animation-library-2 | Quaternius | CC0 1.0 | 0 đ | `Assets/ThirdParty/Quaternius/AnimationLibrary/UAL2_Standard.fbx`, `Mannequin_F.fbx` | IN_USE | Cùng rig với A-001, A-003 |
| A-003 | Universal Base Characters [Standard] | 2 thân nhân vật nam/nữ có rig humanoid, 8 kiểu tóc/râu/lông mày | https://quaternius.itch.io/universal-base-characters | Quaternius | CC0 1.0 | 0 đ | `Assets/ThirdParty/Quaternius/BaseCharacters/` | IN_USE | Cần trang phục Việt (T-042) trước soft-launch. Texture giới hạn 1024 khi import |
| A-004 | Stylized Nature MegaKit [Standard] | 68 mô hình: cây, bụi, cỏ, hoa, dương xỉ, đá, sỏi, đường đá | https://quaternius.itch.io/stylized-nature-megakit | Quaternius | CC0 1.0 | 0 đ | `Assets/ThirdParty/Quaternius/NatureMegaKit/` | IN_USE | Chỉ giữ FBX (Unity) + Textures. Material đổi sang `LacViet/StylizedLit` |
| A-005 | LowPoly Medieval Weapons | 24 vũ khí: kiếm, đại kiếm, dao găm, thương, rìu, búa, cung, khiên | https://quaternius.itch.io/lowpoly-medieval-weapons | Quaternius | CC0 1.0 | 0 đ | `Assets/ThirdParty/Quaternius/MedievalWeapons/FBX/` | PLACEHOLDER | Kiểu châu Âu; thay bằng binh khí Việt (kiếm thẳng, đao, thương) tự dựng ở M2 |


## Built-in Unity, font và placeholder của scene test M1
| ID | Tên asset | Loại | Nguồn (URL) | Tác giả | Giấy phép | Chi phí | Đường dẫn trong dự án | Trạng thái | Ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| U-001 | Thân nhân vật dạng capsule + khối chỉ hướng | Mesh primitive | Unity built-in | Unity | Đi kèm Unity Editor | 0 | Không còn dùng trong scene M1 | REPLACED | Đã thay bằng nhân vật Quaternius (A-003) ở T-009; collider capsule của CharacterController vẫn giữ |
| U-002 | Vật liệu màu trơn `PH_*.mat` | Material | Studio tự tạo (code) | Studio | Nội bộ | 0 | `Assets/_Project/Art/Placeholder/Materials/` | PLACEHOLDER | Màu khối cho scene test; thay theo ART_STYLE ở M3 |
| U-003 | Hình tròn UI `UI/Skin/Knob.psd` (joystick, nút) | Sprite | Unity built-in extra resources | Unity | Đi kèm Unity Editor | 0 | Tham chiếu trong scene, không copy file | PLACEHOLDER | Thay bằng bộ icon UI riêng |
| U-004 | Font `LegacyRuntime.ttf` | Font | Unity built-in | Unity | Đi kèm Unity Editor | 0 | Chỉ còn làm dự phòng trong `M1SceneBuilder` | PLACEHOLDER | Thiếu dấu tiếng Việt (BUG-003), đã thay bằng U-006 |
| U-006 | Font Inter Regular | Font | https://github.com/rsms/inter (bản đi kèm Unity Editor 6000.3.30f1, thư mục `Editor/Data/Resources/Fonts`) | The Inter project authors (2019) | SIL Open Font License 1.1 (được dùng thương mại và nhúng vào game) | 0 | `Assets/_Project/Art/Fonts/Inter-Regular.ttf` | FINAL | Đủ dấu tiếng Việt. Trước phát hành phải đưa toàn văn OFL 1.1 và dòng bản quyền vào màn hình Credits |
| U-005 | Khối dựng scene test (sàn, tường, dốc, bậc, đường hầm) | Mesh primitive | Unity built-in | Unity | Đi kèm Unity Editor | 0 | `Scenes/Test/M1_Movement.unity` | PLACEHOLDER | Chỉ dùng cho scene kiểm thử, không dùng làm đồ họa chính thức |
| U-007 | Vật liệu M1 `M1_RammedEarth`, `M1_Wood`, `M1_Terracotta`, `M1_RoofTile`, `M1_Stone`, `M1_Wall_DaOng` | Material (shader StylizedLit S-006) | Studio tự tạo (code `M1SceneBuilder`, `M1WallDressing`) | LẠC VIỆT studio | Độc quyền dự án | 0 | `Assets/_Project/Art/Materials/M1/` | IN_USE | Thay cho `PH_*.mat` trên tường và khối test |
| U-008 | Texture tường đá ong `Wall_DaOng.png` 256² | Texture | Sinh bằng code `M1WallDressing.GenerateTexture` | LẠC VIỆT studio | Độc quyền dự án | 0 | `Assets/_Project/Art/Generated/M1/` | IN_USE | Viên đá ong so le, mạch vữa |
| U-009 | Animator `Player.controller` | AnimatorController | Sinh bằng code `PlayerAnimatorBuilder` từ clip A-001 | LẠC VIỆT studio | Độc quyền dự án (clip CC0) | 0 | `Assets/_Project/Animations/Player.controller` | IN_USE | Tham số Speed/IsGrounded/VerticalSpeed/Jump/Dodge |
| U-010 | Nhân vật người chơi M1: prefab `VN_Male_VoSi` (thân Quaternius A-003 + trang phục võ sĩ Việt T-042) + kiếm Sword A-005 đeo lưng | Mô hình | A-003, A-005, trang phục studio tự sinh (T-042) | Quaternius; LẠC VIỆT studio | CC0 + độc quyền dự án | 0 | `Assets/_Project/Prefabs/Characters/VN_Male_VoSi.prefab`, dùng trong scene `M1_Movement` | IN_USE | Thay thân trần từ T-009 nhánh `feature/T-009-costume-player` |
| U-011 | Thanh vũ khí dạng khối `PH_WeaponVisual` + vật liệu `PH_Weapon.mat` | Mesh primitive + Material | Unity built-in / studio tạo bằng code | Studio | Nội bộ | 0 | Tạo bởi `M2SceneBuilder` và `WeaponPickup.Spawn` | PLACEHOLDER | Chỉ còn dự phòng khi thiếu model vũ khí (vũ khí rơi dùng U-016) |
| U-012 | Thân bot capsule + vật liệu `PH_Bot.mat` | Mesh primitive + Material | Unity built-in / studio tạo bằng code | Studio | Nội bộ | 0 | `Scenes/Test/M2_Combat.unity` | REPLACED | Bot dùng thân nữ Quaternius (A-003) từ 2026-12-11; `PH_Bot.mat` không còn dùng |
| U-013 | Nút cảm ứng Đánh/Đỡ/Nhặt/Đổi (Knob.psd + font Inter U-006) | UI | Unity built-in | Unity | Đi kèm Unity Editor | 0 | `M2_Combat.unity` | PLACEHOLDER | mobile-ui làm lại bố cục + icon |
| U-014 | Màu báo trạng thái chiến đấu `FighterDebugVisual` | Script hiển thị | Studio | Studio | Nội bộ | 0 | `Scripts/Gameplay/FighterDebugVisual.cs` | REPLACED | Không còn gắn trong scene M2 (thay bằng animation chiến đấu U-015); file script giữ lại, chưa xóa |
| U-015 | Animator `Fighter.controller` (di chuyển M1 + combo kiếm A/B/C, đấm, đòn nặng, đỡ, phản đòn, trúng đòn, choáng, chết) | AnimatorController | Sinh bằng code `CombatAnimatorBuilder` từ clip A-001, A-002 | LẠC VIỆT studio | Độc quyền dự án (clip CC0) | 0 | `Assets/_Project/Animations/Fighter.controller` | IN_USE | Dùng cho người chơi và bot trong `M2_Combat` |
| U-016 | Vũ khí cầm tay và vũ khí rơi: Sword, Sword_2, Spear, Dagger, Dagger_2 | Mô hình | A-005 | Quaternius | CC0 | 0 | Trong scene `M2_Combat` (dựng bởi `M2SceneBuilder`) | PLACEHOLDER | Kiểu châu Âu; côn và quạt sắt tạm dùng thương/dao găm; song đao mới cầm tay phải. Thay bằng binh khí Việt |

## Studio tự tạo (tạo bằng code `Tools/artgen`, thuộc sở hữu dự án)
| ID | Tên asset | Loại | Nguồn | Tác giả | Giấy phép | Chi phí | Đường dẫn trong dự án | Trạng thái | Ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| S-001 | Bảng màu LacViet_Palette | Texture atlas 256² | `Tools/artgen/palette.py` | LẠC VIỆT studio | Độc quyền dự án | 0 đ | `Assets/_Project/Art/Generated/LacViet_Palette.png` | IN_USE | |
| S-002 | Tre: Bamboo_Clump_A/B/C, Bamboo_Single | Mô hình | `Tools/artgen/props.py` | LẠC VIỆT studio | Độc quyền dự án | 0 đ | `Assets/_Project/Art/Generated/Nature/` | IN_USE | 1k–10.7k tam giác; cần LOD (T-043) |
| S-003 | Núi đá vôi: Karst_Tower_A/B/C, Karst_Islet | Mô hình | `Tools/artgen/props.py` | LẠC VIỆT studio | Độc quyền dự án | 0 đ | `Assets/_Project/Art/Generated/Nature/` | IN_USE | Cao 14–64 m, 0.5k–0.9k tam giác |
| S-004 | Nhà ba gian, Đình (thủy đình), Cổng làng | Mô hình kiến trúc | `Tools/artgen/props.py` | LẠC VIỆT studio | Độc quyền dự án | 0 đ | `Assets/_Project/Art/Generated/Architecture/` | IN_USE | Nhà có nội thất (bàn thờ, phản), gian giữa mở để đi vào; collider do world agent thêm. Thông, cây, cỏ, đá trên bản đồ M3 dùng Quaternius Nature MegaKit (đã đăng ký) |
| S-005 | Nón lá, chum sành, giếng làng, trống đồng | Đạo cụ | `Tools/artgen/props.py` | LẠC VIỆT studio | Độc quyền dự án | 0 đ | `Assets/_Project/Art/Generated/Props/` | IN_USE | Trống đồng chỉ có vành trang trí đơn giản, không sao chép hiện vật |
| S-006 | Shader StylizedLit, StylizedWater, GradientSky | Shader HLSL URP | Viết tay | LẠC VIỆT studio | Độc quyền dự án | 0 đ | `Assets/_Project/Art/Shaders/` | IN_USE | Chưa biên dịch trong Unity (T-041) |
| S-010 | Trang phục Việt: áo giao lĩnh, áo tứ thân + yếm, váy/vạt áo, thắt lưng, khăn đóng, khăn mỏ quạ | Mesh skinned sinh bằng code trên thân A-003 | `Assets/_Project/Art/Editor/Costumes/CostumeMeshGenerator.cs` | LẠC VIỆT studio | Độc quyền dự án | 0 đ | `Assets/_Project/Art/Characters/Costumes/`, prefab `Assets/_Project/Prefabs/Characters/` | IN_USE | Tóc búi dùng `Hair_Buns` của A-003 (CC0). Màu lấy từ palette S-001 |
| S-008 | Bản đồ M3: nhà bè Cửa Vạn, chùa một cột, cầu tàu, cầu gỗ, nhà ba gian B, vòm đá Karst_Arch, ruộng lúa Rice_Patch, thuyền thúng, thuyền nan, tre LOD1 | Mô hình | `Tools/artgen/props.py` | LẠC VIỆT studio | Độc quyền dự án | 0 đ | `Assets/_Project/Art/Generated/` | IN_USE | 180–2.5k tam giác; T-061 |
| S-009 | Terrain đảo Hạ Long | Mesh sinh lúc chạy | `Assets/_Project/Scripts/World/` | LẠC VIỆT studio | Độc quyền dự án | 0 đ | `Config/World/HaLongMap.asset` | IN_USE | Không có file mesh; ADR-012 |
| S-011 | Thú hoang: hổ, trâu rừng, khỉ, rắn, boss Thuồng Luồng | Mesh skinned low-poly + hoạt ảnh thủ tục (không clip) | `Assets/_Project/Art/Editor/Beasts/BeastBuilder.cs`, `Assets/_Project/Art/Runtime/Beasts/BeastRig.cs` | LẠC VIỆT studio | Độc quyền dự án | 0 đ | `Assets/_Project/Art/Beasts/`, prefab `Assets/_Project/Prefabs/Beasts/` | IN_USE | Không tìm được gói CC0 có đủ hổ/rắn/trâu/khỉ cùng phong cách nên tự dựng. Màu palette hàng 6 |
| S-007 | Khối nền cỏ/cát trong ArtShowcase | Khối hộp | Unity primitive | — | — | 0 đ | `Assets/_Project/Scenes/Art/ArtShowcase.unity` (tạo bằng builder) | PLACEHOLDER | Thay bằng Terrain Hạ Long (M3) |
| U-020 | Thân mãnh thú ghép khối (`PH_BeastBody`, `BeastVisual`) | Khối primitive + chuyển động thủ tục | Unity primitive | — | — | 0 đ | `Scenes/Survival/SinhTu_Arena.unity` (builder) | PLACEHOLDER (chỉ còn dự phòng) | T-085: đấu trường dùng mô hình T-046; khối ghép chỉ dùng khi thú chưa có mô hình (hươu sao, không thả vào trận) và trong PlayMode test |
| U-021 | Túi đồ rơi (`PH_LootPouch`) | Khối hộp | Unity primitive | — | — | 0 đ | Sinh lúc chạy (`LootPickup.Spawn`) | PLACEHOLDER | Thay bằng túi vải/tay nải |
| U-022 | Cột sáng bến thoát hiểm (`PH_EscapeBeacon`) | Trụ trong suốt | Unity primitive | — | — | 0 đ | `SinhTu_Arena.unity` | PLACEHOLDER | Thay bằng thuyền + cột khói/đèn lồng |

## Đã xem xét, chưa đưa vào repo
| ID | Tên | Nguồn | Giấy phép | Chi phí | Trạng thái | Lý do |
|---|---|---|---|---|---|---|
| X-001 | Mixamo (animation võ thuật bổ sung) | https://www.mixamo.com | Adobe: miễn phí, dùng thương mại trong game, **không được phân phối file gốc** | 0 đ | NOT_IN_REPO | Repo Public. Chỉ dùng nếu repo chuyển Private, hoặc dùng bản đã nhúng trong build |
| X-002 | Quaternius Source packs (UAL1 Source, UAL2 Source, Base Characters Source, Nature MegaKit Source, Modular Character Outfits Fantasy) | quaternius.itch.io | CC0 1.0 | 14.99 / 14.99 / 19.99 / 14.99 / 15 USD (tối thiểu) | PENDING_APPROVAL | Xem D-007 |
| X-003 | Stylized Water 3 (Staggart Creations) | https://assetstore.unity.com/packages/vfx/shaders/stylized-water-3-287769 | Unity Asset Store EULA | 50 USD | PENDING_APPROVAL | Chỉ cần nếu shader nước tự viết không đạt; không commit khi repo Public |
| X-004 | POLYGON Samurai Empire (Synty) | https://syntystore.com/products/polygon-samurai-empire | Synty EULA | 199.99 USD (đang hết hàng trên Synty Store) | REJECTED | Phong cách Nhật, trái quy tắc "không trộn trang phục/kiến trúc Nhật"; đắt |

## Đồ họa giao diện và mặt đất tự vẽ (T-090, T-091)
| ID | Tên | Loại | Nguồn | Tác giả | Giấy phép | Chi phí | Vị trí | Trạng thái | Ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| S-012 | Bộ UI: khung nút viền đồng, nút Đánh sơn mài, 13 icon (đánh, đỡ, nhảy, né, chạy, nhặt, đổi, cài đặt, đóng, tim, thể lực, khí, đồng hồ), joystick, khung bảng/thanh/đồng hồ, viền đỏ sát thương, tia lửa | PNG (sprite) | `Tools/uigen/ui_sprites.py` | LẠC VIỆT studio | Độc quyền dự án | 0 đ | `Assets/_Project/Art/UI/Resources/LacVietUI/` | IN_USE | Vẽ thủ tục, siêu lấy mẫu 4x |
| S-013 | Texture đất: cỏ, đất, đường mòn, đá vôi, detail + mask đường mòn đấu trường | PNG 512 lặp liền mạch | `Tools/uigen/ground_textures.py` | LẠC VIỆT studio | Độc quyền dự án | 0 đ | `Assets/_Project/Art/Textures/Ground/` | IN_USE | Dùng bởi `LacViet/StylizedGround` |
