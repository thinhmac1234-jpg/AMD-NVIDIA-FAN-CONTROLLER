<div align="center">

# AMD/NVIDIA FAN CONTROLLER

**Tiện ích giám sát GPU AMD/NVIDIA và điều khiển quạt bo mạch chủ trên Windows**  
*Windows GPU telemetry and motherboard fan-control utility*

---

[![GitHub Release](https://img.shields.io/github/v/release/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER?style=for-the-badge&color=0078d4&logo=github)](https://github.com/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011%20(64--bit)-0078d4?style=for-the-badge&logo=windows)](https://github.com/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER)
[![.NET](https://img.shields.io/badge/.NET-8.0%20WPF-512bd4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-FF5E5B?style=for-the-badge&logo=ko-fi&logoColor=white)](https://ko-fi.com/kingbone2006)
[![License](https://img.shields.io/badge/License-MIT-green?style=for-the-badge)](LICENSE)

<br/>

[![Moe Visitor Counter](https://count.getloli.com/@thinhmac1234-jpg-AMD-NVIDIA-FAN-CONTROLLER)](https://github.com/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER)

<br/>

### 🚀 TẢI XUỐNG BỘ CÀI ĐẶT / DOWNLOAD INSTALLER

[![Direct Download](https://img.shields.io/badge/TẢI_XUỐNG_NGAY_(DIRECT_DOWNLOAD)-MI50FanControl__Setup.exe-brightgreen?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER/releases/latest/download/MI50FanControl_Setup.exe)

[📦 **Xem tất cả bản phát hành (All Releases)**](https://github.com/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER/releases)

---

**[🇻🇳 Tiếng Việt](#-tiếng-việt)** | **[🇬🇧 English](#-english)**

</div>

---

# 🇻🇳 Tiếng Việt

> **Fork do Quốc Thịnh duy trì:** các thay đổi giao diện installer và trình gỡ cài đặt nằm trong source. Sau khi sửa source, chạy `build.bat` trên Windows với .NET 8 SDK để tạo bộ cài mới. `MI50FanControl_Setup.exe` và `app_payload.zip` có sẵn từ bản gốc là binary cũ, không tự cập nhật khi chỉnh sửa mã nguồn. Payload cũ chỉ có `Uninstall.exe`, thiếu `Uninstall.dll`, `.deps.json` và `.runtimeconfig.json`; build mới kiểm tra đủ các file này và trình gỡ sẽ copy chúng cùng EXE sang TEMP trước khi xóa thư mục cài đặt.

## 📖 Giới thiệu
**AMD/NVIDIA FAN CONTROLLER** là tiện ích Windows đang được phát triển để giám sát GPU AMD/NVIDIA và điều khiển quạt bo mạch chủ tương thích. Đây là nhánh fork đang được mở rộng từ dự án MI50 Fan Control.

Phiên bản **v3.0** nâng cấp cơ chế **nhận diện ĐỘNG 100% chip quản lý I/O (SuperIO) và bo mạch chủ theo từng máy thực tế** (ITE IT86xx/IT87xx, Nuvoton NCT679x/NCT668x/NCT677x, Fintek, Winbond, EC) thay vì hiển thị tĩnh/hardcode như trước đây. Kết hợp cùng LibreHardwareMonitor và driver LPC, phần mềm hướng tới điều khiển tốc độ quạt (PWM) trên các chân cắm quạt bo mạch chủ tương thích. Backend SpeedFan cũ không được đóng gói trong repository này do chưa có tài liệu cấp quyền phân phối lại. Đồng thời, phần mềm kết hợp giao tiếp trực tiếp Driver AMD để hiển thị các thông số phần cứng thiết yếu theo thời gian thực (Nhiệt độ nhân GPU, Nhiệt độ HotSpot, Xung nhịp GPU Clock và Bộ nhớ VRAM).

---

## ✨ Tính năng nổi bật

### 1. 🌡️ Giám sát thông số AMD GPU theo thời gian thực
* Đọc trực tiếp từ Driver AMD:
  * **GPU Core Temperature:** Nhiệt độ nhân GPU thực tế (°C).
  * **GPU HotSpot Temperature:** Nhiệt độ điểm nóng nhất trên khuôn chip GPU (°C).
  * **GPU Engine Clock:** Xung nhịp xử lý GPU (MHz).
  * **GPU VRAM:** Thông tin bộ nhớ đồ họa.
* Cập nhật liên tục theo chu kỳ thời gian thực (~500ms - 1000ms).

### 2. 🌀 Điều khiển quạt bo mạch chủ & Nhận diện Chip ĐỘNG (Dynamic Detection)
* **Nhận diện phần cứng động 100%:** Tự động phát hiện chính xác model chip SuperIO và tên bo mạch chủ của từng máy trong cài đặt (không hardcode ITE8772).
* **Tương thích rộng rãi:** Hỗ trợ đa dạng các dòng bo mạch chủ phổ biến (Intel X79, X99, AM5...).
* **Tự động nhận diện quạt thực tế**: Chỉ hiển thị các cổng quạt đang có quạt cắm và hoạt động (**RPM > 0**).
* Điều chỉnh công suất xung quạt từ **0% đến 100%**.
* Khôi phục quyền điều khiển mặc định khi thoát phần mềm.



### 3. 📈 Tùy chỉnh đường cong quạt thông minh (Fan Curve Editor)
* Tự do chỉnh sửa các mốc nhiệt độ (°C) $\to$ tốc độ quạt (%).
* Tích hợp thuật toán **Làm mượt (Smoothing)** và **Độ trễ nhiệt (Hysteresis)** giúp quạt tăng/giảm tốc êm ái, tránh hiện tượng rú quạt khi nhiệt độ GPU thay đổi ngắn hạn.

### 4. 🛡️ Chế độ bảo vệ quá nhiệt khẩn cấp
* Tự động ép toàn bộ quạt lên **100% công suất** ngay lập tức nếu nhiệt độ GPU vượt ngưỡng giới hạn an toàn người dùng thiết lập.

### 5. 🎛️ Quản lý quạt linh hoạt (Fan Manager)
* Đặt tên tùy chỉnh cho từng cổng quạt (Quạt thổi MI50, Quạt hút case...).
* Tùy chọn chế độ hoạt động riêng cho từng quạt: **Theo đường cong (Curve)**, **Cố định thủ công (Manual)**, hoặc **BIOS mặc định**.
* Cài đặt giới hạn Min/Max PWM an toàn cho quạt.
* Nút **Test 100%** trong 5 giây để kiểm tra quạt tức thì.

### 6. 🌐 Đa ngôn ngữ & Tiện ích hệ thống
* Hỗ trợ **Tiếng Anh** và **Tiếng Việt**, rất mong đón nhận những bản dịch được đóng góp bởi các bạn!
* Chạy ngầm mượt mà tại **Khay hệ thống (System Tray)**.
* Tự động **khởi động cùng Windows**.

---

## 💻 Yêu cầu hệ thống
* **Hệ điều hành:** Windows 10 / Windows 11 (64-bit).
* **Quyền thực thi:** Chạy dưới quyền Quản trị viên (**Administrator**) để nạp driver điều khiển quạt.
* **Môi trường .NET:** [.NET 8.0 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/8.0).
* **Phần cứng tương thích:** AMD Radeon Instinct MI50 / Radeon PRO VII / Radeon VII / Vega 20.

---

## 📥 Cài đặt & Hướng dẫn sử dụng

### 1. Tải về các thành phần cần thiết
* **Tải .NET 8.0 Desktop Runtime (x64):**
  * 👉 [Tải trực tiếp từ Microsoft (.exe)](https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe)
  * 👉 [Trang chủ tải .NET 8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
* **Tải bộ cài đặt phần mềm:**
  * 👉 [**Tải xuống MI50FanControl_Setup.exe**](https://github.com/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER/releases/latest/download/MI50FanControl_Setup.exe)

### 2. Cài đặt
1. Cài đặt **.NET 8.0 Desktop Runtime** nếu máy chưa có.
2. Chạy file MI50FanControl_Setup.exe với quyền Administrator và bấm **Cài đặt**.
3. Bộ cài đặt sẽ tự động thiết lập và tạo shortcut trên Desktop và Start Menu.

### 3. Hướng dẫn sử dụng
1. Mở ứng dụng MI50 Fan Control từ Desktop.
2. Vào tab **Cài đặt (Settings)**:
   * Chọn cảm biến làm nguồn điều khiển: **GPU HotSpot** (khuyến nghị cho MI50) hoặc **GPU Core**.
   * Bật **Khởi động cùng Windows** và **Thu nhỏ xuống khay hệ thống** nếu muốn ứng dụng chạy ngầm liên tục.
3. Vào tab **Đường cong quạt (Fan Curve)** để tùy chỉnh mốc nhiệt độ mong muốn.
4. Vào tab **Quản lý quạt (Fan Manager)** để đặt tên và gán cấu hình cho từng quạt tản nhiệt.

---

## 🗑️ Hướng dẫn gỡ cài đặt (Uninstallation Guide)

Phần mềm đi kèm file thực thi gỡ cài đặt độc lập **Uninstall.exe** để đảm bảo gỡ bỏ sạch sẽ:

1. **Cách 1 - Gỡ qua Settings / Control Panel:**
   * Mở **Settings** của Windows $\to$ vào mục **Apps** $\to$ **Installed Apps** (hoặc Control Panel $\to$ Programs and Features).
   * Tìm **AMD/NVIDIA FAN CONTROLLER** và chọn **Uninstall**.
2. **Cách 2 - Chạy trực tiếp file Uninstall.exe:**
   * Truy cập vào thư mục đã cài đặt phần mềm (thường là C:\Program Files\MI50FanControl hoặc thư mục bạn đã chọn khi cài).
   * Chạy file **Uninstall.exe** với quyền Administrator và nhấn **Gỡ cài đặt**.
3. Trình gỡ cài đặt sẽ tự động:
   * Dừng toàn bộ tiến trình ứng dụng đang chạy.
   * Xóa sạch các phím tắt trên Desktop, Start Menu và cấu hình khởi động cùng Windows.
   * Xóa toàn bộ file cài đặt khỏi hệ thống.

---

## ☕ Ủng hộ dự án (Donate)

Nếu bạn thích Project này và thấy nó hữu ích, bạn có thể ủng hộ và mời tôi 1 ly cà phê thông qua mã QR bên dưới:

<div align="center">

<img src="assets/donate_qr.jpg" alt="Mã QR Donate" width="280" style="border-radius: 12px; box-shadow: 0 4px 12px rgba(0,0,0,0.15);" />

<br/>

*Cảm ơn sự đồng hành và ủng hộ của các bạn! ❤️*

</div>

---

<br/>

# 🇬🇧 English

## 📖 Overview
**AMD/NVIDIA FAN CONTROLLER** is a Windows utility in development for AMD/NVIDIA GPU telemetry and compatible motherboard fan control.

Starting with **v3.0**, the application features **100% Dynamic SuperIO Chip Identification** (ITE IT86xx/IT87xx, Nuvoton NCT679x/NCT668x/NCT677x, Fintek, Winbond, EC) and motherboard detection tailored to each individual computer instead of using static hardcoded chip names. Combined with LibreHardwareMonitor and direct LPC probing, the project is designed to manage compatible motherboard fan headers (PWM). The legacy SpeedFan binaries are not included because redistribution permission has not been documented. This is combined with direct native AMD driver telemetry to monitor essential real-time hardware statistics (GPU Core Temperature, GPU HotSpot Temperature, GPU Engine Clock, and VRAM memory information).

---

## ✨ Key Features

### 1. 🌡️ Real-Time AMD GPU Telemetry
* Direct AMD Driver polling:
  * **GPU Core Temperature:** Actual GPU die temperature (°C).
  * **GPU HotSpot Temperature:** Highest hot-spot sensor reading (°C).
  * **GPU Engine Clock:** GPU core clock frequency (MHz).
  * **GPU VRAM:** Video memory telemetry.
* Real-time polling cycle (~500ms - 1000ms).

### 2. 🌀 Motherboard Fan Speed Control & Dynamic Chip Detection
* **100% Dynamic Hardware Detection**: Automatically identifies and displays the exact SuperIO chip model and motherboard name for each machine in Settings (no static ITE8772 hardcoding).
* **Broad Compatibility**: Supports popular enthusiast, workstation, and server motherboards (Intel X79, X99, AM5...).
* **Active Fan Detection**: Filters and displays only fan headers with physical fans spinning (**Live RPM > 0**).
* Full range hardware PWM speed adjustment from **0% to 100%**.
* Restores default hardware fan profiles upon application exit.



### 3. 📈 Intelligent Fan Curve Editor
* Multi-point temperature-to-speed curve mapping.
* Integrated **Smoothing** and **Hysteresis** algorithms to eliminate sudden fan noise oscillations during short-lived temperature spikes.

### 4. 🛡️ Emergency Overheat Protection
* Automatically ramps all fans to **100% full speed** immediately when GPU temperature crosses the critical safety threshold.

### 5. 🎛️ Comprehensive Fan Manager
* Custom naming for individual fan headers.
* Per-fan control modes: **Curve Profile**, **Manual Override**, or **BIOS Default**.
* Min / Max PWM speed limits for hardware safety.
* **5-Second 100% Test** button for quick physical fan verification.

### 6. 🌐 Multilingual & System Utilities
* Supports **English** and **Vietnamese**. Community translations and contributions are warmly welcomed!
* Seamless **System Tray** background operation.
* Automatic **Windows Startup** integration.

---

## 💻 System Requirements
* **OS:** Windows 10 / Windows 11 (64-bit).
* **Privileges:** Administrator privileges required.
* **Runtime:** [.NET 8.0 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/8.0).
* **Supported Hardware:** AMD Radeon Instinct MI50, Radeon PRO VII, Radeon VII, and Vega 20 series GPUs.

---

## 📥 Download & Installation

### 1. Download Prerequisites & Installer
* **Download .NET 8.0 Desktop Runtime (x64):**
  * 👉 [Direct Download from Microsoft (.exe)](https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe)
  * 👉 [Official .NET 8.0 Download Page](https://dotnet.microsoft.com/download/dotnet/8.0)
* **Download Software Installer:**
  * 👉 [**Download MI50FanControl_Setup.exe**](https://github.com/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER/releases/latest/download/MI50FanControl_Setup.exe)

### 2. Installation
1. Install **.NET 8.0 Desktop Runtime (x64)** if not already installed.
2. Run MI50FanControl_Setup.exe as Administrator and click **Install**.
3. Launch MI50 Fan Control from your Desktop or Start Menu.

---

## 🗑️ Uninstallation Guide

The software includes a dedicated **Uninstall.exe** binary for a clean removal:

1. **Option 1 - Windows Settings / Control Panel:**
   * Open Windows **Settings** $\to$ **Apps** $\to$ **Installed Apps** (or Control Panel $\to$ Programs and Features).
   * Locate **AMD/NVIDIA FAN CONTROLLER** and click **Uninstall**.
2. **Option 2 - Run Uninstall.exe directly:**
   * Navigate to the application install folder (typically C:\Program Files\MI50FanControl).
   * Run **Uninstall.exe** as Administrator and click **Uninstall**.
3. The uninstaller will automatically:
   * Terminate running application processes.
   * Remove Desktop and Start Menu shortcuts and startup registry keys.
   * Clean up all installed files and directories.

---

## ☕ Support & Donate

If you enjoy this project and would like to support its ongoing development, feel free to buy me a coffee via Ko-fi:

<div align="center">

[![Buy Me A Coffee](https://img.shields.io/badge/Ko--fi-Buy%20Me%20A%20Coffee-FF5E5B?style=for-the-badge&logo=ko-fi&logoColor=white)](https://ko-fi.com/kingbone2006)

👉 **[https://ko-fi.com/kingbone2006](https://ko-fi.com/kingbone2006)**

<br/>

*Thank you so much for your generous support! ❤️*

</div>

## 📄 License & Acknowledgements / Giấy phép & Tri ân

- **AMD MI50 Fan Control**: Licensed under the [MIT License](LICENSE).
- **SpeedFan Components & Driver**: Created and copyrighted by **Alfredo Milani Comparetti** ([Almico Software](http://www.almico.com/speedfan.php)). Sincere thanks and full credit to the author for his foundational contributions to hardware monitoring and fan control on Windows.



## PawnIO hardware access driver

The Windows setup now embeds the official PawnIO Setup 2.2.0 installer. During installation, it checks the machine-wide PawnIO version and silently installs or upgrades PawnIO when version 2.0 or newer is not present. The setup requires Administrator rights. If PawnIO reports exit code `3010`, Windows needs a restart before motherboard/SuperIO access is available. The app uninstaller deliberately leaves PawnIO installed because it is a machine-wide driver that may also be used by other hardware-monitoring applications.

`build.bat` downloads the official `PawnIO_setup.exe` from the 2.2.0 release and verifies its SHA-256 before embedding it. An Internet connection is therefore required the first time this source is built (or whenever the cached installer is missing or has a different hash). See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for the source, hash and license details.


## Repository scope and backend status

> **Development status:** NVIDIA telemetry reads through the installed NVIDIA driver via NVAPI; AMD telemetry uses ADL. The motherboard SuperIO fan-control integration still has a legacy SpeedFan dependency and is not currently self-contained in this public source snapshot. Do not treat this repository as a ready-to-run release build until that backend is replaced and tested on real hardware.


This public source repository excludes legacy SpeedFan binaries (`speedfan.exe`, `speedfan.sys`, `sfextra.dll`, `instspeedfan.exe`) because their redistribution permission has not been established. The current SuperIO integration still contains legacy SpeedFan interop code and therefore its complete runtime fan-control path is not yet independently build/runtime-verified without a permitted backend. GPU telemetry code uses the AMD ADL and NVIDIA NVAPI interfaces supplied by the installed display drivers; this repository does not redistribute those vendor driver libraries.