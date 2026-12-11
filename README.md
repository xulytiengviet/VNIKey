> **VNIKey 4.0 Preview** - Universal Voice AI Studio, VI/EN/JA, six directions, live tab captions, file ASR, OCR, TTS and notes. [Studio guide](browser/visub/README.md).

> **VNIKey 3.2 Preview** - DeepSeek Flash / Pro tùy chọn, phụ đề Nhật–Việt theo ngữ cảnh, nhận giọng nói tiếng Việt trực tiếp trên Chrome và trợ lý soạn VNI. [Cấu hình và giới hạn](browser/visub/README.md).

> **VNIKey 3.1 - ViSub JP–VI (Preview):** [Phụ đề video Nhật–Việt trên Chrome, mở từ khay Windows](browser/visub/README.md). Nhường toàn bộ layout Nhật trong đường hook VNI; không thay đổi TSF. Cần kiểm thử Chrome/Windows thực tế.

> **Bản cài Windows x64:** [GitHub Releases](https://github.com/xulytiengviet/VNIKey/releases) · [Hướng dẫn cài đặt](installer/README.md).

> **VNIKey 3.0 AI Preview** - [Trợ lý ngoại tuyến: tính năng, cài mô hình và giới hạn](assistant/README.md). Lõi VNI bên dưới được giữ nguyên.

# VNIKey 2.0.0 - Universal Native Input Engine (Preview)

**2.0 Preview:** Lõi VNI đặt lại thanh khi gõ tiếp, mở rộng ư thành ươ khi gõ o, sửa chính tả danh sách nhỏ khi kết thúc từ bằng dấu cách (soạn cục bộ còn sửa ở dấu phân cách). Giữ cách đặt dấu truyền thống (hòa, hoàn). Portable và TSF dùng cùng dữ liệu quy tắc và fixture. Tự sửa không phải AI, không suy đoán từ có nghĩa; tắt bộ gõ để nhập mã hoặc tên riêng nguyên văn. Không nới lỏng xác minh vùng nhập nhạy cảm. 
- Google search trên trang web: thử [tiện ích DOM riêng](browser/README.md) cho Chrome/Edge, không cần SendInput. Không chạy đồng thời với bộ gõ Windows.
- Thanh địa chỉ, Zalo PC, ứng dụng khác: [TSF native preview](tsf/README.md) là đường ưu tiên thử nghiệm; Portable giữ kiểm tra UIA và fallback hạn chế.
- [Ma trận kiểm thử 2.0](tests/v2-regression.md). Chưa kiểm chứng trên Zalo/Google/Office thật, không tuyên bố tương thích hoàn toàn. 

Long Ngo phát triển. Một bảng mã Unicode NFC, một kiểu gõ VNI, giao diện C# WinForms tiếng Việt, biểu tượng V vàng sáng (#FFFF00) trên nền đỏ máu (#8B0000). Rê chuột lên biểu tượng khay hệ thống để thấy lời nhắn **Yêu tiếng Việt**, ở cả chế độ V và E.

## Tải VNIKey

Bản 1.3.2 bổ sung phiên gõ nháp Zalo PC chủ động và cửa sổ soạn VNI; xem [Windows Actions](https://github.com/xulytiengviet/VNIKey/actions/workflows/windows.yml) để tải gói build mới khi thành công. Các liên kết dưới đây là bản 1.1.0 đã kiểm chứng.

[![Windows build](https://github.com/xulytiengviet/VNIKey/actions/workflows/windows.yml/badge.svg)](https://github.com/xulytiengviet/VNIKey/actions/runs/48443723683) [![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

| Phiên bản | Gói ZIP | EXE (giải nén) | SHA-256 của gói ZIP |
| --- | ---: | ---: | --- |
| [**Tải VNIKey-ARM64**](https://github.com/xulytiengviet/VNIKey/actions/runs/48443723683/artifacts/16351429297) | 12.9 KB | 28.5 KiB | `sha256:3da6a06968d95f0d5ab1029bf619d854cc2acd3f4aaa30588ec6d5dc4a939947` |
| [**Tải VNIKey-x64**](https://github.com/xulytiengviet/VNIKey/actions/runs/48443723683/artifacts/16353876061) | 12.9 KB | 28.5 KiB | `sha256:10ddd91acaaa834722c04dd69fdd93aa858a797e55b567b07bec32e44b4cc44f` |
| [**Tải VNIKey-x86**](https://github.com/xulytiengviet/VNIKey/actions/runs/48443723683/artifacts/16351564000) | 13 KB | 29 KiB | `sha256:8d9fc44647265a3f78d305cc94e02226e14b516042eb7cab116f73ce2b48780f` |

**Cách dùng:** Chọn đúng kiến trúc trong Cài đặt Windows → Hệ thống → Giới thiệu → Loại hệ thống. Đăng nhập GitHub để tải artifact, giải nén, chạy EXE và bật chế độ V. Không cần cài đặt VNIKey hoặc Node.js; máy cần .NET Framework tương ứng. Gói ZIP có tệp SHA-256 riêng của EXE; kiểm tra bằng PowerShell `Get-FileHash .\VNIKey-x64.exe -Algorithm SHA256` (thay tên theo kiến trúc).

Ba bản build đã thành công; mỗi bản vượt qua 43 ca kiểm thử TypeScript và kiểm thử đối chiếu C#. [Kết quả CI](https://github.com/xulytiengviet/VNIKey/actions/runs/48443723683). Các artifact này có hạn lưu trữ đến 10/03/2027; khi hết hạn, xem [GitHub Actions](https://github.com/xulytiengviet/VNIKey/actions) để tìm bản build còn hiệu lực. Đây là gói CI, chưa phải tài sản GitHub Releases. Chưa kiểm thử đầy đủ Office/trình duyệt hoặc đo RAM thực tế.

## Tri ân - 40 năm VNI (1986-2026)

Nhân dịp kỷ niệm 40 năm (1986-2026), VNIKey xin gửi lời tri ân chân thành và kính trọng đến chú **John Ho (Hồ Thành Việt)**, người sáng tạo ra **kiểu gõ và bộ chữ VNI**.

Cảm ơn chú vì những đóng góp tiên phong cho việc đưa tiếng Việt vào máy tính, giúp nhiều thế hệ người Việt gìn giữ và sử dụng tiếng mẹ đẻ trong môi trường số. VNIKey được phát triển với tinh thần tiếp nối di sản ấy bằng một bộ gõ Unicode nhỏ gọn, miễn phí và mã nguồn mở.

**Phát triển:** Long Ngo · **Giấy phép:** [MIT](LICENSE).

## VNIKey 1.2.0 - TSF Preview

Mô-đun Windows TSF native đang thử nghiệm, độc lập với bộ gõ portable 1.1.0 bên trên. Giữ nguyên VNI Unicode, TypeScript và WinForms. Xem [TSF Preview](tsf/README.md), [workflow TSF](https://github.com/xulytiengviet/VNIKey/actions/workflows/tsf.yml). Chỉ dùng trong máy thử nghiệm sau khi CI thành công; không bật hook cùng TSF. Chưa xác nhận tương thích Office/browser thực tế.

## Sửa lỗi thanh địa chỉ trình duyệt (1.1.2)

- Regression: chu74 -> chữ; co74 -> cỡ; CHU74 -> CHỮ; CO74 -> CỠ.
- Portable: xác minh phần âm tiết vừa gõ và vùng chọn qua UI Automation TextPattern trước khi sửa trên Chrome/Edge/Firefox. Nếu có đuôi gợi ý đang chọn, tính thêm một lần xóa vùng chọn; dùng mã quét Backspace thực, chặn lặp phím số đã xử lý.
- Nếu trình duyệt không cung cấp TextPattern, không xác minh được con trỏ hoặc hết thời gian, giữ nguyên phím số thay vì đoán rồi xóa/chèn nhầm. Đây là cơ chế an toàn, không bảo đảm mọi thanh địa chỉ hỗ trợ VNI.
- UIA chỉ đối chiếu tối đa 32 ký tự của âm tiết đang gõ, không đọc toàn bộ URL, không ghi log, không tự dùng clipboard. Không bật hai bộ gõ đồng thời.
- TSF Preview: sửa lỗi liên kết GUID input scope. Cần kiểm tra trên Chrome/Edge/Firefox thực tế trước khi xác nhận hết lỗi.

## Universal Chat & AI Input (1.2.0)

Mục tiêu: Zalo PC/Web, Messenger, Telegram, WhatsApp Web, ChatGPT, Gemini, Claude, DeepSeek, Copilot và các trình soạn thảo trực tuyến. Không cần API, extension, quyền truy cập tài khoản hay kết nối mạng của VNIKey.

Portable hỗ trợ thêm UIA Edit/Document/Custom/Pane khi metadata xác nhận trường có thể sửa, có focus, không phải mật khẩu. Trước khi thay dấu, kiểm tra tối đa 32 ký tự của âm tiết vừa gõ tại caret bằng TextPattern. Vùng chọn không rõ bị bỏ qua; chỉ thanh địa chỉ nhận dạng rõ mới được xử lý đuôi autocomplete. Nếu app không cung cấp TextPattern hoặc metadata đầy đủ, giữ nguyên phím số thay vì xóa nhầm. TSF native là đường nhập liệu ưu tiên cho app có hỗ trợ TSF; không bật đồng thời portable. Không đọc toàn bộ nội dung chat, không ghi log, không tự gửi tin nhắn.

Bản 1.1.2 đã build PASS cả 3 kiến trúc Portable và TSF ([Portable CI](https://github.com/xulytiengviet/VNIKey/actions/runs/48447731488), [TSF CI](https://github.com/xulytiengviet/VNIKey/actions/runs/48447731382)). Bản 1.2.0 đã build PASS cả Portable và TSF trên ba kiến trúc (runs 48452727429 và 48452727373). Chưa xác minh trực tiếp từng nền tảng. Xem [ma trận kiểm thử](tests/chat-matrix.md).

## Zalo PC - 1.3.2

**Ban5 oi7 the61 nao2 roi62 -> Bạn ơi thế nào rồi.**

1. Thoát bộ gõ khác, bật VNIKey V. Click ô nháp Zalo PC, nhấn Ctrl+Alt+Z. Đường gõ thử nghiệm chỉ được bật chủ động khi foreground process tên Zalo; giới hạn HWND/focus/layout, không phụ thuộc TextPattern. Không bật nếu biết là password/readonly. Tự ngắt khi mouse, focus HWND đổi, layout đổi, shortcut, Enter/nav hoặc sau 60 giây không gõ. Focus bên trong cùng HWND có thể không được phát hiện nếu UIA không cung cấp metadata; không dùng ngoài ô nháp hoặc với dữ liệu nhạy cảm. Có nguy cơ lệch caret; không bảo đảm SendInput được Zalo xử lý.
2. Nếu không được, menu icon V -> Soạn VNI rồi sao chép. Gõ câu VNI thô, kết quả Unicode tức thì, bấm Sao chép kết quả rồi Ctrl+V vào Zalo. Không tự gửi tin nhắn. Clipboard chỉ thay đổi khi người dùng bấm sao chép; không khôi phục nội dung cũ.
3. Không tự đăng ký IME hoặc cài driver. TSF vẫn tách riêng.

Đây là hai đường khác nhau: trực tiếp thử nghiệm và soạn cục bộ có xác nhận. Chưa kiểm thử trực tiếp trên Zalo PC. Build 1.3.1 đã PASS; build mới chờ CI.

## Zalo PC - chẩn đoán 1.3.1

Bản 1.3.0 đã build PASS trên 3 kiến trúc Portable ([CI](https://github.com/xulytiengviet/VNIKey/actions/runs/48453936791)) và TSF ([CI](https://github.com/xulytiengviet/VNIKey/actions/runs/48453936900)). Chưa xác minh Zalo thực tế. Bản 1.3.1 đánh thức worker ngay khi focus đổi, phân biệt nguyên nhân UIA và giữ kết quả lần gõ phím số gần nhất để menu chẩn đoán không ghi đè kết quả khi đổi cửa sổ. Không ghi nội dung chat, không đọc trường mật khẩu.

Thử riêng Portable hoặc TSF. Với Portable, chọn V, gõ chu74 trong bản nháp Zalo PC, mở Chẩn đoán nhập liệu. Nếu metadata không đủ, không ép hook. Với TSF, cài DLL đúng kiến trúc tiến trình Zalo, chọn profile qua Win+Space và thoát Portable. Xem [hướng dẫn chẩn đoán](tests/zalo-pc.md).

## Universal Compatibility Engine (1.3.0)

- Portable mặc định: native Edit/RichEdit hoặc UIA có xác minh âm tiết; chỉ bổ sung dấu sau phím số VNI.
- Chế độ tương thích thử nghiệm (menu chuột phải icon V): do người dùng bật từng phiên, chỉ khi UIA xác nhận Edit không phải mật khẩu, ValuePattern có thể ghi, không có TextPattern, không phải thanh địa chỉ hoặc cửa sổ trình duyệt. Không dùng khi metadata thiếu, read-only, timeout, vùng chọn sai hoặc mất focus. Không đọc ValuePattern.Value. Có nguy cơ lệch caret do host; dùng bản nháp và tắt nếu lỗi. Zalo PC có thể hưởng lợi nếu cung cấp đúng metadata; chưa xác nhận.
- TSF native: đường riêng cho ứng dụng hỗ trợ Windows IME; tôn trọng compartment đóng/mở. Không chạy đồng thời hook.
- Chẩn đoán nhập liệu hiển thị lý do gần nhất, không ghi log, tên cửa sổ, nội dung văn bản hoặc dữ liệu cá nhân.
- Mở rộng layout bằng kiểm tra MapVirtualKeyEx cho phím ASCII, không khóa US cố định; layout không tương thích được bỏ qua. Không phải bộ chuyển mọi layout.
- Không thêm clipboard tự động, không chèn vào trường không xác minh, không tự gửi tin nhắn. Xem [ma trận kiểm thử](tests/chat-matrix.md). Build mới và kiểm thử thực tế chưa xác nhận.

## Anh-Việt
Bật VNIKey bằng Chế độ hoặc Ctrl+Alt+V. Chữ cái không bị đổi nếu không có phím số VNI. Bộ lọc âm tiết bảo toàn những từ như test123, hello1, Windows11. Khi một số được diễn giải thành dấu, nhấn lại số đó ngay để hoàn tác và nhập số thật (a11 → a1). Đây là heuristic, không phải bộ phân loại ngôn ngữ hoàn hảo. Tắt bằng Ctrl+Alt+V để nhập mã/số nguyên văn. 1-5: thanh; 6-8: dấu chữ; 9: đ; 0: bỏ thanh. tie6ng1 Vie6t5 → tiếng Việt.

## Windows
x86/x64: .NET Framework 4.8. ARM64 native: Windows 11, .NET Framework 4.8.1. Bàn phím có ánh xạ VK ASCII tương thích. Không cần Node.js khi chạy. Build với Node 22 và .NET SDK 8, developer pack thích hợp: ./build.ps1 -Arch x64 (hoặc x86, ARM64 trên máy tương ứng). Tệp dist/VNIKey-{arch}.exe và SHA256. CI đã build thành công trên cả 3 kiến trúc theo lần chạy nêu trên.

## Tương thích
Native Edit/RichEdit; UI Automation metadata cho các ô Edit có thể sửa và bề mặt tài liệu Word _WwG khi nhà cung cấp UIA báo focus rõ ràng. Mục tiêu Word, Excel (đang sửa ô hoặc thanh công thức), Chrome/Edge/Firefox (ô nhập được UIA nhận dạng), Notepad. Không khẳng định hỗ trợ mọi app, contenteditable, ô Excel chưa vào chế độ chỉnh sửa, terminal, cửa sổ nâng quyền. Tránh ô mật khẩu; UIA không rõ thì bỏ qua. UIA cache ngắn hạn có thể trễ khi chuyển focus, không đảm bảo phát hiện mọi trường nhạy cảm; tắt VNIKey trước khi nhập thông tin nhạy cảm. Không đọc toàn bộ văn bản; chỉ kiểm tra phần âm tiết đang gõ ở trình duyệt, không ghi log, không tự dùng clipboard, không mạng. SendInput có thể bị chặn hoặc khác hành vi giữa ứng dụng; không phải TSF IME. Cần kiểm tra thực tế trên Word/Excel/browser trước khi phát hành.

## Kích thước
EXE đã đạt 28.5-29 KiB qua CI; mục tiêu RAM <30 MB chưa được đo. Chưa kiểm thử tương thích Office thực tế. TSF đang được thử nghiệm riêng cho tích hợp composition native. Bảng luật TypeScript sinh C# và ICO lúc build; runtime C# dùng fixture chung. Không đóng gói framework.
