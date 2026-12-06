# HƯỚNG DẪN ĐÓNG GÓI & PHÁT HÀNH LÊN GOOGLE PLAY (CH PLAY)

Bộ dự án **Nối Chữ Phiêu Lưu** đã được chuẩn bị sẵn sàng cho quy trình đóng gói `.aab`. Khi bạn sẵn sàng đẩy lên Google Play Console, chỉ cần thực hiện đúng các bước sau trong **Unity Editor**:

## 1. Kiểm tra & Gán App Icon trong Unity
1. Mở **Edit → Project Settings → Player → Android**.
2. Kiểm tra thông tin đã cấu hình sẵn:
   - **Company Name:** `WordCraftStudio` (có thể đổi thành tên bạn muốn)
   - **Product Name:** `Nối Chữ Phiêu Lưu`
   - **Package Name:** `com.wordcraft.noichuphieuluu` *(nên đổi thành tên duy nhất toàn cầu trước khi up store, ví dụ `com.<tenban>.noichuphieuluu`)*
   - **Orientation:** Đã khóa **Portrait** (dọc hoàn toàn).
3. Ở mục **Icon → Adaptive Icons (API 26+)**:
   - Kéo `Assets/StoreAssets/adaptive_icon_bg.png` vào **Background**.
   - Kéo `Assets/StoreAssets/adaptive_icon_fg.png` vào **Foreground**.
   - Ở **Legacy / Default Icon**, kéo `Assets/StoreAssets/app_icon_512.png`.

## 2. Cấu hình Target API Level & Keystore ký ứng dụng
1. Vào **Project Settings → Player → Android → Other Settings**:
   - **Scripting Backend:** `IL2CPP` (đã bật sẵn).
   - **Target Architectures:** Đảm bảo tích **ARM64** *(và có thể giữ ARMv7 nếu muốn hỗ trợ máy cũ)*.
   - **Minimum API Level:** Android 7.1 (API 25).
   - **Target API Level:** Chọn mức mới nhất theo yêu cầu hiện hành của Google Play (hiện tại là **API 35 / Android 15** hoặc **Highest Installed** nếu đã cài SDK 35+).
2. Vào **Publishing Settings → Keystore Manager**:
   - Bấm **Keystore... → Create New → Anywhere...** để tạo file `.keystore` mới và nhớ sao lưu file + mật khẩu cẩn thận (mất keystore sẽ không cập nhật được app trên CH Play!).

## 3. Build Android App Bundle (`.aab`)
1. Mở **File → Build Profiles (hoặc Build Settings)** → chọn **Android**.
2. Tích chọn **Build App Bundle (Google Play)** (bắt buộc cho CH Play, không up `.apk`).
3. Bấm **Build** và lưu file `.aab`.

## 4. Kết nối Quảng cáo Thưởng thật (Khi cần bật doanh thu)
- Trò chơi đã cài sẵn lớp trung gian `Assets/Scripts/AdRewardService.cs` cho 3 vị trí thưởng (Mua vàng ở Cửa hàng / Hết vàng, +30 giây miễn phí khi hết giờ, Nhận x2 vàng qua màn).
- Hiện tại game dùng chế độ xem trước 2 giây an toàn khi chưa nối SDK quảng cáo.
- Khi đã cài **Google Mobile Ads Unity Plugin (AdMob)**:
  - Trong một script khởi tạo (`AdMobBridge`), chỉ cần gán:
    ```csharp
    AdRewardService.ExternalRewardedAdHandler = (placement, onRewarded, onFailed) => {
        // Gọi RewardedAd.Show(...) của AdMob và gọi onRewarded() khi user xem xong!
    };
    ```
  - Không cần sửa bất kỳ dòng UI nào của Gameplay hay Main Menu.

## 5. Tài nguyên up Google Play Console
- **App Icon (512×512):** `GameNoiChu/Assets/StoreAssets/app_icon_512.png`
- **Feature Graphic (1024×500):** `GameNoiChu/Assets/StoreAssets/feature_graphic_1024x500.png`
- **Privacy Policy:** Đăng nội dung file `GameNoiChu/PRIVACY_POLICY.md` lên trang web/GitHub Pages/Google Sites công khai và dán link vào Play Console (cùng trong mục Data Safety khai báo chính xác trạng thái app).
- **Phone Screenshots:** Chụp 4–6 ảnh màn hình từ Unity Simulator hoặc máy Android (Main Menu, Bản Đồ 6 Chương, Gameplay Ô Vàng, Bảng Thắng 3 Sao, Sổ Tay Từ Vựng).
