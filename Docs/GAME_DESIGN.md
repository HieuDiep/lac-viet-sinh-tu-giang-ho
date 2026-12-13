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
- Từ 2026-12-13 (ADR-014) trận Sinh Tử chơi trên đảo này (0,61 km² đất khô, gấp ~96 lần sân thử 80 m).
- **Mini map** góc trên phải (bắc lên trên, mũi tên = hướng camera): địa danh, bến thoát hiểm, chum; hiệp khách chỉ hiện trong 70 m, thú trong 90 m, boss luôn hiện. Chấm vàng là lộ trình theo đường đất tới đích; dưới mini map ghi "Bến thoát hiểm · 320 m" với mũi tên hướng đi so với camera. Chạm mini map (PC: phím M) mở bản đồ lớn; chạm tên địa danh để được chỉ đường tới đó, tới nơi thì tự quay về chỉ bến.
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

## 11. Chế độ "Sinh Tử" — một mạng, lò rèn, mãnh thú (T-080, ADR-013)
Chủ dự án muốn: rèn vũ khí, nâng cấp, chơi một mạng, "chết cái về mo luôn"; thêm quái thú để farm kinh nghiệm. Đây là thiết kế riêng của dự án theo thể loại sinh tồn một mạng + thoát hiểm (extraction), không lấy tên, hình ảnh hay nội dung của game nào.

**Vòng chơi**
1. **Lò rèn làng** (màn `LoRen_Hub`, mở đầu game): dùng bạc + nguyên liệu để nâng cấp lò, rèn binh khí, tinh luyện, chọn hành trang (2 món), chọn công phu khi lên cấp.
2. **Vào trận** (`SinhTu_Arena`, trên đảo Hạ Long: xuất phát ở cổng làng, bến thoát hiểm ở Bãi Ti Tốp): mang hành trang vào. Ngay khi vào, đời này được đánh dấu "đang trong trận" và lưu lại.
3. Trong trận: săn **mãnh thú** để lấy kinh nghiệm + nguyên liệu, đánh **hiệp khách** (bot) để lấy bạc + nguyên liệu, mở **chum** tiếp tế. Nhặt đồ bằng cách đi qua (không thêm nút trên mobile).
4. **Thuyền thoát hiểm** cập bến sau `extractionOpensAfter` giây (mặc định 90 s), hoặc ngay lập tức khi hạ hết hiệp khách (Toàn thắng, thưởng thêm). Đứng trong bến đủ `extractionHoldSeconds` để thoát.
5. **Thoát hiểm**: mọi thứ mang theo được cất vào đời này; kinh nghiệm cộng vào cấp; bí kíp nhặt được thành công thức rèn mới. Binh khí mang vào mà làm rơi trong trận thì mất.
6. **Tử trận**: cả đời bị xóa ngay lập tức: bạc, nguyên liệu, binh khí, cấp lò, cấp độ, công phu. Bắt đầu **đời mới** với bộ khởi đầu (30 bạc, 4 Đồng, 2 Tre — vừa đủ rèn một thanh Kiếm Đồng). Thoát game giữa trận cũng tính là tử trận (tắt được trong config cho bản thử).

**Truyền thừa (thứ duy nhất còn sau khi chết):** bí kíp rèn đã học (Kiếm, Côn biết từ đầu; Đao, Thương, Song đao, Quạt sắt phải tìm), kỷ lục (số đời, số lần tử trận, chuỗi thoát hiểm dài nhất, cấp cao nhất). Không giữ vật phẩm hay chỉ số, để "một mạng" có ý nghĩa nhưng cái chết vẫn để lại tiến bộ.

**Lò rèn và binh khí**
| Cấp lò | Tên | Mở bậc | Giá lên cấp |
|---|---|---|---|
| 1 | Lò đất | Đồng (×1.10 sát thương) | — |
| 2 | Lò gạch | Sắt (×1.25) | 120 bạc, 6 Đồng, 4 Gỗ lim |
| 3 | Lò bễ đôi | Thép (×1.45) | 350 bạc, 10 Sắt, 6 Gỗ lim |
| 4 | Lò Huyền thiết | Huyền thiết (×1.75) | 900 bạc, 10 Thép, 3 Huyền thiết |
- Nguyên liệu: Tre, Gỗ lim, Đồng, Sắt, Thép, Huyền thiết. Giá rèn = giá bậc × hệ số binh khí (Côn 0.8 … Song đao 1.5).
- Tinh luyện +1…+(2 × cấp lò), mỗi cấp +6% sát thương; giá tăng theo cấp, dùng kim loại của bậc.
- Kho tối đa 6 món; nung chảy trả lại một nửa nguyên liệu.

**Cấp độ và tu luyện:** kinh nghiệm từ mãnh thú (khi người chơi ra đòn kết liễu) và hiệp khách; cần 100 × 1.3^(cấp−1). Mỗi cấp được chọn 1 trong 3 công phu ngẫu nhiên (Khí huyết, Thể lực, Hộ thể giáp, Lực tay % sát thương). Ba lựa chọn được lưu lại nên không "quay lại" được bằng cách mở lại game.

**Mãnh thú** (AI riêng `BeastBrain`: lãnh thổ quanh hang, không đứng yên quá `maxIdleSeconds`, bỏ đuổi khi bị kéo quá xa hang, hồi sinh tại hang để farm):
| Mãnh thú | Tính khí | Máu | XP | Rơi |
|---|---|---|---|---|
| Khỉ | Hung dữ, nhanh, yếu | 40 | 15 | Tre, Đồng |
| Hươu sao | Nhút nhát: bỏ chạy, phải dồn góc (chưa có mô hình, tạm không thả vào đấu trường) | 50 | 20 | Tre, Gỗ lim |
| Rắn hổ mang | Hung dữ, mổ nhanh, ít máu; nấp gần hang hươu cũ | 35 | 20 | Đồng, Tre, Sắt |
| Trâu rừng | Giữ lãnh thổ: chỉ húc khi bị đánh hoặc đến gần hang | 180 | 35 | Gỗ lim, Tre, Sắt |
| Hổ | Hung dữ, thấy là vồ | 120 | 45 | Sắt, Thép, Đồng, ít Huyền thiết, 6% bí kíp |
| **Thuồng luồng** (trùm) | Giữ hang, không bao giờ chạy, có giáp | 500 | 200 | Huyền thiết, Thép, 60% bí kíp |
Thông số ở `Config/Beasts/Beast_*.asset`; hình là mô hình low-poly tự dựng của T-046 (`Prefabs/Beasts/*.prefab`, `BeastRig`), được `BeastRigDriver` cho vồ/mổ khi tấn công, ngã khi chết, đứng dậy khi hồi sinh (T-085). Thú không có mô hình mới dùng thân ghép khối PLACEHOLDER (U-020).

**Vì sao người chơi quay lại (trả lời câu hỏi "làm sao để nghiện")** — dùng động lực lành mạnh, không dùng thủ thuật trả tiền:
1. *Được ăn cả, ngã về không*: mỗi trận có cái để mất, nên mỗi lần thoát hiểm là một chiến thắng thật.
2. *Phần thưởng biến thiên*: bảng rơi có trọng số, bí kíp hiếm từ hổ/thuồng luồng.
3. *Mục tiêu ngắn nối tiếp*: luôn có món kế tiếp để rèn, cấp lò kế tiếp, một cấp nữa.
4. *Quyết định rủi ro*: lên thuyền ngay hay ở lại đánh trùm lấy Huyền thiết.
5. *Cái chết vẫn để lại tiến bộ*: bí kíp truyền thừa + kỷ lục để phá.
6. *Trận ngắn*: thuyền 90 s, một trận 3–8 phút hợp mobile.
Không làm: hộp quà trả tiền, mua mạng, mua lại đồ đã mất, thông báo dụ dỗ. Kiếm tiền (M6) chỉ cosmetic.

**Quan hệ với Battle Royale:** chế độ Sinh Tử là vòng chơi chính của bản offline (ADR-010). Khi có bản đồ Hạ Long (M3) và vòng chướng khí (M4), trận Sinh Tử chuyển sang bản đồ lớn với 15 bot, mãnh thú theo vùng (vùng nguy hiểm rơi đồ hiếm hơn), thuyền thoát hiểm tại các bến; người cuối cùng còn sống cũng thoát hiểm.

## 10. Ngoài phạm vi hiện tại
Súng, xe cộ, chế độ đội (squad) trước M5, voice chat.
