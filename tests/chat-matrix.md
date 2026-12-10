# Chat / AI editor acceptance (manual, pending)
Test Portable and TSF separately on Windows 10/11 x86/x64/ARM64 where available.
Do not enter real credentials or send real messages; use draft/test fields.
| Host | Input area | Status |
|---|---|---|
| Zalo PC | message draft | pending |
| Zalo Web | message draft | pending |
| Messenger | contenteditable draft | pending |
| ChatGPT | prompt editor | pending |
| Gemini | prompt editor | pending |
| Claude | prompt editor | pending |
| DeepSeek | prompt editor | pending |
| Copilot | prompt editor | pending |
| Telegram / WhatsApp Web | message draft | pending |
| Chrome / Edge / Firefox | address bar, textarea, contenteditable | pending |
| Word / Excel | document and cell edit | pending |

For every host:
- chu74 => chữ; co74 => cỡ; tie6ng1 Vie6t5 => tiếng Việt; d9uo7ng2 => đường.
- Hello World, test123 remain unchanged; a11 => a1; no duplicate letters.
- Multiple lines, selection, mouse movement, undo, paste, emoji, focus switch and rapid typing.
- Enter/Shift+Enter follow host behavior; no automatic message sending.
- Password fields and unverified controls bypass; check no clipboard or network activity.
- Record actual application version, Windows build, architecture, engine, pass/fail, memory and latency.

## 1.3.0 fallback acceptance
- Default verified mode: no fallback on missing TextPattern.
- Explicit compatibility mode: only confirmed writable Edit/ValuePattern with no TextPattern; no browser window, unknown password, readonly, timeout, suffix mismatch or selected rich text. Verify Zalo desktop draft first. Disable on any caret mismatch.
- Verify status messages contain no typed text. Test US/UK compatible layouts and reject incompatible key mappings. Test overlapping digit key releases and repeat.
- TSF open/close: selected profile starts open; closed compartment passes keys without modification. Test switching profiles and focus.
