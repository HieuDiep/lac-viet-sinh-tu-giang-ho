# GAME DESIGN — LẠC VIỆT: SINH TỬ GIANG HỒ

Chủ sở hữu: director. Thay đổi thiết kế cốt lõi cần chủ dự án đồng ý.

## 1. Tầm nhìn
Battle Royale cận chiến kiếm hiệp trên mobile. Người chơi là hiệp khách thả xuống vùng đất Lạc Việt (cảm hứng Hạ Long, làng cổ Bắc Bộ, rừng tre), nhặt binh khí và bí kíp, giao đấu bằng võ thuật, sống sót trong vòng **chướng khí** thu hẹp. Người cuối cùng còn đứng là thắng.

Trụ cột thiết kế:
1. **Cận chiến có chiều sâu**: combo, đỡ, phản đòn có cửa sổ thời gian; kỹ năng thắng số đông may mắn.
2. **Khinh công**: di chuyển dọc (nhảy tường, lướt trên mặt nước, bay giữa vách đá vôi) tạo khác biệt với BR bắn súng.
3. **Bản sắc Việt**: kiến trúc, trang phục, nhạc, tên địa danh, võ phái lấy cảm hứng văn hóa Việt.
4. **Trận ngắn, mobile-first**: 8–12 phút/trận, điều khiển một tay ngón cái thoải mái.

## 2. Vòng chơi một trận
1. Sảnh chờ → ghép trận (offline: 1 người + 15 bot ở M4).
2. Nhảy xuống từ thuyền rồng/diều bay (chọn điểm đáp).
3. Nhặt binh khí, giáp, thuốc, bí kíp trong nhà và rương.
4. Vòng chướng khí thu hẹp theo giai đoạn, gây sát thương theo thời gian bên ngoài.
5. Giao chiến, hạ gục, nhặt đồ của đối thủ.
6. Còn 1 người: màn hình Chiến thắng / Thất bại, thống kê, Chơi lại.

## 3. Nhân vật và di chuyển (M1)
| Hành động | PC | Mobile | Ghi chú |
|---|---|---|---|
| Di chuyển | WASD | Joystick ảo trái | Đi/chạy theo độ nghiêng joystick |
| Chạy nhanh | Shift giữ | Đẩy joystick hết cỡ hoặc nút chạy | Tốn thể lực (từ M2) |
| Xoay camera 360° | Chuột | Vuốt nửa phải màn hình | Độ nhạy cấu hình được, đảo trục Y tùy chọn |
| Nhảy | Space | Nút Nhảy | Có coyote time và jump buffer |
| Né (lướt) | Ctrl hoặc Q | Nút Né | Có i-frame ngắn, cooldown, theo hướng joystick |
Thông số (tốc độ, gia tốc, độ cao nhảy, khoảng né, cooldown) nằm trong `MovementConfig` (ScriptableObject).

Yêu cầu: không xuyên tường/sàn, bước lên bậc thang thấp, trượt trên dốc quá đứng, camera không chui vào tường (đẩy camera lại gần khi bị che).

## 4. Chiến đấu (M2)
- **Binh khí**: kiếm, đao, thương (giáo), côn, song đao, quạt sắt. Mỗi loại có bộ combo riêng, tầm đánh, tốc độ.
- **Nhặt và đổi**: 2 ô binh khí + tay không. Nhặt bằng nút tương tác khi đứng gần.
- **Combo**: chuỗi 3–5 đòn, nhấn đúng nhịp để nối. Đòn nặng (giữ nút).
- **Đỡ đòn**: giữ nút Đỡ giảm sát thương, tốn thể lực. **Phản đòn**: nhấn Đỡ trong cửa sổ ngắn trước khi trúng đòn → làm choáng đối thủ.
- **Khinh công**: thanh nội lực; nhảy đôi, chạy tường ngắn, lướt mặt nước, bay lượn chậm rơi. Hết nội lực thì không dùng được.
- **Sát thương**: Máu (HP) + Giáp. Hạ gục khi HP = 0 (chế độ solo: loại ngay).
- Tất cả chỉ số trong `WeaponConfig`, `CombatConfig`.

## 5. Bot (M2, M4)
Trạng thái: Tuần tra/Tìm loot → Phát hiện địch → Tiếp cận → Giao chiến (đánh, đỡ, né theo độ khó) → Rút lui khi yếu → Né chướng khí. Bot không được đứng yên quá ngưỡng cấu hình. Độ khó: Dễ/Thường/Khó (thời gian phản xạ, tỉ lệ đỡ, độ chính xác).

## 6. Bản đồ (M3)
Bản đồ đầu tiên **"Vịnh Hạ Long"** (~1 km × 1 km ban đầu, mở rộng sau đo hiệu năng). Đã dựng ở M3 (ADR-012), 12 địa danh, tên hiện lên khi đi tới:
- Làng Cổ Lạc Việt (đình, cây đa, giếng, 9 nhà ba gian có nội thất, cổng làng, lũy tre), Rừng Tre Trúc Lâm + Suối Tre (2 cầu gỗ), Ruộng Bậc Thang, Đỉnh Bài Thơ (chòi vọng cảnh, rừng thông), Hang Xuyên Thủy (vòm đá đi xuyên qua), Chùa Liên Trì (chùa một cột giữa hồ), Làng Chài Cửa Vạn (nhà bè, cầu tàu, thuyền), Bãi Ti Tốp, Hòn Gà Chọi, Hòn Trống Mái, Đồi Thông Gò Nam, Miếu Sơn Thần.
- Quanh đảo là nước nông lội được tới tường biên; bơi và lướt nước bằng khinh công làm sau.
Thiết kế ban đầu:
- Núi đá vôi nhô lên từ mặt nước, hang động.
- Mặt nước (bơi chậm, khinh công lướt).
- Rừng tre (che tầm nhìn, cây cỏ chuyển động theo gió).
- Làng cổ: nhà gỗ mái ngói, đình làng, giếng, cổng làng, chợ; có nội thất và collision.
- Bến thuyền, chùa trên núi.

## 7. Battle Royale (M4)
- 16 người chơi (1 + 15 bot) offline.
- Chướng khí: 5–6 giai đoạn, thời gian chờ/thu hẹp/sát thương cấu hình trong `ZoneConfig`.
- Loot ngẫu nhiên theo bảng trọng số `LootTable` và điểm spawn.
- HUD: máu, nội lực, thể lực, ô binh khí, số người còn sống, thời gian vòng, la bàn. Mini-map có vòng hiện tại/tiếp theo.
- Kết thúc: Chiến thắng / Thất bại, hạng, số hạ gục, Chơi lại, Về sảnh.

## 8. Multiplayer (M5)
2–4 người thật trên dedicated server, server-authoritative combat. Không hiển thị bất kỳ chức năng online nào trước khi server thật chạy. Mở rộng số người chơi dựa trên kết quả kiểm thử tải.

## 9. Meta (M6)
Sảnh chờ, bạn bè, rank, skin, Battle Pass. Chỉ triển khai cosmetic, không pay-to-win. Mọi dịch vụ backend có phí cần phê duyệt.

## 10. Ngoài phạm vi hiện tại
Súng, xe cộ, chế độ đội (squad) trước M5, voice chat.
