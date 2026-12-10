# VNIKey 1.0.0 — Bộ gõ tiếng Việt siêu nhẹ

Một kiểu gõ VNI, một bảng mã Unicode NFC, giao diện C# WinForms tiếng Việt. Biểu tượng chữ V vàng nền đỏ. Long Ngo phát triển.

## Sử dụng
Windows 10/11, .NET Framework 4.8 có sẵn hoặc được cài đặt, bàn phím US. Tải artifact từ Actions sau khi build thành công, giải nén rồi chạy VNIKey.exe. Bật bằng nút Chế độ hoặc Ctrl+Alt+V. Đóng ẩn cửa sổ xuống khay; Thoát dừng tiến trình. Không tự khởi động, không yêu cầu quyền quản trị. Mặc định tắt để người dùng chủ động bật.

| Phím | Chức năng |
|---|---|
| 1,2,3,4,5 | sắc, huyền, hỏi, ngã, nặng |
| 6 | â, ê, ô |
| 7 | ơ, ư, ươ |
| 8 | ă |
| 9 | đ |
| 0 | bỏ thanh điệu |

Ví dụ: tie6ng1 Vie6t5 → tiếng Việt; d9uo7ng2 → đường. Gõ dấu sau phần âm tiết phù hợp; chưa hỗ trợ mọi biến thể gõ tự do. Chữ hoa được giữ nguyên. Không chuyển mã hoặc sửa chính tả bằng AI.

## Kiến trúc
- core/rules.ts: bảng quy tắc, máy tham chiếu TypeScript, test, sinh C# và ICO lúc build.
- app/Engine.cs: thực thi native CLR bằng bảng sinh từ TS; kiểm tra đồng nhất với các ca tham chiếu.
- app/Keyboard.cs: xử lý cục bộ từng âm tiết tối đa 32 ký tự, không ghi log/clipboard/network.
- app/Program.cs: giao diện và tray icon.
- build.ps1: sinh mã, build, kiểm thử, đo EXE, SHA256.

Node.js 22 và .NET SDK 8 chỉ cần trên máy build; chạy PowerShell: ./build.ps1. Runtime dùng .NET Framework 4.8 của Windows, không đóng gói framework. Dung lượng EXE mục tiêu <=100 KiB, RAM <30 MB là mục tiêu chưa kiểm chứng, cần đo Private Bytes/Working Set trên Windows thực. Không tuyên bố EXE vài KB hoặc hỗ trợ mọi ứng dụng.

## Giới hạn và riêng tư
Phiên bản đầu chỉ bật xử lý trên ô Win32 Edit/RichEdit không đặt mật khẩu, không đọc nội dung ô nhập. Trình duyệt, Office, ứng dụng UI tùy chỉnh, cửa sổ nâng quyền và TSF chưa được hỗ trợ/kiểm chứng. Không nhập cùng bộ gõ khác. Hook chỉ cài khi người dùng bật, không lưu văn bản, đặt lại khi đổi focus, bấm chuột, phím điều hướng hoặc tổ hợp phím. Chèn Unicode qua SendInput có giới hạn; ứng dụng có thể từ chối. Chưa kiểm thử tích hợp thực tế, chữ có thể lệch nếu ứng dụng thay đổi caret/selection bằng chương trình. Nếu có lỗi, tắt bộ gõ và nhập lại. Không dùng ở trường nhạy cảm.

## Kiểm thử
Workflow Windows chạy ca kiểm thử TypeScript và kiểm tra C# cùng fixture, kiểm tra kích thước EXE. Đây chưa phải chứng nhận độ tương thích Windows hoặc kiểm thử bảo mật độc lập.
