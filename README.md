<img src="installer/wizard-small.png" width="96" alt="Biểu tượng Snipping Tool">

# Snipping Tool

App chụp màn hình cho Windows: bấm phím tắt, quét vùng cần chụp, ghi chú rồi dán ngay.

> **Lưu ý:** đây là dự án cá nhân, **không phải sản phẩm của Microsoft** và không liên quan tới app Snipping Tool có sẵn trong Windows.

## Tải về

Vào mục [Releases](../../releases/latest) và tải file `SnippingTool_vNN.exe` mới nhất (ví dụ: `SnippingTool_v01.exe`).

- Cần Windows 64-bit, từ Windows 10 bản 1809 trở lên.
- Không cần cài .NET, vì bộ cài đã có sẵn. Khi cài vào thư mục mặc định, bạn cũng không cần quyền quản trị.
- Để lấy chữ từ ảnh (OCR), máy cần có Visual C++ Runtime của Microsoft. Nếu máy chưa có, trang cuối của bộ cài sẽ có link tải chính thức.
- File cài chưa có chữ ký số, nên Windows có thể hiện cảnh báo khi mở.

## Cách dùng

Bấm **Ctrl+Alt+S** rồi quét vùng cần chụp. Vùng chụp có thể kéo qua hai màn hình. Nếu phím này đang được app khác dùng, app sẽ tạm dùng **Ctrl+Alt+D** hoặc **Ctrl+Alt+Q** và báo cho bạn biết.

- **Kiểu chụp:** hình chữ nhật, vẽ tự do, cửa sổ hoặc toàn màn hình.
- **Ghi chú:** chữ, số thứ tự, bút, bút dạ quang, mũi tên, đường thẳng, hình chữ nhật và hình elip. Bạn cũng có thể làm mờ thông tin.
- **Lấy màu:** rê chuột để xem mã RGB và tên màu. Dùng chuột giữa để phóng to.
- **OCR:** lấy chữ tiếng Việt và tiếng Anh từ ảnh. Việc này chạy ngay trên máy, không gửi ảnh lên mạng.
- **Ghim** ảnh lên màn hình, **lưu** thành PNG hoặc JPG, hoặc **sao chép** rồi dán bằng Ctrl+V.

## Cập nhật

Tải bản mới hơn rồi cài đè lên, không cần gỡ bản cũ. Bộ cài hỏi trước khi đóng app và không cho cài bản cũ đè lên bản mới.

## Gỡ cài đặt

Bạn có thể gỡ app bằng một trong ba cách:

- Bấm chuột phải vào biểu tượng của app cạnh đồng hồ, rồi chọn **Gỡ cài đặt...**
- Chọn **Gỡ cài đặt Snipping Tool** trong menu Start.
- Vào **Settings > Apps** và chọn mục có kèm số phiên bản, ví dụ **Snipping Tool v01**. Mục tên "Snipping Tool" không có số phiên bản là app của Windows.

Bộ gỡ xóa app, lối tắt, mục tự mở cùng Windows và các mục Windows lưu riêng cho app. File riêng của bạn trong thư mục cài được giữ lại. Bộ gỡ không xóa lịch sử sử dụng và dữ liệu mà Windows dùng chung cho nhiều app.

## Tạo bộ cài từ mã nguồn

Cần có:

- .NET 10 SDK, kèm .NET 10 Desktop Runtime
- [Inno Setup](https://jrsoftware.org/isdl.php) 6.7 trở lên (nhánh 6.x)

```powershell
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1
```

File cài nằm trong thư mục `Installer`, bên cạnh thư mục mã nguồn.

Để phát hành bản mới, tăng `<ReleaseNumber>` trong `SnippingTool.csproj` lên 1 rồi chạy lại lệnh trên. Không đổi `AppGuid` trong `installer\SnippingTool.iss`, nếu không bản mới sẽ không cập nhật được bản cũ.

## Giấy phép

Mã nguồn của app dùng [giấy phép MIT](LICENSE). Bạn được dùng, sửa và chia sẻ, miễn là giữ lại thông tin bản quyền và nội dung giấy phép.

Giấy phép này không áp dụng cho các thành phần bên thứ ba dưới đây. Mỗi thành phần có giấy phép riêng.

## Thành phần bên thứ ba

App dùng Tesseract OCR, Leptonica và .NET. Xem chi tiết trong [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
