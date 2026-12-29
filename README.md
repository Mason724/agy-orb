<p align="center">
  <img src="plugin/assets/logo.svg" width="88" alt="Agy Orb Logo" />
</p>

<h1 align="center">Agy Orb <small>v3.0.0</small></h1>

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

- **WebView2（Chromium + DirectComposition）对话窗大升级（`v3.0.0`）**：对话面板升级为原生 WinForms 托管 `Microsoft.Web.WebView2`（DirectComposition），实现真正零闪烁、零震动的 **8 方向自由缩放**；`DWMWA_COLOR_NONE` 彻底消除系统白边 + **`18 px` 真大圆角**（`CreateRoundRectRgn`）+ 星夜紫粉毛玻璃界面与头像渐变光环；内置 **`WebResourceRequested` 本地图片安全串流**（支持中文/emoji 文件名与表情包渲染）、**按已置顶 / 运行中 / 空闲分组的会话抽屉**、可折叠步骤进度卡片、完整 Markdown + 代码块一键复制、以及**硬件左键即时守门员 + JS `setPointerCapture`** 彻底根治拖曳粘鼠。
- **零第三方手动依赖**：`build.cmd` 自动检测并在缺失时从官方 NuGet 下载 `Microsoft.Web.WebView2` DLL（不污染仓库），一键编译原生 x64 `AgyOrb.exe`。
- **仅调用官方本地 API**：直连 Antigravity 的 `ConversationService`（`ListConversations` / `CreateConversation`），直接读取 `transcript.jsonl`，并通过 `agentapi send-message --as-user` 发送消息。
- **双热键分工 + 独立开关（`F9` / `F10`）**：
  - **`F9`（纯语音输入）**：不打开大对话窗，仅在悬浮球旁弹出**无焦点迷你状态胶囊（`VoicePillWindow`）**，显示录音／识别／已输入状态（`10 px` 安全间距、`Owner` + `HWND_TOPMOST` 永不被头像遮住）。
  - **`F10`（唤出对话窗 + 语音）**：滑出悬浮球并打开对话面板，语音结果直接填入输入框。
  - 两个热键均可在**悬浮球右键菜单**独立勾选启用／停用，停用后立即调用 `UnregisterHotKey` 释放按键给游戏或其他软件，设置自动保存至 `orb-config.json`。
- **零延迟 `SendInput` 直接输入**：默认优先使用 Win32 `SendInput(KEYEVENTF_UNICODE)` 批量一次送出文字（超过 200 字自动每 100 字分批），**完全绕过剪贴簿**——零等待秒出字、不怕其他软件锁剪贴簿、也不覆盖你复制的内容（仅在 `SendInput` 失败时才退回单次剪贴簿粘贴）。
- **离线简繁转换开关**：内置 Win32 `LCMapStringEx` 零依赖简繁转换（保留粤语常用字与标点），支持在**右键菜单**和**对话窗 `繁`/`簡` 按钮**一键切换并持久化（默认繁体中文，可在 `orb-config.json` 或界面切换为简体中文）。
- **一键全自动更新（免 `git`）**：右键 **`检查更新`** 或在设置底部点击即可检测 GitHub 最新版本；发现更新后一键下载源码、校验完整性、自动备份 `.bak`、本地重新编译并重启，失败自动回滚。
- **三语界面切换（繁 / 简 / EN）**：右键菜单 **`語言 / Language`** 与设置窗口均可一键切换 **繁體中文 / 简体中文 / English** 并即时生效，设置保存至 `orb-config.json`（公开版默认简体中文）。
- **可视化参数设置窗口（15 项可调）**：右键 **`⚙ 参数设置…`** 打开深紫玻璃风设置窗，自定义靠边半露偏移、磁吸距离、解除距离、缩回延迟、空闲飞边秒数、防弹冷却、停留弹出延迟、面板自动隐藏秒数、面板宽高、热键开关、简繁输出、胶囊保留时长与显示语言，**免重启即时生效**。
- **磁吸发光提示条 + 防误触保护**：拖动靠近左／右／上边缘时淡入紫粉金渐变发光细条并提亮外环；放手平滑弹滑缩成半露（默认 `52 px`），自带 `650 ms` 防反弹冷却与 `200 ms` 悬停防刷过延迟。
- **原生级零抖动调整大小 + 联动拖拽 + 任意文件/贴图**：按球所在侧自动切换左下角 **`◣`**／右下角 **`◢`** 手把，采用 **Windows 原生 DWM `WM_NCLBUTTONDOWN` 调整大小**（`WM_EXITSIZEMOVE` 自动保存尺寸，真正零震动零撕裂）；拖动标题栏时球与面板同步移动；输入栏左侧 **`+`** 与拖放支持**任意文件**，`Ctrl+V` 支持粘贴截图并显示缩略图/文件卡片预览；语音输入精准**插入当前光标／替换选中文本**；设置内提供 **`头像半露时对话窗贴齐边框`** 开关与 **`检查更新`** 按钮（右键菜单亦可直接检查更新）。
- **中文输入法（IME）候选窗精准定位修复**：启用 `imm32.dll` `ImmSetCompositionWindow` / `ImmSetCandidateWindow` 实时跟随光标，并在对话窗激活时暂停后台轮询 `HWND_TOPMOST` 抢层，解决透明置顶窗下 Rime／仓颉／速成／拼音候选窗被遮挡或失踪问题。
- **可自由调整大小的对话面板 + 20 秒自动隐藏**：右下角内置低调拖拉手把（`◢`，最小 `300×360`），拖动结束自动保存尺寸至 `orb-config.json`；无操作 20 秒自动收起面板（录音／转写中、发送中、任务执行中、鼠标停留或正在输入草稿时自动暂停）。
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

未配置本地模型时，按 **`F9`**／**`F10`** 或点击 🎤 会自动回退到 Windows 内置语音输入（`Win+H`）。如需**更快、完全离线且支持粤语／普通话／英文**的识别体验：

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
3. 在任意软件按 **`F9`** 开始录音（高音提示），再按 **`F9`** 结束并离线转写（中音提示 → 完成高音提示），文字会通过 `SendInput` 毫秒级直接输入到原光标位置！

### 常用操作

| 操作 | 效果 |
| --- | --- |
| **任意位置按 `F9`** | 纯语音输入（不打开大窗，弹出迷你胶囊），完成后零延迟 `SendInput` 输入回原光标位置 |
| **任意位置按 `F10`** | 滑出悬浮球并唤出对话窗，直接进行语音输入到输入框 |
| **右键开关 `F9` / `F10`** | 独立启用／停用对应全局热键，停用即释放按键 |
| **点击 `繁` / `簡`（或右键）** | 一键切换离线语音输出为繁体中文／简体中文并自动保存 |
| **拖动面板右下角 `◢`** | 自由调整对话窗大小（最小 `300×360`），自动记忆尺寸 |
| **鼠标移至边缘悬浮球** | 从屏幕左／右／上边缘平滑滑出 |
| **鼠标移开** | 约 400 ms 后自动缩回停靠边缘并露出**一半头像**（右键可开关） |
| **按住拖动悬浮球** | 支持多显示器自由移动；距左／右／上边缘 ≤ 20 px 自动吸附，拖离 > 28 px 解除停靠，位置自动保存至 `orb-config.json` |
| **单击悬浮球** | 展开／收起毛玻璃对话面板（按停靠边智能决定展开方向） |
| **面板 20 秒无操作** | 自动收起面板并缩回靠边悬浮球（录音／转写中、发送中、任务执行中、鼠标停留或正在输入草稿时不触发） |
| **点击顶部 `▾` 标题栏** | 打开 Antigravity 同款会话切换列表（已置顶 / 运行中 / 空闲） |
| **点击 `+`** | 新建对话 |
| **点击 🎤** | 直接在面板输入框内进行语音输入 |
| **`Enter` / `Shift+Enter`** | 发送消息 / 换行 |
| **`Esc`** | 收起对话面板 |

### 卸载

1. 禁用或删除 `%USERPROFILE%\.gemini\config\plugins\agy-orb\`。
2. 删除 `%USERPROFILE%\.gemini\antigravity\scratch\agy-orb\` 与 `%LOCALAPPDATA%\agy-orb\`。
3. 重启 Antigravity。

---

## English

- **WebView2 (Chromium + DirectComposition) Upgrade (`v3.0.0`)**: Chat panel is now a native WinForms-hosted `Microsoft.Web.WebView2` window with **zero-flicker, zero-jitter 8-direction resizing**; `DWMWA_COLOR_NONE` removes system borders with **true `18 px` rounded corners** (`CreateRoundRectRgn`), starry deep-violet glassmorphism, gradient avatar ring, **`WebResourceRequested` local image streaming** (handles Unicode/emoji filenames & sticker packs), **Pinned / Running / Idle conversation drawer**, collapsible step progress card, full Markdown with copy buttons, and **hardware left-button guard + JS `setPointerCapture`** to eliminate sticky dragging.
- **Automated build dependencies**: `build.cmd` automatically downloads `Microsoft.Web.WebView2` from official NuGet if DLLs are missing (zero binaries committed to git) and builds native x64 `AgyOrb.exe`.
- **Official local APIs only**: Connects directly to Antigravity's `ConversationService` (`ListConversations` / `CreateConversation`), reads `transcript.jsonl`, and sends messages via `agentapi send-message --as-user`.
- **Dual Hotkeys + Independent Toggles (`F9` / `F10`)**:
  - **`F9` (Voice-only mode)**: Keeps the chat panel closed and shows a sleek non-focusable **mini voice pill (`VoicePillWindow`)** beside the orb (`10 px` gap, `Owner` + `HWND_TOPMOST` so it never hides behind the orb).
  - **`F10` (Summon Panel + Voice)**: Slides out the orb, opens the chat panel, and records directly into the input box.
  - Toggle `F9` and `F10` independently from the **right-click menu** — disabling immediately calls `UnregisterHotKey` to free the key for games/other apps, persisted in `orb-config.json`.
- **Zero-wait `SendInput` direct typing**: Uses Win32 `SendInput(KEYEVENTF_UNICODE)` in a single batch (or 100-char batches for >200 chars), **bypassing the clipboard completely** — instant output, immune to clipboard lockers, and never overwrites your clipboard (falls back to a single Win32 clipboard paste only if `SendInput` returns `0`).
- **Offline Simplified / Traditional Chinese switch**: Built-in Win32 `LCMapStringEx` conversion (preserves Cantonese characters & punctuation), toggleable from the **right-click menu** or the **`繁`/`簡` button** in the chat panel (persisted in `orb-config.json`).
- **One-click self-update (no `git` needed)**: Click **`Check for Updates`** in the right-click menu or Settings to check GitHub; if a newer version exists, automatically downloads source, verifies integrity, backs up `.bak`, rebuilds locally, and relaunches — rolling back automatically on failure.
- **Tri-lingual UI (繁 / 简 / EN)**: Switch instantly between **繁體中文**, **简体中文**, and **English** from either the right-click **`語言 / Language`** submenu or the Settings window (saved in `orb-config.json`; public repo defaults to `zh-Hans`).
- **Visual Settings Window (15 live-tunable parameters)**: Open **`⚙ Settings…`** from the right-click menu to customize edge peek offset, snap/undock thresholds, hide delay, idle auto-dock seconds, post-tuck cooldown, hover dwell delay, panel auto-hide seconds, panel size, hotkey toggles, voice SC/TC output, pill duration, and UI language — **all applied live without restart**.
- **Magnetic edge-snap glow bar & anti-bounce protection**: Shows a smooth gradient glow bar (`EdgeSnapHintWindow`) and boosts the orb ring when dragging into a snap zone; eases into half-orb peek (`52 px`) with a `650 ms` post-tuck cooldown and `200 ms` hover dwell filter.
- **Native DWM zero-jitter resize, linked dragging & any-file/image attachments**: Smart corner grip (**`◣`** bottom-left when orb is on right, **`◢`** bottom-right when orb is on left) powered by **native Windows `WM_NCLBUTTONDOWN` resizing** (`WM_EXITSIZEMOVE` auto-saves size — zero shake, zero tearing); dragging the header moves orb & panel together; left-side **`+`** button & drag-and-drop accept **any file**, and `Ctrl+V` pastes clipboard screenshots with thumbnail/file chip previews; voice input accurately **inserts at caret / replaces selected text**; includes a **`Snap panel flush to edge when orb is tucked`** toggle and background **`Check for Updates`** button (in both Settings and right-click menu).
- **IME candidate window fix**: Uses `imm32.dll` (`ImmSetCompositionWindow` / `ImmSetCandidateWindow`) to track the caret in real time and skips background `HWND_TOPMOST` promotion while the chat panel is active so Rime / Cangjie / Quick / Pinyin candidate windows always display properly.
- **Resizable chat panel + 20s smart auto-hide**: Drag the subtle bottom-right **`◢`** grip (min `300×360`, size saved in `orb-config.json`). Automatically collapses after 20 seconds of inactivity unless recording, transcribing, sending, running a task, hovering, or typing a draft.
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

Without a local model, pressing **`F9`** / **`F10`** or clicking 🎤 gracefully falls back to Windows Voice Typing (`Win+H`). For **faster, fully offline Cantonese / Mandarin / English recognition**:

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
3. Press **`F9`** anywhere to start recording (high beep), press **`F9`** again to stop & transcribe (mid beep → done high beep), and text is instantly typed at your original cursor via `SendInput`!

### How to Use

| Action | Result |
| --- | --- |
| **Press `F9` anywhere** | Voice-only mode with mini status pill (panel stays closed); types instantly via `SendInput` |
| **Press `F10` anywhere** | Slides out orb, opens chat panel, and records directly into the input box |
| **Right-click `F9` / `F10` toggles** | Independently enable/disable each hotkey and release it when off |
| **Click `繁` / `簡` (or right-click)** | Switch offline voice output between Traditional and Simplified Chinese |
| **Drag bottom-right `◢` grip** | Freely resize the chat panel (min `300×360`), saved automatically |
| **Hover edge orb** | Smoothly slides out from the left / right / top screen edge |
| **Move mouse away** | Auto-tucks after ~400 ms showing **half the orb** (`52 px`, toggleable in right-click menu) |
| **Drag the orb** | Move freely across monitors; snaps within 20 px of left/right/top edge, undocks past 28 px, saved in `orb-config.json` |
| **Single-click orb** | Open / close the floating chat panel (smart expand direction based on docked edge) |
| **Auto-hide panel** | Automatically collapses after 20 s of inactivity (unless recording, sending, running a task, hovering, or typing) |
| **Click `▾` title bar** | Open the Antigravity-style conversation switcher (Pinned / Running / Idle) |
| **Click `+`** | Start a new conversation |
| **Click 🎤** | Toggle voice input directly into the panel input box |
| **Enter / Shift+Enter** | Send message / insert newline |
| **Esc** | Collapse chat panel |

### Uninstall

1. Disable or delete `%USERPROFILE%\.gemini\config\plugins\agy-orb\`.
2. Delete `%USERPROFILE%\.gemini\antigravity\scratch\agy-orb\` and `%LOCALAPPDATA%\agy-orb\`.
3. Restart Antigravity.

---

## License

MIT
