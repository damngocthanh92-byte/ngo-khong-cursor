# Ngộ Không · Con trỏ huyền thoại

Ứng dụng WPF cho Windows 11 64-bit, viết bằng .NET 8. Nhân vật và hai bộ con trỏ được vẽ bằng vector trong ứng dụng, không cần tải ảnh hay driver. Bản 1.0.1 sửa header `.cur` để Windows nạp được ảnh con trỏ.

Tải ứng dụng: https://github.com/damngocthanh92-byte/ngo-khong-cursor/releases/tag/v1.0.1

- Rê nhanh: chuyển con trỏ sang tư thế cưỡi mây.
- Rê chậm hoặc dừng: chuyển sang tư thế cầm gậy chỉ đường.
- Nhấn chuột: hiện hoạt ảnh vung gậy.
- Nhấn nút trong ứng dụng lần nữa hoặc thoát ứng dụng: khôi phục con trỏ Windows.
- Có thể bật khởi chạy cùng Windows trong giao diện.

## Kiểm tra và đóng gói trên Windows

Cài .NET 8 SDK và [Inno Setup 6](https://jrsoftware.org/isinfo.php), sau đó mở PowerShell tại thư mục này:

```powershell
.\build-installer.ps1
```

Script sẽ publish bản x64, chạy `test-windows.ps1` để mở cửa sổ, xác nhận đổi/hoàn nguyên con trỏ và kiểm tra click hiển thị tư thế vung gậy, rồi mới gọi Inno Setup. Bộ cài x64 nằm trong `installer\NgoKhongCursor-Setup-x64.exe`. Ứng dụng được publish self-contained, không yêu cầu cài .NET riêng trên máy đích.
