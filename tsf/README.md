# VNIKey 1.3.0 - TSF Preview

Experimental native COM TIP; independent implementation of Windows SDK interfaces, architecture inspired by [MicrosoftSampleIME](https://github.com/fanlusky/MicrosoftSampleIME). No third-party implementation copied; MIT, Long Ngo.

TypeScript exports the same rows, grammar and fixtures to native C++17. Windows TSF uses ITfTextInputProcessorEx, ITfKeyEventSink, ITfCompositionSink, ITfThreadMgrEventSink and synchronous ITfEditSession. A bounded word composition is updated directly via ITfRange::SetText; no SendInput, clipboard, hooks, dictionaries, network or logging in the TSF DLL. Letters pass through semantically unchanged; digits apply VNI; repeating a digit restores it as literal. Punctuation/navigation commits existing composition and is passed to the host. Focus change tries to commit. No secure-mode capability advertised; respects disabled/read-only contexts and known sensitive input scopes, but host metadata is not always reliable. Do not use preview for secrets.

## Build
Windows with Visual Studio C++ Desktop workload, corresponding SDK/toolchain, CMake and Node 22. Run from root: ./tsf/build.ps1 -Arch x64 (or Win32/ARM64 on matching runner). Output under tsf/dist. Native 51 fixtures and sequence tests are checked separately from WinForms. CI does not register the TIP or test real Office/browser apps.

## Installation (experimental)
Only after CI passes; use a test VM. Extract matching package and run elevated PowerShell: ./install.ps1 -Arch x64 (or x86/ARM64). Select Vietnamese language and VNIKey via Windows language settings / Win+Space. Do not run the portable keyboard hook simultaneously; exit VNIKey.exe first. No auto activation. Uninstall: switch to another keyboard, close host apps, then ./install.ps1 -Arch x64 -Uninstall. Sign out if required. DLL stays on disk for manual removal after no longer loaded.

On 64-bit Windows, in-process COM requires matching process architecture. Mixed-bitness profiles/registration and shared profile unregistration are not yet validated; use a single matching architecture in test VM. ARM64 emulated host combinations not validated. No claim of fully functional UWP/Store, touch keyboard, password field, TSF language-bar icon, secure desktop, or Office compatibility. The portable WinForms build remains the supported fallback. TSF uses Windows language selector with profile name VNIKey - Yêu tiếng Việt rather than the WinForms tray mode; UI and TSF activation are independent. The icon is generated from the same bright yellow (#FFFF00) and blood red (#8B0000) palette. Windows controls language-selector tooltip presentation. DLL size and host memory overhead are to be measured.

## Manual acceptance
Check Word typing/backspace/selection/undo, Excel edit mode and formula bar, Chrome/Edge/Firefox text input/contenteditable, Notepad, focus switching/mouse, English IDs, keyboard shortcuts, password bypass, registration and uninstall. Test native and mixed process bitness. Never publish as stable before passing.

### Chat and AI editors
The 1.2.0 preview verifies its own composition text before overwriting, consumes paired key-up events and commits composition before passing delimiters to the host. Target applications include TSF-enabled browser contenteditable and desktop chat controls. Build success is not live compatibility. See ../tests/chat-matrix.md.

1.3.0: initializes and respects the TSF keyboard open/close compartment. Still separate from the portable hook; no automatic cross-engine switching or mixed-bitness guarantee.
