# DECISIONS (ADR)

Chủ sở hữu: architect (kỹ thuật), director (quy trình). Trạng thái: `PROPOSED`, `ACCEPTED`, `SUPERSEDED`, `REJECTED`.

## Chờ chủ dự án phê duyệt
| ID | Nội dung | Đề xuất | Ghi chú |
|---|---|---|---|
| D-001 | Phiên bản Unity | Unity 6 LTS mới nhất đã cài trên máy | Chốt sau T-001 |
| D-002 | Thiết bị Android tầm trung dùng để đo FPS | Chủ dự án chọn máy có sẵn | Cần để đo hiệu năng thật |
| D-003 | Nguồn nhân vật/animation placeholder cho M1 | Asset miễn phí có giấy phép thương mại (ví dụ Starter Assets của Unity, Mixamo) | Kiểm tra điều khoản trước khi dùng |
| D-004 | Framework mạng (M5) | Quyết định ở M5 | Kèm ước tính chi phí hạ tầng |
| D-005 | Build iOS | Cần máy Mac + Xcode + tài khoản Apple Developer (có phí) | Hoãn: chủ dự án ưu tiên Android + Web trước (ADR-007) |
| D-006 | Công nghệ cho bản Web | Đề xuất: build Web từ cùng dự án Unity (WebGL2, thử WebGPU), không viết lại bằng thư viện web 3D riêng | Chủ dự án muốn cân nhắc thư viện web (three.js, Babylon.js, PlayCanvas...) và "web3"; xem ADR-008. Nếu "web3" nghĩa là blockchain/NFT thì là quyết định riêng, cần duyệt |

## Đã chốt

### ADR-001: Dùng Unity URP cho iOS/Android — ACCEPTED (2026-12-10)
Yêu cầu của chủ dự án. URP phù hợp mobile.

### ADR-002: Quy trình PLAN→COMMIT, tối đa 5 vòng sửa, không auto-merge main — ACCEPTED (2026-12-10)
Mọi nhiệm vụ đi qua nhánh tính năng và pull request; chủ dự án merge.

### ADR-003: Thông số cân bằng trong ScriptableObject — ACCEPTED (2026-12-10)
Cho phép chỉnh không sửa code và chuẩn bị dữ liệu dùng chung với server.

### ADR-004: Nhân vật dùng CharacterController + motor tự viết — PROPOSED
Lý do: collision ổn định, bước bậc và dốc có sẵn, dễ dự đoán cho mạng hơn Rigidbody. Thay thế: Rigidbody kinematic. Chốt ở T-003.

### ADR-005: Input System + Cinemachine — PROPOSED
Một Input Actions asset cho bàn phím/chuột/gamepad/cảm ứng; Cinemachine cho camera có xử lý va chạm. Cả hai miễn phí.

### ADR-006: Repo GitHub `HieuDiep/lac-viet-sinh-tu-giang-ho`, Git LFS cho asset nhị phân — ACCEPTED (2026-12-10)
Repo do chủ dự án tạo. Lưu ý: repo hiện đang ở chế độ **Public**; nếu muốn giữ mã nguồn và asset kín, chủ dự án chuyển sang Private trong Settings của repo.

### ADR-007: Ưu tiên nền tảng Android + Web trước, iOS sau — ACCEPTED (2026-12-10)
Bối cảnh: build iOS bắt buộc có máy Mac + Xcode, hiện chưa có. Chủ dự án yêu cầu làm Android và Web trước.
Quyết định: mọi milestone kiểm thử trên Editor (Windows), Android và Web build. iOS chuyển sang M6, khi có Mac.
Hệ quả: input cảm ứng vẫn thiết kế chung cho mobile; Web cần thêm hồ sơ chất lượng riêng (bộ nhớ, kích thước tải, không có đa luồng đầy đủ).
Môi trường đã kiểm tra: các dự án Unity cũ trên máy dùng Unity 6000.1.8f1 với URP.

### ADR-008: Bản Web build từ Unity hay dùng thư viện web 3D riêng — PROPOSED
Lựa chọn:
1. **Unity Web build (WebGL2, WebGPU thử nghiệm)** — một codebase cho Android + Web, giữ toàn bộ agent/quy trình. Nhược: tải lần đầu lớn (cần nén Brotli, tách Addressables), hiệu năng thấp hơn native, trình duyệt mobile hạn chế bộ nhớ.
2. **Viết riêng bằng three.js / Babylon.js / PlayCanvas** — nhẹ, tải nhanh, hợp web. Nhược: phải viết lại toàn bộ gameplay, combat, bot; hai codebase; multiplayer server-authoritative phải làm lại.
3. **Web3 (blockchain, ví, NFT)** — không thuộc công nghệ hiển thị; liên quan pháp lý, phí giao dịch, rủi ro lừa đảo. Chỉ cân nhắc khi chủ dự án xác nhận đây là ý muốn và duyệt riêng.
Đề xuất: Lựa chọn 1. Tạo nhiệm vụ thử nghiệm build Web sớm ở M1 (T-012) để đo kích thước tải và FPS trình duyệt thật trước khi chốt.

## Mẫu ADR
```
### ADR-xxx: <tiêu đề> — <trạng thái> (<ngày>)
Bối cảnh:
Quyết định:
Lựa chọn khác đã cân nhắc:
Hệ quả:
```
