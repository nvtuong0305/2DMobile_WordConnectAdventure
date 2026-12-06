# UI Kit "Nối Từ" — Style Dễ Thương (Cute/Kawaii)

Bộ UI thiết kế lại theo phong cách pastel dễ thương, thay thế cho bộ UI pixel cũ.

## Danh sách tài sản (PNG nền trong suốt + SVG gốc)

| File | Kích thước | Dùng cho |
|---|---|---|
| `btn-choi.png` | 512×512 | Nút Play (xanh lá) |
| `btn-tam-dung.png` | 512×512 | Nút Pause (đào) |
| `btn-home.png` | 512×512 | Nút Về màn hình chính (xanh dương) |
| `btn-amLuong-bat.png` | 512×512 | Bật âm lượng (vàng) |
| `btn-amLuong-tat.png` | 512×512 | Tắt âm lượng (tím xám, mặt buồn) |
| `btn-dong.png` | 512×512 | Nút đóng popup (đỏ) |
| `coin-vang.png` | 256×256 | Icon xu / Vàng |
| `popup-goi-y.png` | 1152×768 | Popup gợi ý (Bí từ? — Phí 25 Vàng) |
| `popup-noi-tu.png` | 1920×1400 | Popup menu chính (kèm nền tím, có thể cắt nền ngoài khung) |
| `panel-nen.png` | 960×640 | Panel nền chung cho mọi dialog |
| `nen-rung.png` | 576×1024 | Nền chơi dọc (portrait) chủ đề rừng |

### Màn hình chọn level (dọc 720×1600, đường mòn 7 màn + boss ⭐)

| File | Chủ đề |
|---|---|
| `map-rung.png` | 🌲 Rừng (xanh lá, sông, nhà gỗ, nấm) |
| `map-tuyet.png` | ❄️ Tuyết (cây thông, người tuyết, igloo) |
| `map-sa-mac.png` | 🏜️ Sa mạc (xương rồng, lều, cọ) |
| `map-nui-lua.png` | 🌋 Núi lửa (tím đậm, mặt trăng, vực dung nham) |

Mỗi map có: node level 1–7 (mở), node 5 tô vàng = đang chơi, node ổ khóa = chưa mở, node sao ⭐ ở đỉnh = boss/cuối map. Có thể cắt riêng từng node làm Button trong Unity, hoặc dùng cả ảnh làm nền + đặt nút trong suốt lên đúng vị trí node.

File SVG gốc nằm trong `ui-cute/svg/` — mở được bằng Figma/Illustrator/Inkscape để sửa màu, chữ, rồi xuất lại.

## Hướng dẫn dùng trong Unity

1. **Import**: kéo các file PNG vào `Assets/UI/Cute/`. Unity tự đặt Texture Type = Sprite (2D and UI).
2. **Panel 9-slice**: chọn `panel-nen.png` → Sprite Editor → đặt Border (L, B, T, R) ≈ **60, 60, 60, 60** (đơn vị pixel của sprite 960×640) để kéo giãn không méo lá/viền.
3. **Nút bấm**: dùng Image + Button component. Muốn hiệu ứng nhấn "lún xuống": thêm Scale Animation (1 → 0.92) hoặc đổi sprite sang bản tối hơn khi Pressed.
4. **Đổi trạng thái âm lượng**: swap sprite giữa `btn-amLuong-bat` và `btn-amLuong-tat` trong cùng một Button.
5. **Popup**: dùng `panel-nen` (9-slice) + TextMeshPro cho chữ (nên dùng font tròn như *Baloo 2*, *Fredoka*, hoặc font Việt hóa của Baloo) để chữ đồng bộ với style dễ thương.
6. Màu chữ chủ đạo: nâu đậm `#6B4226`, cam nhấn `#E8720C`.

## Bảng màu chủ đạo

- Kem nền: `#FFF9EC → #FFE9C4`
- Viền nâu: `#6B4226`
- Xanh lá: `#63D194` / viền `#2F7A4C`
- Đào/coral: `#FF8B7B` / viền `#B2402F`
- Xanh dương: `#7CCBEA` / viền `#2F7A9E`
- Vàng xu: `#FFD95E` / viền `#9C6B0A`
- Hồng banner: `#FF9BB8 → #F76C8A`
