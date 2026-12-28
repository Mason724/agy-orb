<p align="center">
  <img src="plugin/assets/logo.svg" width="88" alt="Agy Orb Logo" />
</p>

<h1 align="center">Agy Orb</h1>

<p align="center">
  专为 Windows 版 <strong>Google Antigravity</strong> 打造的轻量级、<strong>100% 独立</strong>置顶圆形悬浮球插件。<br />
  A lightweight, <strong>100% standalone</strong>, always-on-top circular floating orb plugin for <strong>Google Antigravity</strong> on Windows.
</p>

<p align="center">
  <a href="#简体中文">简体中文</a> | <a href="#english">English</a>
</p>

<p align="center">
  <img src="docs/preview.jpg" width="860" alt="Agy Orb Preview" />
</p>

---

## 简体中文

- **零第三方依赖**：原生 C# WPF 可执行文件（`AgyOrb.exe`，约 42 KB）+ 极简 Node.js ESM sidecar。
- **仅调用官方本地 API**：直连 Antigravity 的 `ConversationService`（`ListConversations` / `CreateConversation`），直接读取 `transcript.jsonl`，并通过 `agentapi send-message --as-user` 发送消息。
- **流畅动画与三边贴靠自动隐藏**：旋转渐变光环、轻柔呼吸缩放、多显示器自由拖动（`MonitorFromPoint`）、支持**左／右／上**三边贴靠自动隐藏（延迟 400 ms，露头约 12 px 发光边缘），并根据停靠边智能决定对话面板展开方向。
- **20 秒智能面板自动隐藏**：对话面板无操作 20 秒后自动收起；录音／转写中、发送中、任务执行中、鼠标停留或正在输入草稿时会自动暂停倒计时。
- **全局 `F9` 离线语音输入（SenseVoice）+ 自动粘贴**：在任意软件按 **`F9`** 即可滑出悬浮球并打开对话面板（`ShowActivated = false`，不抢原窗口焦点），通过 MCI 本地录音并配 4 种非阻塞提示音，使用 **sherpa-onnx SenseVoice** 离线识别（支持粤语／普通话／英文），完成后自动 `Ctrl+V` 粘贴回原光标位置（未放置离线模型时自动回退到 Windows `Win+H`）。
- **单实例保护**：内置具名 `Mutex`，防止重复启动多颗悬浮球。
- **Antigravity 同款会话列表**：按**已置顶 / 运行中 / 空闲**分组显示相对时间（`3m`、`2h`、`8d`），当前会话高亮描边。
- **悬浮球不抢焦点**：采用 `WS_EX_NOACTIVATE` + `WS_EX_TOOLWINDOW` + 定期 `HWND_TOPMOST`。

### 环境要求

- Windows 10 / 11 (x64)
- **Google Antigravity**（支持 plugin sidecar）
- `PATH` 中已安装 **Node.js ≥ 20**
- Windows 自带 **.NET Framework 4.x**（系统预装 `csc.exe`，无需安装 Visual Studio）

### 快速开始（编译与安装）

#### 1. 克隆或下载仓库
```powershell
git clone https://github.com/Mason724/agy-orb.git
cd agy-orb
```

#### 2. 添加自定义头像（可选）
将任意方形或竖版图片命名为 **`avatar.jpg`**，放在 `build.cmd` 同级目录。

#### 3. 一键编译 `AgyOrb.exe`
双击 `build.cmd`（或在 PowerShell 中运行 `.\build.cmd`），约 1 秒即可使用系统自带 C# 编译器生成 `AgyOrb.exe`，无需安装 Visual Studio 或 npm 依赖。

#### 4. 安装插件
将 `plugin/` 复制到 `%USERPROFILE%\.gemini\config\plugins\agy-orb\`，并将 `AgyOrb.exe`（及可选的 `avatar.jpg`）放到 `%USERPROFILE%\.gemini\antigravity\scratch\agy-orb\`。

```powershell
$pluginDst = "$env:USERPROFILE\.gemini\config\plugins\agy-orb"
$orbDst = "$env:USERPROFILE\.gemini\antigravity\scratch\agy-orb"
New-Item -ItemType Directory -Path $pluginDst, $orbDst -Force | Out-Null
Copy-Item ".\plugin\*" -Destination $pluginDst -Recurse -Force
Copy-Item ".\AgyOrb.exe" -Destination $orbDst -Force
if (Test-Path ".\avatar.jpg") { Copy-Item ".\avatar.jpg" -Destination $orbDst -Force }
```

#### 5. 重启 Antigravity
打开 **设置 → 插件**，确认 **Agy Orb** 已启用，此后启动 Antigravity 即可自动拉起悬浮球！

### 离线语音输入配置（可选，强烈推荐）

未配置本地模型时，按 **`F9`** 或点击 🎤 会自动回退到 Windows 内置语音输入（`Win+H`）。如需**更快、完全离线且支持粤语／普通话／英文**的识别体验：

1. 前往 [k2-fsa/sherpa-onnx Releases](https://github.com/k2-fsa/sherpa-onnx/releases) 下载 `sherpa-onnx-v2.0.4-win-x64-shared-MD-Release-no-tts`（Windows x64）与 `sherpa-onnx-sense-voice-zh-en-ja-ko-yue-int8-2024-07-17`。
2. 解压到 `AgyOrb.exe` 同级目录，保持如下结构：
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
3. 在任意软件按 **`F9`** 开始录音（高音提示），再按 **`F9`** 结束并离线转写（中音提示 → 完成高音提示），文字会自动粘贴回原来的输入框！

### 常用操作

| 操作 | 效果 |
| --- | --- |
| **任意位置按 `F9`** | 滑出悬浮球并打开面板（不抢焦点），切换录音／转写，完成后自动 `Ctrl+V` 贴回原前景窗口 |
| **鼠标移至边缘悬浮球** | 从屏幕左／右／上边缘平滑滑出 |
| **鼠标移开** | 约 400 ms 后自动缩回停靠边缘并保留约 12 px 发光露头（右键可开关） |
| **按住拖动悬浮球** | 支持多显示器自由移动；距左／右／上边缘 ≤ 20 px 自动吸附，拖离 > 28 px 解除停靠，位置自动保存至 `orb-config.json` |
| **单击悬浮球** | 展开／收起毛玻璃对话面板（按停靠边智能决定展开方向） |
| **面板 20 秒无操作** | 自动收起面板并缩回靠边悬浮球（录音／转写中、发送中、任务执行中、鼠标停留或正在输入草稿时不触发） |
| **点击顶部 `▾` 标题栏** | 打开 Antigravity 同款会话切换列表（已置顶 / 运行中 / 空闲） |
| **点击 `+`** | 新建对话 |
| **点击 🎤** | 直接在面板输入框内进行语音输入 |
| **`Enter` / `Shift+Enter`** | 发送消息 / 换行 |
| **`Esc`** | 收起对话面板 |
| **右键悬浮球** | 打开／收起对话窗、语音输入（`F9`）、新建对话、开关侧边自动收起、贴靠左／右／上边缘、退出 |

### 卸载

1. 禁用或删除 `%USERPROFILE%\.gemini\config\plugins\agy-orb\`。
2. 删除 `%USERPROFILE%\.gemini\antigravity\scratch\agy-orb\` 与 `%LOCALAPPDATA%\agy-orb\`。
3. 重启 Antigravity。

---

## English

- **Zero third-party dependencies**: Native C# WPF executable (`AgyOrb.exe`, ~42 KB) + minimal Node.js ESM sidecar.
- **Official local APIs only**: Connects directly to Antigravity's `ConversationService` (`ListConversations` / `CreateConversation`), reads `transcript.jsonl`, and sends messages via `agentapi send-message --as-user`.
- **Smooth animations & 3-edge dock auto-hide**: Rotating gradient ring, gentle breathing scale, free multi-monitor dragging (`MonitorFromPoint`), automatic **left / right / top** edge dock & auto-hide (400 ms delay, ~12 px glowing peek strip), and smart panel expand direction.
- **20s smart panel auto-hide**: Automatically collapses the chat panel after 20 seconds of inactivity — pauses while recording/transcribing, sending, running a task, hovering, or typing a draft.
- **Global `F9` offline voice input (SenseVoice) + auto-paste**: Press **`F9`** anywhere to slide out the orb and open the panel without stealing focus (`ShowActivated = false`), record locally via MCI with 4 non-blocking beep cues, transcribe offline with **sherpa-onnx SenseVoice** (Cantonese / Mandarin / English), and automatically `Ctrl+V` paste back into your previous foreground window (`Win+H` fallback if offline model is not installed).
- **Single-instance protection**: Built-in named `Mutex` prevents duplicate orb instances.
- **Antigravity-style conversation drawer**: Built-in list grouped by **Pinned / Running / Idle** with relative timestamps (`3m`, `2h`, `8d`) and active highlight border.
- **Non-focus-stealing orb**: Uses `WS_EX_NOACTIVATE` + `WS_EX_TOOLWINDOW` + periodic `HWND_TOPMOST`.

### Requirements

- Windows 10 / 11 (x64)
- **Google Antigravity** (with plugin sidecar support)
- **Node.js ≥ 20** in `PATH`
- Built-in **.NET Framework 4.x** (`csc.exe` is preinstalled on Windows)

### Quick Start (Build & Install)

#### 1. Clone or download this repository
```powershell
git clone https://github.com/Mason724/agy-orb.git
cd agy-orb
```

#### 2. Add your own avatar image (optional)
Place any square or portrait image next to `build.cmd` named **`avatar.jpg`**.

#### 3. Build `AgyOrb.exe`
Double-click `build.cmd` (or run `.\build.cmd` in PowerShell). It compiles `AgyOrb.exe` in ~1 second using Windows' built-in C# compiler — no Visual Studio or npm install needed.

#### 4. Install the plugin
Copy `plugin/` to `%USERPROFILE%\.gemini\config\plugins\agy-orb\`, then copy `AgyOrb.exe` (and optional `avatar.jpg`) into `%USERPROFILE%\.gemini\antigravity\scratch\agy-orb\`.

```powershell
$pluginDst = "$env:USERPROFILE\.gemini\config\plugins\agy-orb"
$orbDst = "$env:USERPROFILE\.gemini\antigravity\scratch\agy-orb"
New-Item -ItemType Directory -Path $pluginDst, $orbDst -Force | Out-Null
Copy-Item ".\plugin\*" -Destination $pluginDst -Recurse -Force
Copy-Item ".\AgyOrb.exe" -Destination $orbDst -Force
if (Test-Path ".\avatar.jpg") { Copy-Item ".\avatar.jpg" -Destination $orbDst -Force }
```

#### 5. Restart Antigravity
Open **Settings → Plugins**, make sure **Agy Orb** is enabled. The floating orb launches automatically on startup!

### Offline Voice Input Setup (Optional, Recommended)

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

### How to Use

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

### Uninstall

1. Disable or delete `%USERPROFILE%\.gemini\config\plugins\agy-orb\`.
2. Delete `%USERPROFILE%\.gemini\antigravity\scratch\agy-orb\` and `%LOCALAPPDATA%\agy-orb\`.
3. Restart Antigravity.

---

## License

MIT
