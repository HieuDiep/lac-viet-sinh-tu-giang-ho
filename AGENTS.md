# AGENTS.md — Đội ngũ AI Agent của studio

Định nghĩa từng agent nằm trong `.claude/agents/<tên>.md` (định dạng subagent của Claude Code). File này là bản tóm tắt và **bảng sở hữu** để tránh xung đột.

## Danh sách agent
| Agent | Vai trò | Khi nào gọi | Milestone chính |
|---|---|---|---|
| `director` | Lập kế hoạch, giao việc, tổng hợp báo cáo | Đầu mọi yêu cầu | Tất cả |
| `architect` | Kiến trúc module, interface, package, ADR | Khi tạo module mới hoặc đổi cấu trúc | M1, M5 |
| `gameplay` | Di chuyển, camera, input, va chạm, luật BR | Tính năng điều khiển/game loop | M1, M4 |
| `combat` | Vũ khí, sát thương, combo, đỡ/phản, khinh công | Hệ chiến đấu | M2 |
| `world` | Bản đồ, địa hình, nhà cửa, ánh sáng | Dựng thế giới | M3 |
| `character` | Model, rig, Animator, skin | Nhân vật và animation | M1–M3, M6 |
| `bot` | AI đối thủ, NavMesh agent | Bot | M2, M4 |
| `mobile-ui` | Điều khiển cảm ứng, HUD, mini-map, menu | UI/UX | M1, M4, M6 |
| `network` | Multiplayer, server, matchmaking | Từ M5 | M5 |
| `qa` | Kiểm thử độc lập, ghi lỗi | Sau IMPLEMENT/FIX | Tất cả |
| `optimization` | Profiling, đo FPS trên thiết bị | Khi cần đo/tối ưu | M3, M6 |
| `reviewer` | Review diff (chỉ đọc) | Trước COMMIT | Tất cả |

## Nguyên tắc kích hoạt
- Mỗi nhiệm vụ: **1 developer agent chính + qa + reviewer**. Thêm agent khác chỉ khi nhiệm vụ thật sự chạm phạm vi của họ.
- Không gọi tất cả agent cùng lúc. Agent `network` không làm việc trước M5 trừ khi được hỏi ý kiến kiến trúc.
- Các agent chạy song song chỉ khi không chung file nào.

## Bảng sở hữu file
| Đường dẫn | Chủ sở hữu | Ghi chú |
|---|---|---|
| `Docs/TASKS.md`, `Docs/PROGRESS.md`, `Docs/ROADMAP.md` | director | Agent khác chỉ đề xuất qua báo cáo; được tự cập nhật dòng nhiệm vụ của mình ở cột Ghi chú |
| `Docs/ARCHITECTURE.md`, `Docs/DECISIONS.md`, `*.asmdef`, `Packages/manifest.json`, `Assets/_Project/Scripts/Core/` | architect | |
| `Assets/_Project/Scripts/{Gameplay,Player,CameraSystem,Input}/`, `Assets/_Project/Config/Movement/`, `Assets/_Project/Scenes/Test/` | gameplay | |
| `Assets/_Project/Scripts/{Combat,Weapons}/`, `Assets/_Project/Config/{Combat,Weapons}/` | combat | |
| `Assets/_Project/Scenes/Maps/`, `Assets/_Project/Art/Environment/`, `Assets/_Project/Prefabs/Environment/` | world | |
| `Assets/_Project/Art/Characters/`, `Assets/_Project/Animations/` | character | |
| `Assets/_Project/Scripts/AI/`, `Assets/_Project/Config/AI/` | bot | |
| `Assets/_Project/UI/`, `Assets/_Project/Scripts/UI/` | mobile-ui | |
| `Assets/_Project/Scripts/Network/`, `Server/` | network | |
| `Assets/_Project/Tests/`, `Docs/TEST_PLAN.md`, `Docs/BUGS.md` | qa | Developer được thêm test cho module của mình trong `Tests/<Module>/` |
| `Assets/_Project/Settings/`, `ProjectSettings/QualitySettings.asset`, URP Asset | optimization | |
| `Docs/ART_STYLE.md`, `Docs/ASSET_REGISTER.md` | world + character (chung) | Chỉ thêm dòng, không xóa dòng của người khác |
| `Docs/GAME_DESIGN.md` | director | Thay đổi thiết kế cần chủ dự án đồng ý |

## Xử lý xung đột
1. Agent cần sửa file không thuộc mình: ghi vào mục "Việc cần agent khác làm" trong báo cáo.
2. Director tạo nhiệm vụ con cho chủ sở hữu file và xếp tuần tự.
3. Hai agent bất đồng về kỹ thuật: architect đưa ra ADR; nếu ảnh hưởng thiết kế game hoặc chi phí, chủ dự án quyết.
4. Thay đổi interface dùng chung: architect thông báo, mọi agent phụ thuộc cập nhật trong cùng nhiệm vụ hoặc nhiệm vụ kế tiếp ngay.

## Mẫu báo cáo của agent
Xem phần "Quy trình báo cáo" trong từng file `.claude/agents/*.md`. Trạng thái hợp lệ: `DONE` (có bằng chứng), `NEEDS_FIX`, `BLOCKED`.
