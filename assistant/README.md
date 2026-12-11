> **Định hướng:** Công việc cá nhân, học tập và nghiên cứu; không hướng đến nhắn tin trên Zalo hoặc mạng xã hội. Long Ngo · MIT. Đây không phải hạn chế giấy phép. [Hướng dẫn](https://xulytiengviet.github.io/VNIKey/).

# VNIKey 3.0.0-preview.1 - Trợ lý ngoại tuyến

Đơn giản như UniKey. Nhưng đã đi học thêm.

## Phạm vi đã viết
- WinForms: mở Trợ lý AI ngoại tuyến từ menu khay. Soạn văn bản Unicode, tự xem trước sửa khoảng trắng, dấu câu cơ bản, viết hoa đầu câu; tùy chọn mở rộng một số từ viết tắt khi bật văn phong chuyên nghiệp. Đây là quy tắc bảo thủ, chưa phải mô hình sửa lỗi theo ngữ cảnh.
- Tab chấp nhận gợi ý trong ô bản nháp; Dùng kết quả, Hoàn tác / Ctrl+Z trong bảng, Sao chép theo yêu cầu. Từ điển giữ nguyên do người dùng tự lưu/xóa ở LocalAppData/VNIKey/words.txt. Không tự học từ phím gõ.
- F9 ghi/dừng, kết quả ASR ở bảng xem trước; Ctrl+Alt+T đọc đoạn chọn qua UIA nếu xác minh được không phải mật khẩu và đúng cửa sổ, rồi dịch theo chiều đã chọn. Nếu UIA không hỗ trợ, dán bằng tay vào bảng. Ctrl+Alt+Shift+A tạm dừng trợ lý; Ctrl+Alt+Z vẫn dành cho phiên Zalo cũ.
- Không tự chèn, tự gửi, tự đọc lịch sử chat hoặc tự thay văn bản ngoài bảng. Không sửa hook VNI/TSF/Chrome.
- Mô hình Python tùy chọn, chạy tiến trình cục bộ, không có cơ chế tải mô hình tự động. Dừng ghi sau tối đa 120 giây; không tạo tệp WAV. Không cam kết xóa vật lý dữ liệu trong bộ nhớ hoặc swap. Không ghi nội dung vào log.

## Cài môi trường tùy chọn (Windows x64, Python 3.11/3.12)
Từ PowerShell, tạo virtualenv riêng; khi còn mạng, cài gói:
```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install faster-whisper sounddevice numpy argostranslate
$env:VNIKEY_PYTHON = (Resolve-Path .\.venv\Scripts\python.exe).Path
$env:VNIKEY_ASR_MODEL = "C:\Models\whisper-small-ct2"
```
Cài mô hình CTranslate2 Whisper đa ngôn ngữ đã chuyển đổi sẵn vào thư mục trên, và cài gói Argos .argosmodel vi-en/en-vi tương thích (nếu có) bằng công cụ của Argos trong cùng môi trường. Các mô hình không đi kèm, chưa xác minh chất lượng hoặc khả năng có đủ hai chiều. Sau đó chạy EXE từ cùng PowerShell; giữ thư mục assistant/local_worker.py cạnh EXE (trong artifact dist). Python chạy với -I nên không dùng user site. Kiểm tra giấy phép từng mô hình trước phân phối. Nếu thiếu mô hình, trợ lý báo lỗi, không dùng API đám mây dự phòng. Cấu hình Windows ARM64/x86 của provider chưa kiểm chứng.

## Kiểm chứng
Chạy ./build.ps1 -Arch x64 và các kiến trúc khác trên Windows, self-test cũ + AssistantCore.SelfTest; kiểm thử mic thật, môi trường mất mạng, mật khẩu, Ctrl+Alt+T trong Word/Chrome/Zalo, thao tác đổi focus khi đọc, phím tắt bị chiếm, pause khi ghi, chọn hướng dịch. Chưa xác nhận chạy thực tế trên Windows hoặc WER/BLEU/độ trễ. Kiểm tra 100 KiB ngân sách EXE cũ, không tính phụ thuộc Python/mô hình. Không coi gói NiKey 2.0.16 đính kèm là mã nguồn hay dùng binary đó.

## Hướng hoàn thiện
CVNSS4.0 / Vcorplus / ViPath cho ngữ cảnh và lattice; BoxSpeech-nano hoặc ASR code-switch sau kiểm chứng; TSF giao dịch thay thế có đối chiếu vùng chọn và hoàn tác; gợi ý cạnh caret không lấy focus; overlay chat chỉ theo phiên tự nguyện, chỉ đọc nội dung cần dịch, loại trừ mật khẩu và ứng dụng nhạy cảm; không tự gửi. Telex toàn hệ thống, tự nhận ngôn ngữ, tự học có đồng ý, Ctrl+Alt+P, lọc từ đệm theo ngữ cảnh và hỗ trợ đầy đủ Zalo PC còn chưa thực hiện. Mục tiêu không phải tuyên bố đã tương thích mọi ứng dụng.

## 3.2 - Local live voice and DeepSeek
F9 now invokes voice-live, using the configured local faster-whisper model and a bounded 4-second audio chunk pipeline. Each recognized chunk is displayed in the assistant result. Model load and CPU inference add latency; chunks are not true streaming and accuracy at boundaries can be lower. Capture stops on F9, after 120 seconds, or on cancellation; overflow reports a failure. Original batch voice remains available as worker command voice. No direct insertion into external apps. DeepSeek dialog is optional and sends only explicitly submitted text; keys remain in memory for the Windows process. Browser settings are independent.

4.0: select Voice language (Vietnamese/English/Japanese) in the assistant toolbar before F9. Use a multilingual Whisper model, not English-only. DeepSeek desktop text dialog provides six translation directions and Vietnamese summary. Local Argos translation remains VI/EN only.
