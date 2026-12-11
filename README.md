# VNIKey - Yêu tiếng Việt

**Personal Language Workspace · Long Ngo phát triển · [MIT](LICENSE)**

[Trang hướng dẫn vàng–đỏ](https://xulytiengviet.github.io/VNIKey/) · [Tệp hướng dẫn HTML](docs/index.html) · [Releases](https://github.com/xulytiengviet/VNIKey/releases) · [Actions](https://github.com/xulytiengviet/VNIKey/actions)

## Định hướng sản phẩm

VNIKey phục vụ công việc cá nhân: soạn văn bản, học tập, nghiên cứu, phiên âm, đọc tài liệu, dịch và phụ đề. Không hướng đến người cần bộ gõ để nhắn tin trên Zalo, Messenger, Telegram hoặc các mạng xã hội khác; không tích hợp tự gửi tin nhắn. Đây là định hướng sản phẩm, không phải điều khoản hạn chế quyền theo MIT. Không cam kết tương thích ô chat. Nên sử dụng cửa sổ soạn VNI và trợ lý riêng.

Nhánh main tại thời điểm công bố hướng dẫn: 3.1 preview. Các tính năng 4.0 nằm trong [PR #4](https://github.com/xulytiengviet/VNIKey/pull/4); không coi bản tải cũ có đủ chức năng.

## STT / TTS Việt - Anh - Nhật (4.0 preview)

- STT: Chrome SpeechRecognition vi-VN/en-US/ja-JP; Windows F9 dùng Whisper đa ngôn ngữ cục bộ (vi/en/ja), cần Python và model.
- TTS: đọc trong Voice AI Studio bằng giọng hệ thống phù hợp; DeepSeek TTS WAV tùy chọn, cần API và kiểm chứng dịch vụ.
- Dịch sáu chiều trực tiếp VI ↔ EN, VI ↔ JA, EN ↔ JA; phụ đề video/tab, phiên âm file, OCR, tóm tắt, hỏi đáp, ghi âm và voice-over trong bản 4.0.
- [Hướng dẫn extension 4.0](https://github.com/xulytiengviet/VNIKey/blob/feature/universal-voice-studio/browser/visub/README.md) · [Hướng dẫn ASR](https://github.com/xulytiengviet/VNIKey/blob/feature/universal-voice-studio/assistant/README.md).

## Cài đặt và bảo mật

Windows x64: xem Releases, [installer/README.md](installer/README.md). Chrome 138+: Load unpacked thư mục browser/visub của phiên bản tương ứng, ghim extension; chưa có Web Store. Bộ gõ VNI cục bộ không cần Internet. DeepSeek trên 4.0 cần Key riêng trong Windows và Chrome, lưu theo phiên, không tự đồng bộ; AI Hub/DPAPI/Native Messaging chưa triển khai. Chỉ gửi dữ liệu được phép, không ghi âm nền, không tự gửi tin nhắn. Phụ đề là mốc ước lượng; TTS phụ thuộc giọng có sẵn. API có thể tính phí.

## Phát triển

Build: Node 22, .NET SDK 8, developer pack .NET Framework 4.8 (ARM64 4.8.1), chạy `./build.ps1 -Arch x64`. Xem [Actions](https://github.com/xulytiengviet/VNIKey/actions) cho từng commit. Không đồng nhất CI với nghiệm thu Windows/Chrome/API thật.

## Tri ân

VNIKey tri ân John Ho (Hồ Thành Việt), người sáng tạo kiểu gõ và bộ chữ VNI, nhân kỷ niệm 40 năm (1986–2026). Long Ngo phát triển. Giấy phép MIT, phần mềm cung cấp nguyên trạng.
