# 🎮 2D Mobile Word Connect Adventure

## 👥 Thành viên thực hiện
* **Họ và tên:** Ngô Vĩ Tường
* **Mã số sinh viên:** 2311557453
* **Đề tài:** Thiết kế và lập trình Game 2D Mobile - Word Connect Adventure

---

## 🎯 Mục tiêu của dự án
* Xây dựng một tựa game giải đố ô chữ (Word Connect) dạng 2D dành cho nền tảng di động (Mobile).
* Giúp người chơi rèn luyện vốn từ vựng, tư duy logic và giải trí thông qua các màn chơi từ dễ đến khó.
* Áp dụng kiến thức lập trình game thực tế với Unity, quản lý UI, xử lý sự kiện cảm ứng và tối ưu hóa hiệu năng trên thiết bị di động.

---

## 🛠️ Công nghệ sử dụng
* **Engine Game:** Unity 6000.6.5f1
* **Ngôn ngữ lập trình:** C#
* **Quản lý mã nguồn:** Git & GitHub
* **Môi trường phát triển:** Visual Studio / Visual Studio Code

---

## 🎥 Video Demo Trải Nghiệm
* Bạn có thể xem video quay màn hình giới thiệu và chơi thử game tại đây:
  👉 [Xem Video Demo Dự Án](https://drive.google.com/file/d/1rg2Zg6tKVVo64lGdtrLx4Kk_qfSD-Ejk/view?usp=drive_link)

---

## 🚀 Hướng dẫn cài đặt và chạy chương trình

### 1. Yêu cầu hệ thống
* Đã cài đặt **Unity Hub** và **Unity Editor** (phiên bản tương thích với dự án).
* Máy tính có cài đặt Git (tùy chọn nếu muốn clone code).

### 2. Các bước mở dự án
1. **Clone hoặc Tải mã nguồn** về máy tính của bạn:
   ```bash
   git clone https://github.com/nvtuong0305/2DMobile_WordConnectAdventure.git
   ```

### 3. Build Android bằng Unity 6000.6.5f1

Mở dự án bằng phiên bản trong `ProjectSettings/ProjectVersion.txt`. Trong Unity Hub, cài Android Build Support cùng SDK, NDK và OpenJDK. Chọn Android trong **File → Build Profiles**.

| Bản build | Thiết lập | Kết quả |
| --- | --- | --- |
| APK thử nội bộ | Bật **Development Build**, tắt **Build App Bundle (Google Play)** | Xuất `WordConnect-ADMIN-TEST.apk`. Mục **ADMIN TEST** xuất hiện trên menu chính và có nút qua màn nhanh trong menu tạm dừng. Unity Editor cũng có các công cụ này. |
| AAB phát hành | Tắt **Development Build**, bật **Build App Bundle (Google Play)** | Mã và nút admin bị loại khi biên dịch. Nút nhận thưởng quảng cáo mô phỏng bị ẩn khi chưa kết nối SDK thật. Vàng từ vượt màn, từ ẩn và quà ngày vẫn dùng được cho gợi ý. |

Dùng thiết bị phụ hoặc hồ sơ Android riêng để thử lượt chơi mới. APK cùng tên gói nhưng khác chữ ký không thể cài đè. Giữ nguyên ứng dụng và dữ liệu cá nhân trên thiết bị đang chơi.

Để ký AAB, mở **Project Settings → Player → Android → Publishing Settings**, chọn keystore và alias của **upload key** đã đăng ký cho ứng dụng trong Play Console. Giữ tệp khóa và mật khẩu ngoài Git. Kiểm tra chính AAB đó qua kênh **Kiểm thử nội bộ** của Play Console.

### 4. Kiểm tra trên Android trước khi phát hành

1. Trên hồ sơ mới với bản Release, xác nhận menu hiện **Bắt đầu**, màn 2 đang khóa và không có nút admin. Ghép `AN` và kiểm tra +10 vàng, thông báo mở khóa màn 2 và nút **Màn tiếp theo**. Bấm nhanh nhiều lần, mở lại ứng dụng và đối chiếu số vàng cùng màn đã mở.
2. Ở màn 2, mua gợi ý 25 vàng trước khi tìm từ. Quay về bản đồ rồi vào lại. Ô gợi ý vẫn hiện, vàng giữ nguyên sau khi vào lại và kết quả đạt tối đa hai sao khi đã dùng một gợi ý.
3. Bật chế độ máy bay và âm thanh, nghe `AN`, `CAT` và một từ dài như `VOLCANO`. Bấm liên tục để kiểm tra giọng không chồng, rồi tắt âm thanh để xác nhận im lặng. Từ thiếu clip dùng Text-to-Speech của Android và phụ thuộc vào bộ giọng trên máy.
4. Trên máy có thanh điều hướng, kiểm tra nút ở đáy bản đồ. Cuộn bảng Thành tích đến cuối, đọc các dòng chữ dài và thử chạm trong lẫn ngoài hộp thoại. Kiểm tra luồng mua gợi ý khi không có nút quảng cáo.
5. Trên APK Development, kiểm tra các nút admin trên hồ sơ thử riêng.
