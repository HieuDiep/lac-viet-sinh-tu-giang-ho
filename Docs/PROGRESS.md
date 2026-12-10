# PROGRESS

Chủ sở hữu: director. Ghi theo phiên, mới nhất ở trên. Chỉ ghi điều đã kiểm chứng; điều chưa kiểm chứng ghi rõ "chưa kiểm tra".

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
