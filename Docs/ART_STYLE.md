# ART STYLE

Chủ sở hữu: world + character.

## Định hướng
**Bán tả thực cách điệu** (stylized semi-realistic): tỉ lệ người thật, chất liệu rõ ràng nhưng màu sắc tươi, đọc tốt trên màn hình nhỏ. Tránh tả thực nặng (tốn hiệu năng mobile) và tránh chibi.

## Bản sắc Việt Nam
- **Kiến trúc**: nhà gỗ ba gian, mái ngói mũi hài cong, đầu đao đình làng, cổng làng, giếng làng, cây đa, lũy tre, cầu tre, chùa một mái, tháp, bến thuyền.
- **Thiên nhiên**: núi đá vôi Hạ Long, nước xanh ngọc, hang động, rừng tre, ruộng bậc thang (bản đồ sau), sương mù sáng sớm.
- **Trang phục**: áo giao lĩnh, áo tứ thân, khăn vấn/khăn đóng, nón lá, giáp vảy, đai lưng; tham khảo thời Lý–Trần–Lê. Tránh trộn lẫn trang phục Trung Hoa/Nhật Bản.
- **Hoa văn**: trống đồng Đông Sơn, chim Lạc, mây, sóng nước, rồng thời Lý (thân uốn hình sin, không sừng to).
- **Binh khí**: kiếm thẳng, đao, thương, côn, song đao, quạt sắt, có trang trí hoa văn Việt.

## Bảng màu
| Nhóm | Màu chủ đạo |
|---|---|
| Thiên nhiên | Xanh ngọc nước vịnh, xanh lá tre, xám đá vôi ấm |
| Kiến trúc | Nâu gỗ lim, đỏ son, ngói nâu đỏ |
| Chướng khí | Tím xám độc, có hạt bụi chuyển động |
| UI | Nền mực đen trong suốt, viền vàng đồng, chữ trắng ngà |

## UI
- Font hỗ trợ đầy đủ dấu tiếng Việt (ví dụ Be Vietnam Pro, Noto Sans/Serif — giấy phép OFL).
- Biểu tượng rõ, viền tương phản; nút tối thiểu ~48 dp.
- Họa tiết trống đồng làm viền/khung, dùng tiết chế.

## Kỹ thuật
- URP, ánh sáng baked + 1 directional realtime; shadow cascade 1–2 trên mobile.
- Texture: 1024 cho nhân vật, 512–1024 cho props, ASTC trên mobile.
- LOD 3 mức cho môi trường lớn; impostor/billboard cho cây xa.
- Cây cỏ chuyển động bằng vertex shader (gió), không dùng physics.

## Placeholder
Khối hộp, capsule, nhân vật mẫu miễn phí chỉ dùng cho kiểm thử gameplay. Ghi `PLACEHOLDER` trong `ASSET_REGISTER.md`. Cấm phát hành với placeholder.
