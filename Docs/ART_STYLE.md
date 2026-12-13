# ART STYLE

Chủ sở hữu: world + character. Cập nhật lớn: T-040 (2026-12-10), quyết định ADR-011.

## 1. Hướng mỹ thuật đã chốt: "Hạ Long nắng chiều", stylized low-poly
**Low-poly cách điệu, đổ bóng mềm kiểu toon, bảng màu Việt tươi ấm.** Không làm tả thực.

Lý do chọn (ADR-011):
- Đẹp và đồng đều trên máy Android tầm trung và bản Web: ít polygon, gần như không cần texture riêng, ít draw call.
- Một bảng màu dùng chung cho toàn bộ đạo cụ do studio tự dựng → đổi màu cả thế giới bằng 1 file.
- Có sẵn nguồn CC0 cùng phong cách (Quaternius) cho nhân vật, animation, cây cỏ, vũ khí → không tốn tiền, không vướng bản quyền.
- Tả thực cần texture 2K–4K, PBR, shader nặng: không đạt 30 FPS trên máy tầm trung và quá nặng cho Web.

Tham chiếu cảm giác (chỉ là cảm hứng, không sao chép): tranh dân gian Đông Hồ (màu phẳng, đường nét rõ), ánh chiều vàng ấm trên vịnh Hạ Long, sương mỏng xa xa, phim hoạt hình Ghibli về độ "mềm" của cây cỏ.

Ảnh xem trước hướng mỹ thuật (render thử bằng WebGL, chưa phải Unity): `Docs/Evidence/T-040/preview_scene_wide.png`, `preview_scene_house.png`, `preview_assets.png`.

## 2. Quy tắc hình khối
- Mặt phẳng (flat shading), cạnh rõ; không làm bo tròn mượt kiểu tả thực.
- Tỉ lệ người thật (cao ~1.8 m), không chibi. Kiến trúc đúng tỉ lệ để người chơi đi vào được (cửa ≥ 2.4 m rộng, trần ≥ 3 m).
- Dáng nhận diện từ xa: mái cong đầu đao, núi đá vôi dựng đứng có chóp cây xanh, khóm tre cao rủ lá.
- Không dùng khối hộp trơn làm đồ họa chính thức (khối nền trong scene trưng bày là `PLACEHOLDER`).

## 3. Bảng màu (atlas `Assets/_Project/Art/Generated/LacViet_Palette.png`, nguồn `Tools/artgen/palette.py`)
| Nhóm | Màu |
|---|---|
| Tre, lá | `#3d6a2c` `#5f9236` `#8fbb4c` đốt tre `#c9c46c`; lá `#2d5a2e` `#4c8a3c` `#80b452` |
| Đá vôi | `#5b5852` `#857f75` `#a8a194`, chân ướt `#3f4a47`, rêu `#47783a` |
| Gỗ lim, sơn son | `#4a2d1c` `#6f4527` `#9c6b3f`, đỏ son `#a6302a`, vàng thếp `#c9a23a` |
| Mái ngói | `#8c3e28`, mép `#682c1d`, bờ nóc `#b5563c` |
| Tường | vôi `#e9ddc2`, gạch `#9b4a31`, đá tảng `#7e7a71` |
| Nước vịnh | sâu `#0f5b63`, nông `#2fa39a`, bọt `#e8f4ef` |
| Chướng khí (M4) | tím xám độc, hạt bụi chuyển động |
| UI | nền mực đen trong suốt, viền vàng đồng, chữ trắng ngà |

Thêm màu: thêm 1 ô vào `SWATCHES` (còn trống sau hàng 4), chạy lại `python Tools/artgen/build_all.py`.

## 4. Bản sắc Việt Nam
- **Kiến trúc**: nhà gỗ ba gian, mái ngói hai mái hơi võng, tường hồi bít đốc, cửa bức bàn; đình/thủy đình mái bốn mái đầu đao cong; cổng làng trụ biểu; giếng làng, cây đa, lũy tre, cầu tre, chùa một mái, bến thuyền.
- **Thiên nhiên**: núi đá vôi Hạ Long (hàm ếch ở chân, chóp phủ cây), nước xanh ngọc, hang động, rừng tre, ruộng bậc thang (bản đồ sau), sương sớm.
- **Trang phục**: áo giao lĩnh, áo tứ thân, khăn vấn/khăn đóng, nón lá, giáp vảy, đai lưng; tham khảo thời Lý–Trần–Lê. Không trộn trang phục Trung Hoa/Nhật Bản.
- **Trang phục nhân vật (T-042, đã làm)**: sinh bằng `LacViet/Characters/Build Vietnamese Costumes` từ `CostumeSpec` (`Assets/_Project/Art/Characters/Costumes/*.asset`, đổi màu bằng tên ô palette). Võ sĩ: áo giao lĩnh chàm, cổ áo chéo màu kem, thắt lưng đỏ, vạt áo dài tới gối, quần đen, khăn đóng. Nữ hiệp: áo tứ thân nâu vàng, nẹp nâu, yếm đỏ, thắt lưng xanh lá, váy đen dài, khăn mỏ quạ. Cả hai búi tóc. Một mesh, một material palette cho cả bộ trang phục.
- **Nón lá, giáp vảy (T-045)**: `CostumeSpec.hat` đội nón lá (16 nan xen màu rơm), `CostumeSpec.armor` khoác giáp vảy đồng: hàng lá giáp so le, hàng trên viền vàng, giáp vai 3 lớp. Prefab `VN_Male_TuongQuan` (tướng quân), `VN_Female_NonLa` (thôn nữ đội nón).
- **Thú hoang (T-046)**: tự dựng bằng `LacViet/Beasts/Build Beasts`, cùng phong cách khối mặt phẳng và palette: hổ vằn đen bụng trắng, trâu rừng xám đen sừng ngà vút ra sau, khỉ nâu mặt sáng, rắn xanh lục đốm sẫm, boss Thuồng Luồng (thủy quái Hạ Long) xanh ngọc bụng vàng, vây lưng, râu, mào kiểu rồng thời Lý (thân uốn sin, sừng nhỏ). Không có clip animation: `BeastRig` tạo dáng đi, tấn công, chết theo tốc độ.
- **Hoa văn**: trống đồng Đông Sơn, chim Lạc, mây, sóng nước, rồng thời Lý (thân uốn hình sin, không sừng to). Tự vẽ lại, không chụp/scan hiện vật.
- **Binh khí**: kiếm thẳng, đao, thương, côn, song đao, quạt sắt, trang trí hoa văn Việt.

## 5. Ánh sáng và hậu kỳ (mobile)
- 1 directional light (nắng chiều ấm `#ffe7c2`, cường độ 1.6, bóng mềm). Ambient dạng Trilight hoặc baked lightmap; không dùng realtime GI.
- Fog tuyến tính màu sương `#cfd9d2` (60 → 420 m): che biên bản đồ và giảm vẽ xa.
- Bầu trời: shader `LacViet/GradientSky` (gradient + mặt trời + mây thủ tục, không texture).
- Hậu kỳ (Volume profile trong `Assets/_Project/Art/Settings/`):
  - `PP_Mobile_High`: Tonemapping Neutral, Color Adjustments (exposure +0.15, contrast +10, saturation +12), White Balance +6, Bloom nhẹ (threshold 1.05, intensity 0.35, không high quality), Vignette 0.18.
  - `PP_Mobile_Low` (Web, Android yếu): chỉ Tonemapping + Color Adjustments + White Balance (một LUT, rẻ).
  - Tắt: SSAO, Depth of Field, Motion Blur, Chromatic Aberration, Film Grain.
- URP (`URP_Mobile_High` / `URP_Mobile_Low`, tạo bằng menu `LacViet/Art/3`, chưa gán): Forward (không Forward+), Depth Texture BẬT (nước cần), Opaque Texture tắt, HDR bật/tắt, MSAA 2x/tắt, render scale 1.0/0.8, shadow 60 m 2 cascade 2048 / 35 m 1 cascade 1024, đèn phụ per-vertex/tắt, SRP Batcher bật. Gán vào Quality levels là việc của optimization sau khi đo máy thật.

## 6. Shader của studio (`Assets/_Project/Art/Shaders/`)
| Shader | Dùng cho | Ghi chú hiệu năng |
|---|---|---|
| `LacViet/StylizedLit` | Mọi vật thể (palette, cây cỏ Quaternius, nhân vật) | Ramp 2 dải mềm, rim light, gió theo độ cao (tre, cỏ), alpha clip, instancing, SRP Batcher, lightmap |
| `LacViet/StylizedWater` | Mặt nước vịnh, sông, giếng | Màu theo độ sâu, bọt bờ, sóng sin + gợn nhiễu, phản chiếu trời; cần Depth Texture |
| `LacViet/GradientSky` | Skybox | 1 pass, không texture |

## 6b. Giao diện và mặt đất (ADR-090)
- UI: nền tối bán trong suốt (alpha ~0.6), viền đồng/vàng sáng ở góc trên-trái, icon trắng ngà có bóng đổ, chữ Inter có bóng. Nút Đánh viền đậm hơn, lòng đỏ sơn mài. Không dùng chữ trên nút điều khiển.
- Mặt đất: cỏ xanh ô-liu trầm (không xanh lá tươi), đất nâu son, đường mòn vàng đất, đá vôi xám ánh xanh. Chỉnh trong `Tools/uigen/ground_textures.py`, chạy lại script.
- Hậu kỳ: saturation +2 (trước +12), contrast +14, nhiệt độ màu +8.

## 7. Ngân sách kỹ thuật
| Loại | Tam giác tối đa | Texture |
|---|---|---|
| Nhân vật | 15k, ≤ 2 material | 1024 (ASTC 6x6 Android) |
| Nhà, đình, cổng | 3k / LOD0 | palette dùng chung |
| Núi đá vôi | 2k (to nhưng ít mặt) | palette |
| Khóm tre | 12k LOD0 → cần LOD1 ~3k và billboard (T-043) | palette |
| Đạo cụ nhỏ | 600 | palette |
| Cây cỏ Quaternius | theo gói, texture giới hạn 1024 khi import | |
Kiểm tra tự động: `python Tools/artgen/test_artgen.py` và EditMode test `LacViet.Art.Tests.Editor`.

## 8. Quy trình thêm asset
1. Kiểm tra giấy phép cho phép thương mại; ghi `Docs/ASSET_REGISTER.md` trước khi commit.
2. Bên thứ ba → `Assets/ThirdParty/<Tác giả>/<Gói>/`; chỉ giữ file Unity cần (FBX + texture), bỏ bản OBJ/glTF/Blend trùng.
3. Asset tự dựng bằng code → `Tools/artgen/props.py` + `build_all.py` → `Assets/_Project/Art/Generated/`.
4. Mở Unity: `ArtImportPostprocessor` tự đặt Humanoid, tên clip, loop, giới hạn texture. Chạy `LacViet/Art/1. Setup Materials` để gán material palette/StylizedLit.
5. Kiểm tra trong `LacViet/Art/4. Build Art Showcase Scene`.

## 9. Placeholder
Khối hộp, capsule, nền cỏ phẳng trong scene trưng bày chỉ dùng cho kiểm thử. Ghi `PLACEHOLDER` trong `ASSET_REGISTER.md`. Cấm phát hành với placeholder.
Nhân vật Quaternius "Superhero" là thân gốc CC0: dùng được trong bản phát hành, nhưng cần trang phục Việt (T-042) trước khi soft-launch.
