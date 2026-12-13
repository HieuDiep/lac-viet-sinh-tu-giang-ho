# DECISIONS (ADR)

Chủ sở hữu: architect (kỹ thuật), director (quy trình). Trạng thái: `PROPOSED`, `ACCEPTED`, `SUPERSEDED`, `REJECTED`.

## Chờ chủ dự án phê duyệt
| ID | Nội dung | Đề xuất |
|---|---|---|
| D-007 | Mua (tùy chọn) bản Source của Quaternius để có thêm animation võ thuật, 6 thân nhân vật, 20 kiểu tóc, 12 bộ trang phục, shader gió: UAL2 Source 14.99 USD, Universal Base Characters Source 19.99 USD, Modular Character Outfits Fantasy 15 USD (tổng ~50 USD). Đều CC0, cùng phong cách với asset đang dùng | Nên mua khi bắt đầu M2/T-042; chưa cần cho M1. Stylized Water 3 (50 USD) chỉ mua nếu shader nước tự viết không đạt |

## Đã duyệt ngày 2026-12-11 (chủ dự án: "đồng ý hết")
| ID | Nội dung | Kết quả |
|---|---|---|
| D-001 | Phiên bản Unity | Dùng Unity 6 bản đang cài trên máy (6000.1.8f1), xác nhận lại ở T-001 |
| D-002 | Thiết bị Android đo FPS | Dùng máy Android chủ dự án có sẵn; ghi tên máy khi đo |
| D-003 | Placeholder M1 | Asset miễn phí có giấy phép thương mại (Unity Starter Assets, Mixamo); kiểm tra điều khoản và ghi ASSET_REGISTER |
| D-004 | Framework mạng | Vẫn chốt ở M5, kèm ước tính chi phí (chi phí phát sinh vẫn phải hỏi lại) |
| D-005 | iOS | Hoãn tới khi có Mac (ADR-007) |
| D-006 | Công nghệ bản Web | Unity Web build (ADR-008 ACCEPTED). Không làm blockchain/NFT |

## Đã chốt
### ADR-070: Multiplayer M5 — Netcode for GameObjects + Unity Multiplayer Services (Relay/Lobby), server-authoritative — ACCEPTED (2026-12-11)
Bối cảnh: chủ dự án yêu cầu "cho đa người chơi" (2026-12-11), thay thế thứ tự ở ADR-010 (M5 không còn hoãn). Ràng buộc: chạy được Android + Web (Web không mở được socket UDP), không tốn tiền, không multiplayer giả, server quyết định chiến đấu.
Quyết định:
- Thư viện: Netcode for GameObjects 2.9.x + Unity Transport (gói miễn phí của Unity, cùng engine, có WebSocket cho Web).
- Kết nối qua internet: Unity Multiplayer Services 2.2 (sessions = Lobby + Relay). "Tìm trận nhanh" = Lobby Quick Join (vào phòng còn chỗ, không có thì tạo), "Tạo phòng riêng" + mã phòng. Relay tự chọn DTLS trên PC/Android và WSS trên Web, nên Web và Android chơi chung một phòng. Gói miễn phí; dự án chưa khai báo thanh toán nên vượt hạn mức thì dịch vụ bị chặn, không phát sinh tiền.
- Mô hình quyền: server-authoritative. Client chỉ gửi input (`NetInputFrame`, 30 lần/giây, gói không tin cậy, nút bấm gửi dạng bộ đếm nên mất gói không mất phím). Server chạy nguyên `CharacterMotor`, `Fighter`, khinh công, combo, đỡ/phản đòn; vị trí qua `NetworkTransform`, animation qua `NetworkAnimator`, máu/thể lực/vũ khí/điểm qua `NetworkVariable`. Client không tự đặt vị trí, máu hay đòn trúng.
- Chủ phòng (host) là server trong trận qua internet (player-hosted qua Relay). Bản Windows chạy được làm máy chủ riêng (`-batchmode -nographics -mpMode server`) qua UDP trực tiếp cho LAN/kiểm thử. Máy chủ riêng trên internet (thuê máy) để sau, cần chủ dự án duyệt chi phí.
- Code ở module riêng `LacViet.Network`; chỉ đọc API công khai của M1/M2, không sửa file M1/M2. Scene `MP_Arena` dựng bằng `MPSceneBuilder` từ arena M2.
Lựa chọn khác: Mirror/Fish-Net (cần tự lo relay/NAT cho Web), Photon (gói free 20 CCU nhưng trả phí khi lớn và khóa vào dịch vụ ngoài), Netcode for Entities (phải viết lại gameplay sang ECS).
Hệ quả: chưa có client-side prediction: người chơi không phải chủ phòng thấy nhân vật mình trễ khoảng 1 RTT (T-076). Cần liên kết dự án với Unity Cloud (một lần, chủ dự án đăng nhập). Host rời phòng thì trận kết thúc (chưa chuyển host).
Người quyết: Claude theo ủy quyền toàn bộ của chủ dự án.


### ADR-001: Dùng Unity URP cho iOS/Android — ACCEPTED (2026-12-10)
Yêu cầu của chủ dự án. URP phù hợp mobile.

### ADR-002: Quy trình PLAN→COMMIT, tối đa 5 vòng sửa, không auto-merge main — ACCEPTED (2026-12-10)
Mọi nhiệm vụ đi qua nhánh tính năng và pull request; chủ dự án merge.

### ADR-003: Thông số cân bằng trong ScriptableObject — ACCEPTED (2026-12-10)
Cho phép chỉnh không sửa code và chuẩn bị dữ liệu dùng chung với server.

### ADR-004: Nhân vật dùng CharacterController + motor tự viết — ACCEPTED (2026-12-11)
Lý do: collision ổn định, bước bậc và dốc có sẵn, dễ dự đoán cho mạng hơn Rigidbody. Thay thế: Rigidbody kinematic. Chốt ở T-003.

### ADR-005: Input System + Cinemachine — ACCEPTED (2026-12-11)
Một Input Actions asset cho bàn phím/chuột/gamepad/cảm ứng; Cinemachine cho camera có xử lý va chạm. Cả hai miễn phí.

### ADR-006: Repo GitHub `HieuDiep/lac-viet-sinh-tu-giang-ho`, Git LFS cho asset nhị phân — ACCEPTED (2026-12-10)
Repo do chủ dự án tạo. Lưu ý: repo hiện đang ở chế độ **Public**; nếu muốn giữ mã nguồn và asset kín, chủ dự án chuyển sang Private trong Settings của repo.

### ADR-007: Ưu tiên nền tảng Android + Web trước, iOS sau — ACCEPTED (2026-12-10)
Bối cảnh: build iOS bắt buộc có máy Mac + Xcode, hiện chưa có. Chủ dự án yêu cầu làm Android và Web trước.
Quyết định: mọi milestone kiểm thử trên Editor (Windows), Android và Web build. iOS chuyển sang M6, khi có Mac.
Hệ quả: input cảm ứng vẫn thiết kế chung cho mobile; Web cần thêm hồ sơ chất lượng riêng (bộ nhớ, kích thước tải, không có đa luồng đầy đủ).
Môi trường đã kiểm tra: các dự án Unity cũ trên máy dùng Unity 6000.1.8f1 với URP.

### ADR-008: Bản Web build từ Unity hay dùng thư viện web 3D riêng — ACCEPTED: Unity Web build (2026-12-11)
Lựa chọn:
1. **Unity Web build (WebGL2, WebGPU thử nghiệm)** — một codebase cho Android + Web, giữ toàn bộ agent/quy trình. Nhược: tải lần đầu lớn (cần nén Brotli, tách Addressables), hiệu năng thấp hơn native, trình duyệt mobile hạn chế bộ nhớ.
2. **Viết riêng bằng three.js / Babylon.js / PlayCanvas** — nhẹ, tải nhanh, hợp web. Nhược: phải viết lại toàn bộ gameplay, combat, bot; hai codebase; multiplayer server-authoritative phải làm lại.
3. **Web3 (blockchain, ví, NFT)** — không thuộc công nghệ hiển thị; liên quan pháp lý, phí giao dịch, rủi ro lừa đảo. Chỉ cân nhắc khi chủ dự án xác nhận đây là ý muốn và duyệt riêng.
Đề xuất: Lựa chọn 1. Tạo nhiệm vụ thử nghiệm build Web sớm ở M1 (T-012) để đo kích thước tải và FPS trình duyệt thật trước khi chốt.

### ADR-009: Camera người thứ ba tự viết thay cho Cinemachine (M1) — ACCEPTED (2026-12-11)
Bối cảnh: ADR-005 đề xuất Cinemachine. Khi làm T-006 cần camera chống xuyên tường kiểm thử được bằng PlayMode test xác định (bước thời gian cố định), và bản Web cần nhẹ.
Quyết định: phần camera của ADR-005 được thay bằng `ThirdPersonCamera` tự viết (`LacViet.CameraSystem`). Camera xoay 360°, giới hạn góc dọc, sphere-cast kéo camera lại gần khi bị che, kiểm tra chồng lấn sau cùng. Mọi thông số nằm trong `CameraConfig`. Input System trong ADR-005 giữ nguyên.
Lựa chọn khác: Cinemachine 3 (Deoccluder/ThirdPersonFollow). Có thể chuyển sang sau nếu cần blend nhiều camera (cutscene, spectator); interface đầu vào (`IInputSource.Look`) không đổi.
Hệ quả: bớt một package; test camera chạy không cần frame thật (`Tick(look, dt)`).
Người quyết: Claude theo ủy quyền toàn bộ của chủ dự án ngày 2026-12-11.

### ADR-010: Làm bản offline chơi với bot trước, multiplayer sau — ACCEPTED (2026-12-11)
Bối cảnh: chủ dự án yêu cầu "làm bản chơi với bot trước".
Quyết định: ưu tiên M1 → M4 (1 người + 15 bot, offline), phát hành thử trên Web và Android để đo giữ chân người chơi. M5 (multiplayer, server) hoãn tới khi có số liệu từ bản thử.
Hệ quả: vẫn giữ nguyên tắc ở ARCHITECTURE mục 8 (logic thuần C#, input tách hiển thị) để sau này chuyển lên server không phải viết lại. Bot dùng chung `IInputSource` với người chơi. Không triển khai server, không phát sinh chi phí hạ tầng trong giai đoạn này.

### ADR-011: Module Core và input hành động tách riêng cho M2 — ACCEPTED (2026-12-10)
Bối cảnh: M2 cần chiến đấu dùng chung cho người chơi và bot, không làm vỡ code M1 đang được thread khác hoàn thiện.
Quyết định:
- Tạo `LacViet.Core` (interface thuần): `IDamageable`, `DamageInfo`/`DamageResult`, `IActionInputSource` (đánh, đòn nặng, đỡ, nhặt, đổi, giữ nhảy, hướng ngắm), `IMotorState`, `IAerialMotor`.
- Không mở rộng `IInputSource` của M1; input chiến đấu là interface riêng. Bot cài cả hai interface.
- Combat không tham chiếu Player. `LacViet.Gameplay` là lớp nối (`CombatCharacter`, `CombatInputGate` bọc input di chuyển, adapter motor).
- Chỉ sửa M1 ở 1 chỗ: hook khinh công trong `CharacterMotor` (thêm, không đổi hành vi).
- Bot M2 lái thẳng + dò vật cản (spherecast) + xử lý kẹt; NavMesh khi có bản đồ M3 (T-028).
Lựa chọn khác: thêm trường vào `IInputSource` (đụng file M1 và mọi nơi cài nó); để Combat gọi thẳng `CharacterMotor` (khóa logic chiến đấu vào Unity/Player, khó đưa lên server).
Hệ quả: thêm 1 lớp nối nhỏ; logic chiến đấu và bot test được ngoài Unity.
Người quyết: Claude theo ủy quyền toàn bộ của chủ dự án.

### ADR-012: Bản đồ Hạ Long sinh bằng code, terrain low-poly tự dựng — ACCEPTED (2026-12-11)
Bối cảnh: chủ dự án muốn "bản đồ rộng để đi khám phá" và "nhiều địa danh"; game chạy Android tầm trung và Web; phong cách flat-shaded (ADR-011).
Quyết định:
- Đảo ~1 km (vùng địa hình 1.28 km × 1.28 km, ô 4 m, 100 chunk × 2048 tam giác = 205k tam giác, chỉ chunk trong tầm nhìn được vẽ). Không dùng Unity Terrain (shading mượt, texture splat, nặng hơn cho Web; khó đạt flat-shaded).
- Hàm độ cao C# thuần (`HaLongHeightField`) + bố trí xác định theo seed (`HaLongLayout`): test được ngoài Unity, dùng lại cho server/mini-map.
- Terrain **sinh lúc load** (`HaLongTerrain`), không lưu mesh vào scene/asset: scene và bản Web nhỏ; đổi bản đồ chỉ cần sửa `Config/World/HaLongMap.asset`.
- Nước là một mặt phẳng ở cao độ 0; suối và hồ là chỗ đất khoét dưới 0. Quanh đảo là vùng nước nông lội được (sâu 1.1 m) tới tường biên vô hình (bán kính 560 m); ngoài đó là vịnh sâu và núi đá vôi trang trí.
- 12 địa danh (làng cổ, rừng tre, ruộng bậc thang, Đỉnh Bài Thơ, Hang Xuyên Thủy, chùa Liên Trì, làng chài Cửa Vạn, Bãi Ti Tốp, Hòn Gà Chọi, Hòn Trống Mái, Đồi Thông Gò Nam, Miếu Sơn Thần); tên hiện khi người chơi tới.
Lựa chọn khác: Unity Terrain + splat map; mesh terrain lưu thành asset (tăng dung lượng repo/Web vài MB).
Hệ quả: tải scene tốn thêm thời gian sinh terrain + cook collider (đo trên máy thật ở T-066); bơi chưa có (lội nước nông). Người quyết: Claude theo ủy quyền của chủ dự án.

### ADR-013: Chế độ "Sinh Tử" một mạng + lò rèn + mãnh thú làm vòng chơi chính bản offline — ACCEPTED (2026-12-11)
Bối cảnh: chủ dự án yêu cầu rèn vũ khí, nâng cấp, chơi một mạng "chết là về mo", thêm quái thú farm kinh nghiệm và hỏi cách giữ chân người chơi.
Quyết định:
- Vòng chơi sinh tồn + thoát hiểm (GAME_DESIGN §11): lò rèn giữa các trận, trận một mạng có thuyền thoát hiểm, chết là xóa cả đời; chỉ bí kíp rèn và kỷ lục còn lại (truyền thừa).
- Module mới, không sửa code M1/M2: `LacViet.Progression` (logic thuần + config: `ProgressionService`, `ProgressionConfig`, lưu `PlayerPrefs` JSON), `LacViet.Beasts` (`BeastBrain` thuần, `BeastController` cài `IInputSource`/`IActionInputSource` như bot, `BeastConfig`), `LacViet.Survival` (glue trận, UI dựng bằng code). Scene `SinhTu_Arena` là bản sao M2 arena (bỏ `ArenaRespawner`), `M2_Combat.unity` giữ nguyên.
- Tài năng và binh khí rèn áp vào người chơi bằng bản sao runtime của `CombatConfig`/`WeaponConfig`; combat không biết gì về lò rèn.
- Trạng thái "đang trong trận" được lưu trước khi vào trận: thoát app giữa trận = tử trận (`abandonCountsAsDeath`).
- Không pay-to-win, không bán mạng/hồi đồ (GAME_DESIGN §9, §11).
Lựa chọn khác: giữ đồ trong kho khi chết (chỉ mất đồ mang theo) — nhẹ tay hơn nhưng trái yêu cầu "về mo"; có thể bật lại sau bằng số liệu giữ chân người chơi. Lưu bằng file JSON trong `persistentDataPath` — bỏ vì Web cần đồng bộ IndexedDB thủ công.
Hệ quả: Build Settings mở đầu bằng `LoRen_Hub`. Lưu trên máy (offline); khi có server (M5) phải chuyển save lên server để chống sửa save. Hình mãnh thú tạm là placeholder.
Người quyết: Claude theo ủy quyền toàn bộ của chủ dự án.

## Mẫu ADR
```
### ADR-xxx: <tiêu đề> — <trạng thái> (<ngày>)
Bối cảnh:
Quyết định:
Lựa chọn khác đã cân nhắc:
Hệ quả:
```

### ADR-011: Hướng mỹ thuật "Hạ Long nắng chiều" — stylized low-poly, palette dùng chung, toon mềm — ACCEPTED (2026-12-10)
Bối cảnh: chủ dự án yêu cầu đồ họa đẹp để giữ người chơi; game chạy Android tầm trung và Web (WebGL), máy dev chỉ có Intel HD 620; không mua asset khi chưa duyệt.
Quyết định: bỏ hướng "bán tả thực" cũ, chuyển sang low-poly cách điệu flat-shaded, một texture bảng màu cho mọi đạo cụ tự dựng, shader `LacViet/StylizedLit` (ramp mềm + rim + gió), nước `LacViet/StylizedWater`, trời `LacViet/GradientSky`, hậu kỳ 2 mức (High/Low). Asset bên thứ ba ưu tiên CC0 cùng phong cách (Quaternius). Kiến trúc, núi đá vôi, tre, đạo cụ Việt tự dựng bằng code (`Tools/artgen`) để không phụ thuộc asset nước ngoài.
Hệ quả: chi phí asset 0 đ; ít draw call (một material cho toàn bộ đạo cụ palette); dễ đổi màu cả thế giới. Đánh đổi: không có độ chi tiết tả thực; trang phục và binh khí Việt còn phải tự dựng (T-042, M2). Người quyết định: Claude (chủ dự án giao toàn quyền ngày 2026-12-11).
