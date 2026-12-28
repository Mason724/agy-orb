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
- **Smooth animations & edge auto-hide**: Rotating gradient ring, gentle breathing scale, chat panel fade+scale entrance, message bubble slide-in, and automatic edge tuck / hover peek.
- **Antigravity-style conversation drawer**: Built-in list grouped by **Pinned / Running / Idle** with relative timestamps (`3m`, `2h`, `8d`) and active highlight border.
- **Voice input**: Built-in microphone button triggering Windows Voice Typing (`Win+H`, supports Cantonese / Mandarin / English).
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

## How to Use

| Action | Result |
| --- | --- |
| **Hover edge orb** | Smoothly slides out from the screen edge |
| **Move mouse away** | Auto-tucks back into the edge after ~0.9s (toggleable in right-click menu) |
| **Drag the orb** | Move anywhere; snaps cleanly near left/right edges and saves position |
| **Single-click orb** | Open / close the floating chat panel |
| **Click `▾` title bar** | Open the Antigravity-style conversation switcher (Pinned / Running / Idle) |
| **Click `+`** | Start a new conversation |
| **Click 🎤** | Focus input box and trigger Windows Voice Typing (`Win+H`) |
| **Enter / Shift+Enter** | Send message / insert newline |
| **Esc** | Collapse chat panel |
| **Right-click orb** | Open/close chat, new conversation, toggle edge auto-hide, dock left/right, exit |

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
- **滑鼠靠近側邊圓球**：平滑滑出；移開約 0.9 秒自動半收起（右鍵可開關）。
- **單擊圓球**：展開／收起毛玻璃對話窗；**按住拖動**可任意移動並記憶位置。
- **點頂部 `▾` 按鈕**：打開同款 **Antigravity 風格對話清單**（已釘選／執行中／閒置＋相對時間）。
- **點 🎤 按鈕**：一鍵喚出 Windows 內建語音輸入（`Win + H`，支援廣東話／國語／英文）。
- **`Enter` 發送**、`Shift + Enter` 換行、`Esc` 收起視窗。

## License

MIT
