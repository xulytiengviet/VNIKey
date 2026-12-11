> **Định hướng:** Công việc cá nhân, học tập và nghiên cứu; không hướng đến nhắn tin trên Zalo hoặc mạng xã hội. Long Ngo · MIT. Đây không phải hạn chế giấy phép. [Hướng dẫn](https://xulytiengviet.github.io/VNIKey/).

# Windows x64 installer

The per-user installer requires no administrator privileges. Windows 10/11 with .NET Framework 4.8 or later is required. It installs the x64 keyboard executable, local worker source, documentation and Start menu shortcut. Optional desktop shortcut; no automatic startup or model downloads. Close existing VNIKey before installing. Uninstall via Windows Settings; personal dictionary is retained so users can explicitly delete it in the assistant.

Build: run ./build.ps1 -Arch x64, then compile installer/VNIKey.iss with Inno Setup 6.3 or newer. The installer workflow tests silent install, the installed self-test and uninstall before publishing a prerelease. The installer is unsigned and may trigger Windows SmartScreen. Speech and translation require separately installed Python dependencies and local models as described in assistant/README.md; no promise of full cross-app AI compatibility. ARM64 and x86 remain portable builds.

[Releases](https://github.com/xulytiengviet/VNIKey/releases) | [Actions](https://github.com/xulytiengviet/VNIKey/actions)
