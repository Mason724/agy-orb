<p align="center">
  <img src="plugin/assets/logo.svg" width="88" alt="Agy Orb Logo" />
</p>

<h1 align="center">Agy Orb</h1>

<p align="center">
  A lightweight, <strong>100% standalone</strong>, always-on-top circular floating orb plugin for <strong>Google Antigravity</strong> on Windows.
</p>

<p align="center">
  <img src="docs/preview.jpg" width="860" alt="Agy Orb Preview" />
</p>

- **Zero third-party dependencies**: Native C# WPF executable (`AgyOrb.exe`, ~42 KB) + minimal Node.js ESM sidecar.
- **Official local APIs only**: Connects directly to Antigravity's `ConversationService` (`ListConversations` / `CreateConversation`), reads `transcript.jsonl`, and sends messages via `agentapi send-message --as-user`.
- **Smooth animations & 3-edge dock auto-hide**: Rotating gradient ring, gentle breathing scale, free multi-monitor dragging (`MonitorFromPoint`), automatic **left / right / top** edge dock & auto-hide (400 ms delay, ~12 px glowing peek strip), and smart panel expand direction.
- **20s smart panel auto-hide**: Automatically collapses the chat panel after 20 seconds of inactivity — pauses while recording/transcribing, sending, running a task, hovering, or typing a draft.
- **Global `F9` offline voice input (SenseVoice) + auto-paste**: Press **`F9`** anywhere to slide out the orb and open the panel without stealing focus (`ShowActivated = false`), record locally via MCI with 4 non-blocking beep cues, transcribe offline with **sherpa-onnx SenseVoice** (Cantonese / Mandarin / English), and automatically `Ctrl+V` paste back into your previous foreground window (`Win+H` fallback if offline model is not installed).
- **Single-instance protection**: Built-in named `Mutex` prevents duplicate orb instances.
- **Antigravity-style conversation drawer**: Built-in list grouped by **Pinned / Running / Idle** with relative timestamps (`3m`, `2h`, `8d`) and active highlight border.
- **Non-focus-stealing orb**: Uses `WS_EX_NOACTIVATE` + `WS_EX_TOOLWINDOW` + periodic `HWND_TOPMOST`.

---

## Requirements

- Windows 10 / 11 (x64)
- **Google Antigravity** (with plugin sidecar support)
- **Node.js ≥ 20** in `PATH`
- Built-in **.NET Framework 4.x** (`csc.exe` is preinstalled on Windows)

---

## Quick Start (Build & Install)

### 1. Clone or download this repository
```powershell
git clone https://github.com/Mason724/agy-orb.git
cd agy-orb
```

### 2. Add your own avatar image (optional)
Place any square or portrait image next to `build.cmd` named **`avatar.jpg`**.

### 3. Build `AgyOrb.exe`
Double-click `build.cmd` (or run `.\build.cmd` in PowerShell). It compiles `AgyOrb.exe` in ~1 second using Windows' built-in C# compiler — no Visual Studio or npm install needed.

### 4. Install the plugin
Copy `plugin/` to `%USERPROFILE%\.gemini\config\plugins\agy-orb\`, then copy `AgyOrb.exe` (and optional `avatar.jpg`) into `%USERPROFILE%\.gemini\antigravity\scratch\agy-orb\`.

```powershell
$pluginDst = "$env:USERPROFILE\.gemini\config\plugins\agy-orb"
$orbDst = "$env:USERPROFILE\.gemini\antigravity\scratch\agy-orb"
New-Item -ItemType Directory -Path $pluginDst, $orbDst -Force | Out-Null
Copy-Item ".\plugin\*" -Destination $pluginDst -Recurse -Force
Copy-Item ".\AgyOrb.exe" -Destination $orbDst -Force
if (Test-Path ".\avatar.jpg") { Copy-Item ".\avatar.jpg" -Destination $orbDst -Force }
```

### 5. Restart Antigravity
Open **Settings → Plugins**, make sure **Agy Orb** is enabled. The floating orb launches automatically on startup!

---

## Offline Voice Input Setup (Optional, Recommended)

Without a local model, pressing **`F9`** or clicking 🎤 gracefully falls back to Windows Voice Typing (`Win+H`). For **faster, fully offline Cantonese / Mandarin / English recognition**:

1. Download `sherpa-onnx-v2.0.4-win-x64-shared-MD-Release-no-tts` (Windows x64) and `sherpa-onnx-sense-voice-zh-en-ja-ko-yue-int8-2024-07-17` from the [k2-fsa/sherpa-onnx releases](https://github.com/k2-fsa/sherpa-onnx/releases).
2. Extract them next to `AgyOrb.exe` with the following layout:
   ```text
   agy-orb/
   ├── AgyOrb.exe
   └── voice/
       ├── sherpa-onnx-v2.0.4-win-x64-shared-MD-Release-no-tts/
       │   └── bin/sherpa-onnx-offline.exe
       └── sherpa-onnx-sense-voice-zh-en-ja-ko-yue-int8-2024-07-17/
           ├── model.int8.onnx
           └── tokens.txt
   ```
3. Press **`F9`** anywhere to start recording (high beep), press **`F9`** again to stop & transcribe (mid beep → done high beep), and the text automatically pastes back into your original cursor!

---

## How to Use

| Action | Result |
| --- | --- |
| **Press `F9` anywhere** | Slides out orb & opens panel without stealing focus, toggles voice recording, and auto-pastes (`Ctrl+V`) back to your previous window |
| **Hover edge orb** | Smoothly slides out from the left / right / top screen edge |
| **Move mouse away** | Auto-tucks into the docked edge after ~400 ms as a ~12 px glowing strip (toggleable in right-click menu) |
| **Drag the orb** | Move freely across monitors; snaps within 20 px of left/right/top edge, undocks past 28 px, and saves position (`orb-config.json`) |
| **Single-click orb** | Open / close the floating chat panel (smart expand direction based on docked edge) |
| **Auto-hide panel** | Automatically collapses after 20 s of inactivity (unless recording, sending, running a task, hovering, or typing) |
| **Click `▾` title bar** | Open the Antigravity-style conversation switcher (Pinned / Running / Idle) |
| **Click `+`** | Start a new conversation |
| **Click 🎤** | Toggle voice input directly into the panel input box |
| **Enter / Shift+Enter** | Send message / insert newline |
| **Esc** | Collapse chat panel |
| **Right-click orb** | Open/close chat, voice input (`F9`), new conversation, toggle edge auto-hide, dock left/right/top, exit |

---

## Uninstall

1. Disable or delete `%USERPROFILE%\.gemini\config\plugins\agy-orb\`.
2. Delete `%USERPROFILE%\.gemini\antigravity\scratch\agy-orb\` and `%LOCALAPPDATA%\agy-orb\`.
3. Restart Antigravity.

---

## 中文說明（繁體）

專為 **Windows 版 Google Antigravity** 打造的超輕量獨立圓形置頂懸浮球外掛（零第三方依賴、免裝 VS、免裝 npm 套件）：

1. **準備頭像（可選）**：把喜歡的圖片命名為 `avatar.jpg` 放到資料夾根目錄。
2. **一鍵編譯**：雙擊 `build.cmd`，自動用 Windows 內建 `csc.exe` 編譯出 `AgyOrb.exe`（約 42 KB）。
3. **安裝外掛**：把 `plugin/` 複製到 `%USERPROFILE%\.gemini\config\plugins\agy-orb\`，並把 `AgyOrb.exe`（及 `avatar.jpg`）放到 `%USERPROFILE%\.gemini\antigravity\scratch\agy-orb\`。
4. **重啟 Antigravity**：到「設定 → 外掛」確認 **Agy Orb** 已啟用，以後打開 Antigravity 就會自動啟動懸浮球！

### 常用操作
- **按 `F9` 全局語音輸入**：滑出懸浮球並打開對話面板（不搶原視窗焦點），支援本地離線 **SenseVoice** 辨識（廣東話／國語／英文），完成後自動 `Ctrl+V` 貼回原本游標位置（未放模型時自動退回 `Win+H`）。
- **自由拖曳 & 三邊靠邊自動隱藏**：支援多螢幕拖曳；靠近螢幕**左／右／上邊緣** `<= 20 px` 自動吸附，滑鼠移開約 400 ms 後縮成 ~12 px 發光露頭，移入即滑出；拖離超過 28 px 解除停靠。
- **對話面板 20 秒自動隱藏**：無操作 20 秒自動收起面板並縮回靠邊懸浮球（錄音／轉寫中、送出中、任務執行中、滑鼠停留或打字草稿時不會誤收）。
- **單實例保護**：內建具名 `Mutex`，防止重複開啟多顆懸浮球。
- **單擊圓球**：展開／收起毛玻璃對話窗（依停靠邊智慧決定展開方向）。
- **點頂部 `▾` 按鈕**：打開同款 **Antigravity 風格對話清單**（已釘選／執行中／閒置＋相對時間）。
- **點 🎤 按鈕**：直接把語音辨識結果輸入到面板輸入框。
- **`Enter` 發送**、`Shift + Enter` 換行、`Esc` 收起視窗。

## License

MIT
