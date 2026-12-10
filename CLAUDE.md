# CLAUDE.md — Bộ nhớ chính của dự án LẠC VIỆT: SINH TỬ GIANG HỒ

File này được Claude Code đọc tự động ở đầu mỗi phiên. Mọi agent phải đọc file này trước tiên.

## Dự án
- Game 3D Battle Royale kiếm hiệp, bối cảnh văn hóa, kiến trúc, địa danh Việt Nam (Hạ Long, làng cổ, rừng tre).
- Engine: Unity (URP), C#. Nền tảng: Android và Web trước, iOS sau khi có máy Mac (ADR-007); PC (bàn phím/chuột) chỉ để phát triển và kiểm thử.
- Chủ dự án: Anh Hiếu. Ngôn ngữ làm việc và báo cáo: tiếng Việt. Code, tên biến, commit message: tiếng Anh.

## Nguồn sự thật (không dựa vào lịch sử hội thoại)
| Câu hỏi | Xem file |
|---|---|
| Game là gì, luật chơi, cảm giác | `Docs/GAME_DESIGN.md` |
| Cấu trúc code, module, ngân sách hiệu năng | `Docs/ARCHITECTURE.md` |
| Milestone và phạm vi | `Docs/ROADMAP.md` |
| Đang làm gì, ai làm | `Docs/TASKS.md` |
| Đã làm được gì, bằng chứng | `Docs/PROGRESS.md` |
| Lỗi đang mở | `Docs/BUGS.md` |
| Quyết định đã chốt, việc chờ duyệt | `Docs/DECISIONS.md` |
| Cách kiểm thử | `Docs/TEST_PLAN.md` |
| Phong cách hình ảnh | `Docs/ART_STYLE.md` |
| Nguồn gốc, giấy phép asset | `Docs/ASSET_REGISTER.md` |
| Danh sách agent, quyền sở hữu file | `AGENTS.md` |

Mọi thay đổi quan trọng phải được ghi lại vào file tương ứng trong cùng commit.

## Quy trình bắt buộc cho mọi nhiệm vụ
```
PLAN → ASSIGN → IMPLEMENT → COMPILE → TEST → REVIEW → FIX → RETEST → BUILD → COMMIT
```
1. **PLAN** (director): tạo `T-xxx` trong `Docs/TASKS.md` với tiêu chí chấp nhận đo được.
2. **ASSIGN** (director): chọn đúng 1 developer agent chính. Chỉ gọi agent cần thiết.
3. **IMPLEMENT** (developer): làm trên nhánh `feature/T-xxx-<mo-ta>`.
4. **COMPILE**: Unity biên dịch sạch (batchmode hoặc Editor), không lỗi Console.
5. **TEST** (qa): chạy EditMode + PlayMode test và kiểm thử thủ công theo `Docs/TEST_PLAN.md`.
6. **REVIEW** (reviewer): đọc diff, APPROVE hoặc REQUEST_CHANGES.
7. **FIX** (developer): sửa theo QA/Reviewer. Mỗi lần quay lại bước 3 là một vòng.
8. **RETEST** (qa): chạy lại test liên quan.
9. **BUILD**: build Android và Web (iOS khi có máy Mac) khi nhiệm vụ chạm tới runtime trên thiết bị.
10. **COMMIT**: commit lên nhánh tính năng, mở pull request. **Không bao giờ tự merge vào `main`.** Chủ dự án duyệt và merge.

### Giới hạn
- **Tối đa 5 vòng sửa lỗi** cho một nhiệm vụ. Vòng 5 thất bại: dừng, ghi blocker vào `Docs/BUGS.md`, báo chủ dự án.
- Chỉ đánh dấu DONE khi có **bằng chứng kiểm thử** (file kết quả test, log, ảnh chụp, video).
- **Không xóa hoặc sửa test** chỉ để test qua.

## Việc cần phê duyệt của chủ dự án (ghi vào `Docs/DECISIONS.md` mục "Chờ duyệt")
- Xóa tài nguyên, asset, scene, hoặc lịch sử git.
- Mua asset, dùng dịch vụ hoặc gói có tính phí (kể cả gói free có thể phát sinh phí), triển khai máy chủ trả phí.
- Merge vào `main`.
- Chọn framework mạng, thay đổi engine/pipeline.

## Tiêu chuẩn chất lượng
- Không dùng hình khối sơ sài làm đồ họa chính thức. Placeholder được phép khi kiểm thử, phải ghi `PLACEHOLDER` trong `Docs/ASSET_REGISTER.md` và thay trước khi phát hành.
- Không nút bấm giả. Không multiplayer giả. Tính năng chưa có thì ẩn.
- Không để nhân vật xuyên tường; không để camera mất kiểm soát; không để bot đứng yên vô lý.
- Thông số cân bằng đặt trong ScriptableObject (`Assets/_Project/Config/`), không hardcode trong logic.
- Module độc lập, giao tiếp qua interface/event; logic chiến đấu tách khỏi MonoBehaviour để chạy được trên server.
- Ưu tiên mobile: điều khiển cảm ứng, safe area, ngân sách hiệu năng.
- Mục tiêu 30 FPS ổn định trên thiết bị tầm trung đã chọn, sau đó 60 FPS. **Không tự tuyên bố FPS khi chưa đo trên thiết bị thật.**

## Quy ước kỹ thuật
- Mọi asset của dự án nằm dưới `Assets/_Project/`. Asset bên thứ ba để trong `Assets/ThirdParty/<Tên>/`.
- Namespace: `LacViet.<Module>` (ví dụ `LacViet.Gameplay`, `LacViet.Combat`).
- Mỗi module có Assembly Definition riêng (xem `Docs/ARCHITECTURE.md`).
- Không dùng `GameObject.Find`/`FindObjectOfType` trong Update. Không cấp phát bộ nhớ mỗi frame trong code nóng.
- Commit message: `T-xxx: <imperative summary>`.

## Lệnh thường dùng (Windows, chỉnh đường dẫn Unity theo máy)
```powershell
# Chạy EditMode test
& "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs\editmode.xml -logFile Logs\editmode.log
# Chạy PlayMode test
& "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Logs\playmode.xml -logFile Logs\playmode.log
```

## Báo cáo cuối mỗi phiên (Director soạn)
1. Nhiệm vụ đã hoàn thành
2. Agent đã sử dụng
3. File đã tạo hoặc thay đổi
4. Lỗi đã phát hiện
5. Lỗi đã sửa
6. Kết quả kiểm thử thực tế (kèm đường dẫn bằng chứng)
7. Chức năng chưa hoàn thành
8. Git commit / pull request
9. Hướng dẫn mở và chơi thử
10. Nhiệm vụ tiếp theo
11. Quyết định cần chủ dự án phê duyệt
