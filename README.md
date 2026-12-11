# LẠC VIỆT: SINH TỬ GIANG HỒ

Game 3D Battle Royale kiếm hiệp lấy cảm hứng từ thể loại battle royale trên mobile, kết hợp võ thuật, kiến trúc, địa danh và văn hóa Việt Nam. Nền tảng: Android và Web trước, iOS sau. Engine: Unity (URP).

> Trạng thái: **Khởi tạo**. Repo hiện chứa hệ thống AI Agent Studio và bộ tài liệu dự án. Dự án Unity cho Milestone 1 chưa được tạo trong repo này (xem `Docs/PROGRESS.md`).

## Cấu trúc
```
.claude/agents/     12 subagent của studio (director, architect, gameplay, ...)
CLAUDE.md           Bộ nhớ chính, quy trình và tiêu chuẩn bắt buộc
AGENTS.md           Danh sách agent và bảng sở hữu file
Tools/              Script kiểm tra (validate_agents.py)
Docs/               Thiết kế, kiến trúc, lộ trình, nhiệm vụ, lỗi, tiến độ, ...
Assets/ Packages/ ProjectSettings/   (sẽ có khi tạo dự án Unity ở M1)
```

## Yêu cầu môi trường (dự kiến, sẽ xác nhận ở nhiệm vụ T-001)
- Windows 10/11 x64 (máy phát triển hiện tại), Unity Hub + Unity 6 (máy hiện có 6000.1.8f1) (phiên bản cụ thể chốt trong `Docs/DECISIONS.md`).
- Module: Android Build Support (OpenJDK, Android SDK & NDK), Web Build Support. iOS Build Support cần máy Mac + Xcode (làm sau).
- Git, Git LFS (cho asset nhị phân).
- Claude Code để chạy các agent.

## Bắt đầu
1. Clone repo, mở bằng Unity Hub (sau khi M1 tạo dự án).
2. Mở scene `Assets/_Project/Scenes/Test/M1_Movement.unity` (sẽ có ở M1) và nhấn Play.
3. Điều khiển PC: WASD/mũi tên di chuyển, click vào màn hình để khóa chuột rồi rê chuột xoay camera (Esc để nhả chuột), Space nhảy, Shift giữ để chạy nhanh, Ctrl hoặc Q né. Gamepad: cần trái/phải, A nhảy, B né, bấm cần trái để chạy. Mobile: joystick nổi nửa trái (đẩy hết cỡ là chạy nhanh), vuốt nửa phải để xoay camera, nút Nhảy/Né/Chạy.
4. Nếu scene chưa có hoặc muốn dựng lại: menu **LacViet → Build M1 Movement Scene**. Để thử điều khiển cảm ứng trên PC: bật `forceTouchControls` trong `Assets/_Project/Config/Movement/PlayerInput.asset` hoặc dùng Device Simulator.

## Làm việc với agent
Trong Claude Code tại thư mục repo:
```
> Dùng agent director lập kế hoạch cho Milestone 1
```
Quy trình: PLAN → ASSIGN → IMPLEMENT → COMPILE → TEST → REVIEW → FIX → RETEST → BUILD → COMMIT. Chi tiết trong `CLAUDE.md`.

## Quy tắc nhánh
- `main` chỉ nhận thay đổi đã kiểm thử, do chủ dự án merge.
- Mỗi nhiệm vụ một nhánh `feature/T-xxx-<mo-ta>` và một pull request.
