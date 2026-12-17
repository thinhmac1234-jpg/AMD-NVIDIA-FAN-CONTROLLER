<div align="center">

# AMD/NVIDIA FAN CONTROLLER

**Điều khiển quạt VGA thông qua các đầu cắm quạt trên bo mạch chủ**

Giải pháp thay thế đường điều khiển quạt trên PCB card đồ họa bằng fan header tương thích trên motherboard.

![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011-blue?logo=windows)
![Framework](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![Language](https://img.shields.io/badge/Language-C%23-239120?logo=csharp)

</div>

---

## Giới thiệu

**AMD/NVIDIA FAN CONTROLLER** là phần mềm Windows được phát triển để điều khiển quạt làm mát của card đồ họa AMD và NVIDIA thông qua các đầu cắm quạt trên bo mạch chủ (SYS_FAN, CHA_FAN hoặc header tương thích), thay vì sử dụng đầu cắm quạt trực tiếp trên PCB VGA.

Dự án hướng đến hai nhóm nhu cầu chính:

- **Card đồ họa thụ động hoặc không có quạt tích hợp**, cần sử dụng quạt ngoài để làm mát.
- **Card đồ họa bị hỏng đầu cắm quạt hoặc đường điều khiển quạt trên PCB**. Trong trường hợp GPU vẫn đọc được cảm biến nhiệt độ, người dùng có thể chuyển quạt sang đầu cắm phù hợp trên motherboard và dùng phần mềm để điều chỉnh tốc độ theo nhiệt độ GPU.

Phần mềm không sửa chữa phần cứng VGA. Nó cung cấp một phương án điều khiển quạt thay thế bằng phần cứng điều khiển quạt có sẵn trên bo mạch chủ.

## Nguồn gốc dự án

Dự án này được fork và mở rộng từ **[MI50 Fan Control](https://github.com/kingbone2006/MI50-Fan-Control)** của **kingbone2006**.

Phần mềm gốc được xây dựng chủ yếu cho **AMD Instinct MI50**. MI50 là card tăng tốc dạng thụ động, không có cụm quạt tản nhiệt gắn trực tiếp như card đồ họa desktop thông thường, vì vậy cần giải pháp sử dụng quạt ngoài và điều khiển thông qua motherboard.

Bản fork này kế thừa ý tưởng điều khiển quạt qua motherboard, đồng thời mở rộng mục tiêu sang các card đồ họa AMD Radeon và NVIDIA GeForce thông thường. Trọng tâm là những trường hợp người dùng muốn bỏ qua đầu cắm quạt trên PCB VGA và chuyển việc điều khiển sang motherboard.

### Điểm cải tiến: tích hợp PawnIO cho motherboard đời mới

Một vấn đề của dự án gốc là trên một số bo mạch chủ đời mới, phần truy cập phần cứng mức thấp có thể không nhận diện được bộ điều khiển Super I/O hoặc các kênh quạt trên motherboard. Bản fork này bổ sung **PawnIO** vào bộ cài để cải thiện khả năng truy cập phần cứng đó.

- Bộ cài tích hợp **PawnIO Setup 2.2.0** và tự cài đặt/cập nhật PawnIO nếu máy chưa có phiên bản 2.0 trở lên.
- Ứng dụng sử dụng giao diện `LpcIo` của LibreHardwareMonitor kết hợp PawnIO để truy cập các cổng LPC, từ đó dò chip Super I/O.
- Phần dò trực tiếp hiện có các nhánh nhận diện cho những họ chip **ITE, Nuvoton/Winbond và Fintek**.
- Nhờ lớp truy cập này, phiên bản fork có thêm khả năng nhận diện Super I/O và fan header trên một số motherboard đời mới mà bản gốc có thể không nhận ra.

PawnIO là lớp driver cho phép truy cập phần cứng mức thấp; nó không tự tạo thêm fan header và cũng không đảm bảo mọi motherboard đều tương thích. Kết quả còn phụ thuộc chip Super I/O, cách nhà sản xuất cấu hình bo mạch, BIOS và backend điều khiển tương ứng. Nếu bộ cài yêu cầu khởi động lại Windows để nạp driver, cần restart trước khi sử dụng chức năng truy cập Super I/O.

## Cách hoạt động

Phần mềm đọc thông tin nhiệt độ từ GPU, tính toán tốc độ quạt theo cấu hình Fan Curve, sau đó gửi lệnh điều khiển đến fan header tương thích trên motherboard thông qua bộ điều khiển Super I/O.

```mermaid
flowchart TD
    A[GPU AMD / NVIDIA] --> B[Đọc nhiệt độ GPU qua driver]
    B --> C[AMD/NVIDIA FAN CONTROLLER]
    C --> D[Fan Curve và cấu hình tốc độ]
    D --> E[Super I/O trên motherboard]
    E --> F[SYS_FAN / CHA_FAN / fan header tương thích]
    F --> G[Quạt làm mát VGA]
```

**Điểm quan trọng:** quạt được cắm vào motherboard, không cắm vào đầu fan trên card đồ họa. Phần mềm dùng nhiệt độ GPU làm dữ liệu đầu vào để điều khiển quạt ở motherboard.

### Ví dụ đấu nối thực tế

![Ví dụ card đồ họa sử dụng dây quạt đưa ra ngoài để kết nối với fan header trên motherboard](assets/gpu-fan-control-example.webp)

*Quạt trên VGA được đưa dây ra ngoài để kết nối với fan header trên bo mạch chủ. Nhờ vậy, motherboard đảm nhiệm việc điều khiển tốc độ quạt theo nhiệt độ GPU thay cho đầu cắm quạt trên PCB VGA.*

## Trường hợp sử dụng

### 1. Card VGA bị hỏng đầu cắm quạt

Khi đầu cắm quạt trên PCB VGA bị gãy, bong pad hoặc không còn sử dụng được, có thể chuyển quạt sang một fan header phù hợp trên motherboard. Phần mềm sẽ điều khiển quạt đó dựa trên nhiệt độ GPU, nếu GPU vẫn cung cấp được dữ liệu cảm biến cần thiết.

### 2. Card VGA bị lỗi mạch điều khiển quạt

Nếu GPU vẫn hoạt động và telemetry vẫn đọc được, nhưng đường điều khiển quạt trên card gặp sự cố, việc chuyển quạt sang motherboard có thể là một giải pháp thay thế. Phần mềm không khắc phục được lỗi cảm biến GPU, lỗi nguồn GPU hoặc các hư hỏng khác ngoài phạm vi điều khiển quạt.

### 3. Card đồ họa thụ động hoặc dùng tản nhiệt tùy chỉnh

Với các card như AMD Instinct MI50 hoặc những cấu hình dùng heatsink/quạt ngoài, người dùng có thể bố trí quạt riêng và kết nối chúng với motherboard để điều khiển theo nhiệt độ GPU.

## Tính năng và thành phần

Các thành phần chính có trong mã nguồn hiện tại:

- **GPU telemetry AMD:** sử dụng giao tiếp ADL từ driver AMD để đọc các thông số GPU được driver hỗ trợ.
- **GPU telemetry NVIDIA:** sử dụng NVAPI từ driver NVIDIA để đọc các thông số GPU được driver hỗ trợ.
- **Fan Curve:** cấu hình quan hệ giữa nhiệt độ GPU và tốc độ quạt.
- **Fan Manager:** quản lý cấu hình cho các fan header được nhận diện.
- **PawnIO hardware access:** bộ cài tích hợp PawnIO 2.2.0 để cung cấp driver truy cập phần cứng mức thấp, hỗ trợ đường giao tiếp LPC.
- **Super I/O detection:** dùng `LpcIo` của LibreHardwareMonitor kết hợp PawnIO để dò các họ chip ITE, Nuvoton/Winbond và Fintek trên những bo mạch tương thích.
- **Giao diện WPF:** ứng dụng desktop trên Windows, viết bằng C# và .NET 8.

Khả năng đọc telemetry và khả năng điều khiển fan header là hai phần riêng biệt. Đọc được nhiệt độ GPU không đồng nghĩa motherboard chắc chắn hỗ trợ điều khiển PWM/DC qua phần mềm.

## Yêu cầu phần cứng và lưu ý kết nối

- Máy tính chạy Windows 10 hoặc Windows 11 64-bit.
- GPU AMD hoặc NVIDIA có driver hoạt động và cung cấp được dữ liệu telemetry mà phần mềm cần.
- Motherboard có fan header có thể điều khiển và bộ điều khiển Super I/O nằm trong phạm vi hỗ trợ.
- PawnIO 2.0 trở lên được cài đặt. Bộ cài của ứng dụng sẽ tự cài hoặc cập nhật PawnIO nếu chưa đáp ứng yêu cầu; có thể cần khởi động lại Windows.
- Quạt tương thích với loại header đang sử dụng, ví dụ quạt 4-pin PWM hoặc quạt 3-pin DC.

**Trước khi kết nối quạt:**

1. Tắt máy và ngắt nguồn điện trước khi thay đổi dây quạt.
2. Kiểm tra sơ đồ chân, loại điều khiển PWM/DC và giới hạn dòng điện của fan header trong tài liệu motherboard.
3. Không mặc định mọi fan header trên mọi motherboard đều có thể điều khiển bằng phần mềm.
4. Không vượt quá giới hạn dòng điện của header; sử dụng hub hoặc nguồn cấp riêng phù hợp khi cần.
5. Sau khi kết nối, kiểm tra chiều quay và RPM của quạt trước khi chạy tải GPU nặng.

## Hướng dẫn cài đặt trên Windows

### Tải bộ cài

Khi bản phát hành được công bố, tải file **`AMD.NVIDIAFanControl_Setup.exe`** trong mục Assets tại trang [GitHub Releases](https://github.com/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER/releases).

### Yêu cầu trước khi cài

- Windows 10 hoặc Windows 11 64-bit.
- **.NET 8 Desktop Runtime (x64)**. Đây là Desktop Runtime, không phải .NET SDK hay ASP.NET Runtime. [Tải .NET 8 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0).
- Quyền Administrator để cài đặt ứng dụng và driver PawnIO.

### Các bước cài đặt

1. Tải `AMD.NVIDIAFanControl_Setup.exe` từ mục Assets của bản phát hành.
2. Nhấp chuột phải vào file Setup và chọn **Run as administrator**.
3. Nếu trình cài đặt báo chưa có .NET 8 Desktop Runtime (x64), nhấn nút tải .NET, cài runtime từ Microsoft rồi quay lại nhấn **Kiểm tra lại (Re-check)**.
4. Chọn thư mục cài đặt, tùy chọn tạo shortcut ngoài Desktop và khởi động cùng Windows nếu cần, sau đó nhấn **Cài đặt ngay (Install)**.
5. Trình cài đặt giải nén ứng dụng và kiểm tra PawnIO. Nếu máy chưa có PawnIO từ phiên bản 2.0 trở lên, bộ cài sẽ chạy PawnIO Setup 2.2.0 đã được nhúng và kiểm tra SHA-256 trước khi cài.
6. Nếu Windows thông báo cần khởi động lại để nạp PawnIO driver, hãy restart máy trước khi sử dụng chức năng truy cập Super I/O.
7. Mở ứng dụng, kiểm tra GPU telemetry, Super I/O, fan header và RPM. Trước khi chạy tải GPU nặng, xác nhận quạt thực sự quay và tốc độ thay đổi đúng theo cấu hình.

### Kiểm tra file cài đặt

SHA-256 của file Setup hiện được chuẩn bị cho bản phát hành:

```text
dcf37a8a65aa93c9e0ed5e35bdc927587c5158aaac96542458af47ed69e60994
```

### Lưu ý về artifact phát hành hiện tại

File Setup đã được tải lên một **draft release**, nhưng chưa được công bố. Khi kiểm tra nội dung nhúng bên trong, artifact hiện tại có chứa các thành phần SpeedFan cũ (`speedfan.exe`, `speedfan.sys`, `sfextra.dll` và `instspeedfan.exe`). Trong khi đó, [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md) ghi rõ repository chưa xác minh được quyền phân phối lại các binary này. Vì vậy, không nên publish hoặc phân phối công khai artifact hiện tại cho đến khi có quyền phân phối được xác nhận hoặc tạo lại bộ cài không chứa các binary chưa được cấp quyền.

> **Lưu ý khi thử nghiệm:** khả năng đọc nhiệt độ GPU không đồng nghĩa với việc đường điều khiển fan header đã hoạt động. Hãy xác minh RPM và phản ứng của quạt trên cấu hình phần cứng thực tế; không dựa vào ứng dụng thay cho cơ chế bảo vệ nhiệt độ của GPU.

## Tình trạng phát triển và giới hạn hiện tại

> **Lưu ý:** repository hiện là source dành cho phát triển, chưa nên xem là bản phát hành hoàn chỉnh để sử dụng điều khiển quạt trên mọi cấu hình.

- Mã nguồn có các phần đọc telemetry AMD ADL và NVIDIA NVAPI.
- Fork đã bổ sung PawnIO để tăng khả năng truy cập LPC và nhận diện Super I/O trên các motherboard đời mới. Tuy nhiên, PawnIO không đồng nghĩa với việc mọi chip hoặc mọi fan header đều được hỗ trợ.
- Đường dò trực tiếp dùng `LpcIo`/PawnIO; phần điều khiển hiện vẫn còn tích hợp interop với engine SpeedFan cũ. Các binary SpeedFan không được đưa vào repository công khai vì chưa xác minh được quyền phân phối lại.
- Vì vậy, backend điều khiển quạt hiện chưa phải giải pháp độc lập hoàn chỉnh trong repository này. Cần thay thế hoặc hoàn thiện backend hợp lệ và kiểm tra trên phần cứng thực tế trước khi công bố hỗ trợ chính thức.
- Danh sách motherboard/GPU tương thích sẽ được cập nhật sau khi có kiểm thử thực tế; không thể đảm bảo mọi card AMD/NVIDIA hoặc mọi motherboard đều hoạt động.

## Build từ source

### Yêu cầu

- Windows 10/11 64-bit.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- Windows PowerShell.
- Kết nối Internet để khôi phục NuGet packages và tải bộ cài PawnIO Setup 2.2.0 (sau đó được nhúng vào installer).

### Các bước

```bat
git clone https://github.com/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER.git
cd AMD-NVIDIA-FAN-CONTROLLER
build.bat
```

Script `build.bat` thực hiện restore package, publish ứng dụng WPF, publish uninstaller, tạo payload và publish installer. Kết quả build được đặt trong thư mục `artifacts`.

Việc build được không đồng nghĩa backend điều khiển quạt đã sẵn sàng trên mọi máy. Hãy đọc mục **Tình trạng phát triển và giới hạn hiện tại** trước khi thử nghiệm.

## Đóng góp và báo lỗi

Các báo cáo thử nghiệm thực tế rất hữu ích, đặc biệt là:

- Model GPU và phiên bản driver.
- Model motherboard và phiên bản BIOS.
- Tên chipset Super I/O nếu nhận diện được.
- Loại quạt và fan header đang sử dụng (PWM 4-pin hoặc DC 3-pin).
- Log ứng dụng và kết quả RPM/PWM khi thử nghiệm.

Không gửi thông tin cá nhân, serial hoặc dữ liệu nhạy cảm trong log công khai.

## Ghi công và giấy phép

- Dự án gốc: [kingbone2006/MI50-Fan-Control](https://github.com/kingbone2006/MI50-Fan-Control).
- Các thông báo giấy phép và thành phần bên thứ ba được ghi trong [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md) và thư mục [`LICENSES`](LICENSES).
- Mã nguồn trong repository này đi kèm file [`LICENSE`](LICENSE). Các thành phần bên thứ ba có giấy phép riêng và phải tuân theo điều khoản tương ứng.

---

<div align="center">

**AMD/NVIDIA FAN CONTROLLER**  
*Use your motherboard fan headers to keep your GPU cool.*

</div>