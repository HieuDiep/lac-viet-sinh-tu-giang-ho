# ASSET REGISTER

Chủ sở hữu: world + character (chỉ thêm dòng, không xóa dòng của người khác). Mọi asset không do studio tự tạo phải được ghi ở đây **trước khi commit**.

Trạng thái: `PLACEHOLDER` (thay trước phát hành), `FINAL`, `PENDING_APPROVAL` (asset trả phí hoặc giấy phép chưa rõ), `REMOVED` (cần chủ dự án duyệt).

Quy tắc:
- Chỉ dùng asset có giấy phép cho phép sử dụng thương mại trong game.
- Asset trả phí: không mua khi chưa có phê duyệt ghi trong `DECISIONS.md`.
- Không dùng asset, nhân vật, bản đồ, nhạc hay giao diện sao chép từ game khác.

| ID | Tên asset | Loại | Nguồn (URL) | Tác giả | Giấy phép | Chi phí | Đường dẫn trong dự án | Trạng thái | Ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| A-001 | Thân nhân vật dạng capsule + khối chỉ hướng | Mesh primitive | Unity built-in | Unity | Đi kèm Unity Editor | 0 | Tạo trong scene bởi `M1SceneBuilder` (`PH_Body`, `PH_Facing`) | PLACEHOLDER | Thay bằng nhân vật humanoid ở T-009 |
| A-002 | Vật liệu màu trơn `PH_*.mat` | Material | Studio tự tạo (code) | Studio | Nội bộ | 0 | `Assets/_Project/Art/Placeholder/Materials/` | PLACEHOLDER | Màu khối cho scene test; thay theo ART_STYLE ở M3 |
| A-003 | Hình tròn UI `UI/Skin/Knob.psd` (joystick, nút) | Sprite | Unity built-in extra resources | Unity | Đi kèm Unity Editor | 0 | Tham chiếu trong scene, không copy file | PLACEHOLDER | Thay bằng bộ icon UI riêng |
| A-004 | Font `LegacyRuntime.ttf` | Font | Unity built-in | Unity | Đi kèm Unity Editor | 0 | Chỉ còn làm dự phòng trong `M1SceneBuilder` | PLACEHOLDER | Thiếu dấu tiếng Việt (BUG-003), đã thay bằng A-006 |
| A-006 | Font Inter Regular | Font | https://github.com/rsms/inter (bản đi kèm Unity Editor 6000.3.30f1, thư mục `Editor/Data/Resources/Fonts`) | The Inter project authors (2019) | SIL Open Font License 1.1 (được dùng thương mại và nhúng vào game) | 0 | `Assets/_Project/Art/Fonts/Inter-Regular.ttf` | FINAL | Đủ dấu tiếng Việt. Trước phát hành phải đưa toàn văn OFL 1.1 và dòng bản quyền vào màn hình Credits |
| A-005 | Khối dựng scene test (sàn, tường, dốc, bậc, đường hầm) | Mesh primitive | Unity built-in | Unity | Đi kèm Unity Editor | 0 | `Scenes/Test/M1_Movement.unity` | PLACEHOLDER | Chỉ dùng cho scene kiểm thử, không dùng làm đồ họa chính thức |
