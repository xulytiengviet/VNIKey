# VNIKey 1.1.0 — Universal English–Vietnamese
Long Ngo phát triển. Một bảng mã Unicode NFC, một kiểu gõ VNI, giao diện C# WinForms tiếng Việt, biểu tượng V vàng nền đỏ.

## Anh–Việt
Bật VNIKey bằng Chế độ hoặc Ctrl+Alt+V. Chữ cái không bị đổi nếu không có phím số VNI. Bộ lọc âm tiết bảo toàn những từ như test123, hello1, Windows11. Khi một số được diễn giải thành dấu, nhấn lại số đó ngay để hoàn tác và nhập số thật (a11 → a1). Đây là heuristic, không phải bộ phân loại ngôn ngữ hoàn hảo. Tắt bằng Ctrl+Alt+V để nhập mã/số nguyên văn. 1–5: thanh; 6–8: dấu chữ; 9: đ; 0: bỏ thanh. tie6ng1 Vie6t5 → tiếng Việt.

## Windows
x86/x64: .NET Framework 4.8. ARM64 native: Windows 11, .NET Framework 4.8.1. US keyboard. Không cần Node.js khi chạy. Build với Node 22 và .NET SDK 8, developer pack thích hợp: ./build.ps1 -Arch x64 (hoặc x86, ARM64 trên máy tương ứng). Tệp dist/VNIKey-{arch}.exe và SHA256. CI dùng ma trận 3 kiến trúc; chưa coi kết quả là đạt cho đến khi chạy xong.

## Tương thích
Native Edit/RichEdit; UI Automation metadata cho các ô Edit có thể sửa và bề mặt tài liệu Word _WwG khi nhà cung cấp UIA báo focus rõ ràng. Mục tiêu Word, Excel (đang sửa ô hoặc thanh công thức), Chrome/Edge/Firefox (ô nhập được UIA nhận dạng), Notepad. Không khẳng định hỗ trợ mọi app, contenteditable, ô Excel chưa vào chế độ chỉnh sửa, terminal, cửa sổ nâng quyền. Tránh ô mật khẩu; UIA không rõ thì bỏ qua. UIA cache ngắn hạn có thể trễ khi chuyển focus, không đảm bảo phát hiện mọi trường nhạy cảm; tắt VNIKey trước khi nhập thông tin nhạy cảm. Không đọc văn bản có sẵn, không ghi log, không clipboard, không mạng. SendInput có thể bị chặn hoặc khác hành vi giữa ứng dụng; không phải TSF IME. Cần kiểm tra thực tế trên Word/Excel/browser trước khi phát hành.

## Kích thước
Mục tiêu EXE <=100 KiB, RAM <30 MB; CI kiểm tra EXE, chưa đo RAM hoặc tương thích Office. Cần thêm TSF cho tích hợp composition toàn diện. Bảng luật TypeScript sinh C# và ICO lúc build; runtime C# dùng fixture chung. Không đóng gói framework.
