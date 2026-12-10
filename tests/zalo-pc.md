# Zalo PC - acceptance and diagnostics
1. Exit all other Vietnamese input engines. Use normal privilege for both Zalo and VNIKey; do not elevate routinely. Choose Unicode and VNI.
2. Portable: enable V, focus a draft field, type chu74 and co74. Open tray diagnostics. Record only status (no chat contents), version, Windows architecture, Zalo process architecture (Task Manager Details / Platform or Architecture), and whether compatibility is enabled.
3. If missing UIA metadata or TextPattern, do not force input. Test native TSF separately: exit Portable, use matching DLL architecture in a test environment, register per tsf/README.md, select VNIKey profile via Win+Space. Test draft only, no sending.
4. Compare Notepad, Zalo search and Zalo message editor; test fast typing and selection. If SendInput accepts events, that does not guarantee the target processed them.
5. No confirmed live Zalo PC test yet. No claim about Zalo internal implementation or actual accessibility provider.

## 1.3.2 regression
Exact user report: Ban5 oi7 the61 nao2 roi62 -> Bạn ơi thế nào rồi. Test explicit draft shortcut only on Zalo process and only in message draft; test disarm on mouse, focus/layout changes, Enter, navigation and timeout. Test local composer separately and manual paste. No live pass claimed.
