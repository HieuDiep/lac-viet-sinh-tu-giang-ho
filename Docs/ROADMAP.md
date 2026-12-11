# ROADMAP

Chủ sở hữu: director.

**Thứ tự nền tảng (ADR-007):** Android + Web trước, iOS sau (khi có máy Mac). PC chỉ dùng để phát triển/kiểm thử.

**Thứ tự tính năng (ADR-010):** bản offline 1 người + 15 bot (M1 → M4) trước, phát hành thử Web + Android để đo giữ chân người chơi; multiplayer (M5) làm sau.

Mỗi milestone chỉ đóng khi toàn bộ tiêu chí có bằng chứng kiểm thử và chủ dự án đồng ý.

| Milestone | Nội dung | Agent chính | Trạng thái |
|---|---|---|---|
| M0 | AI Agent Studio, tài liệu, quy trình | director | Đang review (PR) |
| M1 | Nền tảng điều khiển | gameplay, character, mobile-ui | Đang làm (code xong, chờ Unity để compile/test) |
| M2 | Chiến đấu và bot | combat, character, bot | Đang làm: code + test viết xong, chờ Unity compile/test (T-020 → T-030) |
| M3 | Bản đồ Hạ Long | world | Đang làm: bản đồ ~1 km, 12 địa danh, logic test qua; chờ Unity compile/test (T-050 → T-056) |
| M4 | Battle Royale offline | gameplay, bot, mobile-ui | Chưa bắt đầu |
| M5 | Multiplayer | network | Hoãn (ADR-010): làm sau khi có số liệu bản offline |
| M6 | Tối ưu, meta, phát hành thử | optimization, mobile-ui | Chưa bắt đầu |

## M1 — Nền tảng điều khiển
- Tạo dự án Unity URP trong repo.
- Scene kiểm thử `M1_Movement` (sàn, dốc, bậc thang, tường, khe hẹp, bục cao).
- Nhân vật người thứ ba; camera xoay 360°; bàn phím, chuột, cảm ứng.
- Chạy, nhảy, né; collision chính xác.
- **Tiêu chí**: PlayMode test di chuyển/nhảy/né/không xuyên tường qua; camera không xuyên tường; điều khiển cảm ứng chạy trong Device Simulator và trên 1 máy Android thật; bản Web build (Unity, ADR-008) chạy được trên Chrome desktop.

## M2 — Chiến đấu
Vũ khí; nhặt/đổi; animation chiến đấu; sát thương, combo, đỡ, phản đòn; khinh công; bot đối kháng 1v1.
**Tiêu chí**: unit test công thức chiến đấu; bot 1v1 đánh được, không đứng yên.

## M3 — Bản đồ Hạ Long
Địa hình có độ cao; núi đá vôi, mặt nước, rừng tre; làng cổ; nhà có collision và nội thất; ánh sáng; cây cỏ chuyển động.
**Tiêu chí**: không lỗ thủng bản đồ; đo FPS trên thiết bị tầm trung.

## M4 — Battle Royale offline
1 người + 15 bot; vòng chướng khí; loot ngẫu nhiên; HUD, mini-map; thắng, thua, chơi lại.
**Tiêu chí**: chơi trọn trận từ đầu đến cuối không lỗi; soak test bot.

## M5 — Multiplayer
2–4 người; dedicated server; server-authoritative combat; đồng bộ nhân vật/animation; matchmaking; mở rộng theo kiểm thử tải.
**Điều kiện trước**: chủ dự án duyệt framework và chi phí hạ tầng.

## M6 — Tối ưu và phát hành thử
Tối ưu Android và Web; bổ sung iOS (cần Mac + Xcode + Apple Developer); sảnh chờ; bạn bè; rank; skin; Battle Pass; phát hành thử nghiệm (Google Play internal testing, bản Web thử nghiệm; TestFlight khi có iOS).
**Điều kiện trước**: duyệt chi phí tài khoản nhà phát hành và dịch vụ backend.
