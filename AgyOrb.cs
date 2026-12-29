using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AgyOrb
{
    public class RuntimeInfo
    {
        public int port = 0;
        public string token = "";
    }

    public class OrbConfig
    {
        public double left = -1;
        public double top = -1;
        public bool autoHideEdge = true;
        public string selectedModel = "";
        public string dockEdge = "none";
        public string voiceScript = "traditional";
        public bool enableF9 = true;
        public bool enableF10 = true;
        public double panelWidth = 0;
        public double panelHeight = 0;
    }

    public class StepItem
    {
        public string title = "";
        public string status = "pending";
    }

    public class ChatMessage
    {
        public string id = "";
        public string role = "";
        public string text = "";
    }

    public class SessionItem
    {
        public string id = "";
        public string title = "";
        public string runState = "";
        public string updateTime = "";
        public bool pinned = false;
        public override string ToString()
        {
            string prefix = (runState == "RUN_STATE_RUNNING") ? "● " : "";
            return prefix + title;
        }
        public string RelativeTime()
        {
            if (string.IsNullOrEmpty(updateTime)) return "";
            DateTime dt;
            if (!DateTime.TryParse(updateTime, out dt)) return "";
            TimeSpan span = DateTime.UtcNow - dt.ToUniversalTime();
            if (span.TotalMinutes < 1) return "now";
            if (span.TotalMinutes < 60) return ((int)span.TotalMinutes) + "m";
            if (span.TotalHours < 24) return ((int)span.TotalHours) + "h";
            return ((int)span.TotalDays) + "d";
        }
    }

    static class NativeMethods
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const int WM_HOTKEY = 0x0312;
        public const int HOTKEY_ID_VOICE = 0x4156;
        public const int HOTKEY_ID_SUMMON_VOICE = 0x4157;
        public const uint MOD_NONE = 0x0000;
        public const uint MOD_ALT = 0x0001;
        public const uint VK_V = 0x56;
        public const uint VK_F9 = 0x78;
        public const uint VK_F10 = 0x79;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        public const byte VK_LWIN = 0x5B;
        public const byte VK_H = 0x48;
        public const byte VK_CONTROL = 0x11;
        public const byte VK_RETURN = 0x0D;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint KEYEVENTF_UNICODE = 0x0004;
        public const uint INPUT_KEYBOARD = 1;
        public const uint CF_UNICODETEXT = 13;
        public const uint GMEM_MOVEABLE = 0x0002;

        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool OpenClipboard(IntPtr hWndNewOwner);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool EmptyClipboard();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool CloseClipboard();

        [DllImport("user32.dll")]
        public static extern IntPtr GetOpenClipboardWindow();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr GlobalLock(IntPtr hMem);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GlobalUnlock(IntPtr hMem);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr GlobalFree(IntPtr hMem);

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public INPUTUNION U;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct INPUTUNION
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;
            [FieldOffset(0)]
            public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        public static string DescribeClipboardOwner()
        {
            try
            {
                IntPtr h = GetOpenClipboardWindow();
                if (h == IntPtr.Zero) return "none";
                uint pid = 0;
                GetWindowThreadProcessId(h, out pid);
                StringBuilder sb = new StringBuilder(256);
                GetWindowText(h, sb, sb.Capacity);
                string procName = "?";
                try
                {
                    if (pid > 0) procName = System.Diagnostics.Process.GetProcessById((int)pid).ProcessName;
                }
                catch { }
                return "hwnd=" + h + " pid=" + pid + " proc=" + procName + " title=\"" + sb.ToString() + "\"";
            }
            catch (Exception ex)
            {
                return "error:" + ex.Message;
            }
        }

        public static bool SetClipboardTextWin32(string text, int maxRetries, int delayMs)
        {
            if (text == null) text = "";
            byte[] bytes = Encoding.Unicode.GetBytes(text + "\0");
            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                bool opened = false;
                try
                {
                    if (!OpenClipboard(IntPtr.Zero))
                    {
                        System.Threading.Thread.Sleep(delayMs);
                        continue;
                    }
                    opened = true;
                    if (!EmptyClipboard())
                    {
                        CloseClipboard();
                        opened = false;
                        System.Threading.Thread.Sleep(delayMs);
                        continue;
                    }
                    IntPtr hGlobal = GlobalAlloc(GMEM_MOVEABLE, new UIntPtr((uint)bytes.Length));
                    if (hGlobal == IntPtr.Zero)
                    {
                        CloseClipboard();
                        opened = false;
                        System.Threading.Thread.Sleep(delayMs);
                        continue;
                    }
                    IntPtr ptr = GlobalLock(hGlobal);
                    if (ptr == IntPtr.Zero)
                    {
                        GlobalFree(hGlobal);
                        CloseClipboard();
                        opened = false;
                        System.Threading.Thread.Sleep(delayMs);
                        continue;
                    }
                    Marshal.Copy(bytes, 0, ptr, bytes.Length);
                    GlobalUnlock(hGlobal);
                    if (SetClipboardData(CF_UNICODETEXT, hGlobal) == IntPtr.Zero)
                    {
                        GlobalFree(hGlobal);
                        CloseClipboard();
                        opened = false;
                        System.Threading.Thread.Sleep(delayMs);
                        continue;
                    }
                    // Ownership transferred to the OS after SetClipboardData succeeds
                    CloseClipboard();
                    return true;
                }
                catch
                {
                    if (opened)
                    {
                        try { CloseClipboard(); } catch { }
                    }
                    System.Threading.Thread.Sleep(delayMs);
                }
            }
            return false;
        }

        public static uint TypeUnicodeText(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            const int batchCharLimit = 100;
            bool useBatching = text.Length > 200;
            uint totalSent = 0;
            int cbSize = Marshal.SizeOf(typeof(INPUT));
            List<INPUT> inputs = new List<INPUT>(Math.Min(text.Length, batchCharLimit) * 2);

            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == '\r')
                {
                    if (i + 1 < text.Length && text[i + 1] == '\n') i++;
                    INPUT down = new INPUT { type = INPUT_KEYBOARD };
                    down.U.ki.wVk = VK_RETURN;
                    INPUT up = new INPUT { type = INPUT_KEYBOARD };
                    up.U.ki.wVk = VK_RETURN;
                    up.U.ki.dwFlags = KEYEVENTF_KEYUP;
                    inputs.Add(down);
                    inputs.Add(up);
                }
                else if (ch == '\n')
                {
                    INPUT down = new INPUT { type = INPUT_KEYBOARD };
                    down.U.ki.wVk = VK_RETURN;
                    INPUT up = new INPUT { type = INPUT_KEYBOARD };
                    up.U.ki.wVk = VK_RETURN;
                    up.U.ki.dwFlags = KEYEVENTF_KEYUP;
                    inputs.Add(down);
                    inputs.Add(up);
                }
                else
                {
                    INPUT down = new INPUT { type = INPUT_KEYBOARD };
                    down.U.ki.wScan = ch;
                    down.U.ki.dwFlags = KEYEVENTF_UNICODE;
                    INPUT up = new INPUT { type = INPUT_KEYBOARD };
                    up.U.ki.wScan = ch;
                    up.U.ki.dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP;
                    inputs.Add(down);
                    inputs.Add(up);
                }

                if (useBatching && inputs.Count >= batchCharLimit * 2)
                {
                    INPUT[] batch = inputs.ToArray();
                    totalSent += SendInput((uint)batch.Length, batch, cbSize);
                    inputs.Clear();
                }
            }

            if (inputs.Count > 0)
            {
                INPUT[] arr = inputs.ToArray();
                totalSent += SendInput((uint)arr.Length, arr, cbSize);
            }
            return totalSent;
        }

        [DllImport("winmm.dll", CharSet = CharSet.Auto)]
        public static extern int mciSendString(string command, StringBuilder buffer, int bufferSize, IntPtr hwndCallback);

        [DllImport("winmm.dll", CharSet = CharSet.Auto)]
        public static extern bool mciGetErrorString(int errorCode, StringBuilder errorText, int errorTextSize);

        public static string GetMciError(int errorCode)
        {
            try
            {
                StringBuilder sb = new StringBuilder(256);
                if (mciGetErrorString(errorCode, sb, sb.Capacity)) return sb.ToString();
            }
            catch { }
            return "Unknown MCI error";
        }

        public static void LogOrb(string message)
        {
            try
            {
                string logPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "orb.log");
                File.AppendAllText(logPath, DateTime.Now.ToString("s") + " " + message + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }

        public static void PlayBeep(int frequency, int durationMs)
        {
            Task.Factory.StartNew(() =>
            {
                try
                {
                    Console.Beep(frequency, durationMs);
                }
                catch { }
            });
        }

        public static void TriggerVoiceTyping()
        {
            keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
            keybd_event(VK_H, 0, 0, UIntPtr.Zero);
            System.Threading.Thread.Sleep(40);
            keybd_event(VK_H, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        public const uint MONITOR_DEFAULTTONEAREST = 2;

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        public static Rect GetWorkAreaForPoint(int screenX, int screenY, double dpiX, double dpiY)
        {
            try
            {
                POINT pt = new POINT { X = screenX, Y = screenY };
                IntPtr hMon = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
                if (hMon != IntPtr.Zero)
                {
                    MONITORINFO mi = new MONITORINFO();
                    mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                    if (GetMonitorInfo(hMon, ref mi))
                    {
                        double dx = dpiX > 0 ? dpiX : 1.0;
                        double dy = dpiY > 0 ? dpiY : 1.0;
                        return new Rect(
                            mi.rcWork.Left / dx,
                            mi.rcWork.Top / dy,
                            (mi.rcWork.Right - mi.rcWork.Left) / dx,
                            (mi.rcWork.Bottom - mi.rcWork.Top) / dy);
                    }
                }
            }
            catch { }
            return SystemParameters.WorkArea;
        }

        public const uint LCMAP_SIMPLIFIED_CHINESE = 0x02000000;
        public const uint LCMAP_TRADITIONAL_CHINESE = 0x04000000;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int LCMapStringEx(
            string lpLocaleName,
            uint dwMapFlags,
            string lpSrcStr,
            int cchSrc,
            char[] lpDestStr,
            int cchDest,
            IntPtr lpVersionInformation,
            IntPtr lpReserved,
            IntPtr sortHandle);

        public static string ConvertChineseScript(string text, bool toTraditional)
        {
            if (string.IsNullOrEmpty(text)) return text;
            try
            {
                uint flags = toTraditional ? LCMAP_TRADITIONAL_CHINESE : LCMAP_SIMPLIFIED_CHINESE;
                int len = LCMapStringEx("zh-CN", flags, text, text.Length, null, 0, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                if (len <= 0) return text;
                char[] buf = new char[len];
                int res = LCMapStringEx("zh-CN", flags, text, text.Length, buf, buf.Length, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                return res > 0 ? new string(buf, 0, res) : text;
            }
            catch
            {
                return text;
            }
        }

        public static void SendCtrlV()
        {
            keybd_event(VK_CONTROL, 0, 0, UIntPtr.Zero);
            keybd_event((byte)VK_V, 0, 0, UIntPtr.Zero);
            System.Threading.Thread.Sleep(40);
            keybd_event((byte)VK_V, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }
    }

    public class Program
    {
        private static System.Threading.Mutex singleInstanceMutex;

        [STAThread]
        public static void Main()
        {
            bool createdNew;
            singleInstanceMutex = new System.Threading.Mutex(true, @"Local\AgyOrb_SingleInstance_Mutex", out createdNew);
            if (!createdNew)
            {
                return;
            }
            ServicePointManager.Expect100Continue = false;
            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.DispatcherUnhandledException += (s, e) =>
            {
                try
                {
                    string logPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "orb.log");
                    File.AppendAllText(logPath, DateTime.Now.ToString("s") + " " + e.Exception + Environment.NewLine, Encoding.UTF8);
                }
                catch { }
                e.Handled = true;
            };
            OrbWindow orb = new OrbWindow();
            orb.Show();
            try
            {
                app.Run();
            }
            finally
            {
                try { singleInstanceMutex.ReleaseMutex(); } catch { }
                try { singleInstanceMutex.Dispose(); } catch { }
            }
        }
    }

    public class SidecarClient
    {
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        private readonly string runtimePath;

        public SidecarClient()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            runtimePath = System.IO.Path.Combine(localApp, "agy-orb", "runtime.json");
            json.MaxJsonLength = 16 * 1024 * 1024;
        }

        public RuntimeInfo LoadRuntime()
        {
            try
            {
                if (!File.Exists(runtimePath)) return null;
                string raw = File.ReadAllText(runtimePath, Encoding.UTF8);
                Dictionary<string, object> dict = json.Deserialize<Dictionary<string, object>>(raw);
                if (dict == null) return null;
                RuntimeInfo info = new RuntimeInfo();
                if (dict.ContainsKey("port")) info.port = Convert.ToInt32(dict["port"]);
                if (dict.ContainsKey("token") && dict["token"] != null) info.token = dict["token"].ToString();
                if (info.port <= 0 || string.IsNullOrEmpty(info.token)) return null;
                return info;
            }
            catch
            {
                return null;
            }
        }

        public Dictionary<string, object> GetState(RuntimeInfo rt)
        {
            if (rt == null) return null;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + rt.port + "/api/state?slot=primary");
            req.Method = "GET";
            req.Timeout = 3500;
            req.Headers["Authorization"] = "Bearer " + rt.token;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                string body = sr.ReadToEnd();
                return json.Deserialize<Dictionary<string, object>>(body);
            }
        }

        public bool SendMessage(RuntimeInfo rt, string text, string model)
        {
            if (rt == null || string.IsNullOrWhiteSpace(text)) return false;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + rt.port + "/api/messages");
            req.Method = "POST";
            req.ContentType = "application/json; charset=utf-8";
            req.Timeout = 10000;
            req.Headers["Authorization"] = "Bearer " + rt.token;
            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["text"] = text;
            payload["slotId"] = "primary";
            if (!string.IsNullOrEmpty(model)) payload["model"] = model;
            byte[] bytes = Encoding.UTF8.GetBytes(json.Serialize(payload));
            req.ContentLength = bytes.Length;
            using (Stream s = req.GetRequestStream())
            {
                s.Write(bytes, 0, bytes.Length);
            }
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                return ((int)resp.StatusCode >= 200 && (int)resp.StatusCode < 300);
            }
        }

        public bool NewSession(RuntimeInfo rt)
        {
            if (rt == null) return false;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + rt.port + "/api/sessions/new");
            req.Method = "POST";
            req.ContentType = "application/json; charset=utf-8";
            req.Timeout = 8000;
            req.Headers["Authorization"] = "Bearer " + rt.token;
            byte[] bytes = Encoding.UTF8.GetBytes("{\"slotId\":\"primary\"}");
            req.ContentLength = bytes.Length;
            using (Stream s = req.GetRequestStream())
            {
                s.Write(bytes, 0, bytes.Length);
            }
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                return ((int)resp.StatusCode >= 200 && (int)resp.StatusCode < 300);
            }
        }

        public bool SelectSession(RuntimeInfo rt, string conversationId)
        {
            if (rt == null || string.IsNullOrEmpty(conversationId)) return false;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + rt.port + "/api/sessions/select");
            req.Method = "POST";
            req.ContentType = "application/json; charset=utf-8";
            req.Timeout = 8000;
            req.Headers["Authorization"] = "Bearer " + rt.token;
            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["slotId"] = "primary";
            payload["conversationId"] = conversationId;
            byte[] bytes = Encoding.UTF8.GetBytes(json.Serialize(payload));
            req.ContentLength = bytes.Length;
            using (Stream s = req.GetRequestStream())
            {
                s.Write(bytes, 0, bytes.Length);
            }
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                return ((int)resp.StatusCode >= 200 && (int)resp.StatusCode < 300);
            }
        }
    }

    public class ChatPanelWindow : Window
    {
        private readonly OrbWindow ownerOrb;
        private readonly Border outerCard;
        private readonly ScaleTransform panelScale;
        private readonly StackPanel msgPanel;
        private readonly ScrollViewer scrollViewer;
        private readonly TextBox inputBox;
        private readonly Button sendBtn;
        private readonly TextBlock statusLabel;
        private readonly Ellipse statusDot;
        private readonly Button sessionBtn;
        private readonly Border stepsCard;
        private readonly StackPanel stepsPanel;
        private string lastStepsSignature = "";
        private readonly Button modelBtn;
        private readonly ScrollViewer sessionDrawer;
        private readonly StackPanel sessionListPanel;
        private bool sessionDrawerOpen = false;
        private List<SessionItem> cachedSessions = new List<SessionItem>();
        private string cachedActiveId = "";
        private readonly Button micBtn;
        private readonly Button scriptBtn;
        private bool isRecordingVoice = false;
        private bool isTranscribingVoice = false;
        public bool IsVoiceBusy { get { return isRecordingVoice || isTranscribingVoice; } }
        private string voiceWavPath = "";
        private string lastRenderSignature = "";
        private bool isSending = false;
        private readonly DispatcherTimer autoHideTimer;

        public ChatPanelWindow(OrbWindow orb, ImageSource avatarSource)
        {
            this.ownerOrb = orb;
            this.Title = "Agy Orb";
            this.Width = 396;
            this.Height = 540;
            this.MinWidth = 300;
            this.MinHeight = 360;
            this.MaxWidth = 960;
            this.MaxHeight = 1080;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.Topmost = true;
            this.ShowInTaskbar = false;
            this.ResizeMode = ResizeMode.NoResize;

            Border outer = new Border();
            this.outerCard = outer;
            outer.Margin = new Thickness(14);
            outer.CornerRadius = new CornerRadius(22);
            outer.RenderTransformOrigin = new Point(0.5, 0.5);
            panelScale = new ScaleTransform(0.92, 0.92);
            outer.RenderTransform = panelScale;
            outer.Opacity = 0;
            outer.Background = new SolidColorBrush(Color.FromArgb(242, 18, 15, 34));
            outer.BorderThickness = new Thickness(1.6);
            outer.BorderBrush = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(215, 167, 139, 250), 0.0),
                    new GradientStop(Color.FromArgb(190, 244, 114, 182), 0.55),
                    new GradientStop(Color.FromArgb(190, 251, 191, 36), 1.0)
                },
                new Point(0, 0), new Point(1, 1));
            outer.Effect = new DropShadowEffect
            {
                Color = Color.FromRgb(110, 70, 200),
                BlurRadius = 22,
                ShadowDepth = 4,
                Opacity = 0.52
            };

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(58) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Header
            Border header = new Border();
            header.CornerRadius = new CornerRadius(20, 20, 0, 0);
            header.Background = new SolidColorBrush(Color.FromArgb(110, 42, 30, 76));
            header.BorderBrush = new SolidColorBrush(Color.FromArgb(60, 196, 181, 253));
            header.BorderThickness = new Thickness(0, 0, 0, 1);
            header.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) this.DragMove(); };

            Grid headerGrid = new Grid();
            headerGrid.Margin = new Thickness(14, 0, 10, 0);
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Ellipse miniAvatar = new Ellipse();
            miniAvatar.Width = 34;
            miniAvatar.Height = 34;
            miniAvatar.StrokeThickness = 1.5;
            miniAvatar.Stroke = new SolidColorBrush(Color.FromRgb(196, 181, 253));
            if (avatarSource != null)
            {
                ImageBrush ib = new ImageBrush(avatarSource);
                ib.Stretch = Stretch.UniformToFill;
                ib.AlignmentY = AlignmentY.Top;
                ib.Viewbox = new Rect(0.06, 0.03, 0.88, 0.72);
                miniAvatar.Fill = ib;
            }
            Grid.SetColumn(miniAvatar, 0);
            headerGrid.Children.Add(miniAvatar);

            StackPanel titleStack = new StackPanel();
            titleStack.VerticalAlignment = VerticalAlignment.Center;
            titleStack.Margin = new Thickness(10, 0, 0, 0);
            TextBlock titleText = new TextBlock();
            titleText.Text = "Agy Orb";
            titleText.Foreground = new SolidColorBrush(Color.FromRgb(245, 240, 255));
            titleText.FontSize = 14;
            titleText.FontWeight = FontWeights.SemiBold;
            titleText.FontFamily = new FontFamily("Microsoft JhengHei UI");

            StackPanel subRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
            statusDot = new Ellipse { Width = 7, Height = 7, Fill = new SolidColorBrush(Color.FromRgb(52, 211, 153)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) };
            statusLabel = new TextBlock { Text = "待機中", Foreground = new SolidColorBrush(Color.FromRgb(196, 181, 253)), FontSize = 11, FontFamily = new FontFamily("Microsoft JhengHei UI") };
            subRow.Children.Add(statusDot);
            subRow.Children.Add(statusLabel);

            titleStack.Children.Add(titleText);
            titleStack.Children.Add(subRow);
            Grid.SetColumn(titleStack, 1);
            headerGrid.Children.Add(titleStack);

            StackPanel btnRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Button newBtn = MakeIconButton("+", "開啟新對話");
            newBtn.Click += (s, e) => ownerOrb.RequestNewSession();
            Button closeBtn = MakeIconButton("×", "收起對話窗");
            closeBtn.Click += (s, e) => this.Hide();
            btnRow.Children.Add(newBtn);
            btnRow.Children.Add(closeBtn);
            Grid.SetColumn(btnRow, 2);
            headerGrid.Children.Add(btnRow);

            header.Child = headerGrid;
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            // Conversation selector row (dark violet glass button + popup menu)
            Border selectorBar = new Border();
            selectorBar.Padding = new Thickness(12, 6, 12, 6);
            selectorBar.Background = new SolidColorBrush(Color.FromArgb(65, 28, 22, 52));
            selectorBar.BorderBrush = new SolidColorBrush(Color.FromArgb(40, 196, 181, 253));
            selectorBar.BorderThickness = new Thickness(0, 0, 0, 1);

            sessionBtn = new Button();
            sessionBtn.Content = "載入對話清單中…  ▾";
            sessionBtn.FontSize = 12;
            sessionBtn.FontFamily = new FontFamily("Microsoft JhengHei UI");
            sessionBtn.Height = 30;
            sessionBtn.Padding = new Thickness(12, 4, 12, 4);
            sessionBtn.Foreground = new SolidColorBrush(Color.FromRgb(237, 233, 254));
            sessionBtn.Background = new SolidColorBrush(Color.FromArgb(200, 40, 32, 72));
            sessionBtn.BorderBrush = new SolidColorBrush(Color.FromArgb(110, 167, 139, 250));
            sessionBtn.BorderThickness = new Thickness(1);
            sessionBtn.Cursor = Cursors.Hand;
            sessionBtn.HorizontalContentAlignment = HorizontalAlignment.Left;
            sessionBtn.ToolTip = "點擊選擇要切換的 Antigravity 對話";
            sessionBtn.Template = MakeRoundedButtonTemplate(10);
            sessionBtn.Click += (s, e) => ToggleSessionDrawer();
            selectorBar.Child = sessionBtn;
            Grid.SetRow(selectorBar, 1);
            root.Children.Add(selectorBar);

            // Live long-task steps checklist card
            stepsCard = new Border();
            stepsCard.Visibility = Visibility.Collapsed;
            stepsCard.Margin = new Thickness(12, 8, 12, 0);
            stepsCard.Padding = new Thickness(10, 8, 10, 8);
            stepsCard.CornerRadius = new CornerRadius(12);
            stepsCard.Background = new SolidColorBrush(Color.FromArgb(200, 30, 25, 56));
            stepsCard.BorderBrush = new SolidColorBrush(Color.FromArgb(115, 167, 139, 250));
            stepsCard.BorderThickness = new Thickness(1);
            stepsPanel = new StackPanel();
            stepsCard.Child = stepsPanel;
            Grid.SetRow(stepsCard, 2);
            root.Children.Add(stepsCard);

            // Messages area
            scrollViewer = new ScrollViewer();
            scrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            scrollViewer.Padding = new Thickness(12, 10, 12, 10);
            msgPanel = new StackPanel();
            scrollViewer.Content = msgPanel;
            Grid.SetRow(scrollViewer, 3);
            root.Children.Add(scrollViewer);

            // Antigravity-style in-panel conversation list drawer
            sessionDrawer = new ScrollViewer();
            sessionDrawer.Visibility = Visibility.Collapsed;
            sessionDrawer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sessionDrawer.Padding = new Thickness(10, 8, 10, 10);
            sessionDrawer.Background = new SolidColorBrush(Color.FromArgb(245, 16, 14, 30));
            sessionListPanel = new StackPanel();
            sessionDrawer.Content = sessionListPanel;
            Grid.SetRow(sessionDrawer, 3);
            root.Children.Add(sessionDrawer);

            // Input bar
            Border inputWrap = new Border();
            inputWrap.Margin = new Thickness(12, 4, 12, 12);
            inputWrap.Padding = new Thickness(10, 6, 6, 6);
            inputWrap.CornerRadius = new CornerRadius(15);
            inputWrap.Background = new SolidColorBrush(Color.FromArgb(180, 32, 26, 56));
            inputWrap.BorderBrush = new SolidColorBrush(Color.FromArgb(110, 167, 139, 250));
            inputWrap.BorderThickness = new Thickness(1);

            Grid inputGrid = new Grid();
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            inputBox = new TextBox();
            inputBox.Background = Brushes.Transparent;
            inputBox.Foreground = new SolidColorBrush(Color.FromRgb(245, 240, 255));
            inputBox.CaretBrush = new SolidColorBrush(Color.FromRgb(244, 114, 182));
            inputBox.BorderThickness = new Thickness(0);
            inputBox.FontSize = 13;
            inputBox.FontFamily = new FontFamily("Microsoft JhengHei UI");
            inputBox.AcceptsReturn = true;
            inputBox.TextWrapping = TextWrapping.Wrap;
            inputBox.MaxHeight = 90;
            inputBox.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            inputBox.VerticalContentAlignment = VerticalAlignment.Center;
            inputBox.PreviewKeyDown += InputBox_PreviewKeyDown;
            Grid.SetColumn(inputBox, 0);
            inputGrid.Children.Add(inputBox);

            modelBtn = new Button();
            modelBtn.Content = "模型 ▾";
            modelBtn.ToolTip = "選擇發送訊息時使用的模型";
            modelBtn.Height = 30;
            modelBtn.Padding = new Thickness(8, 0, 8, 0);
            modelBtn.Margin = new Thickness(6, 0, 0, 0);
            modelBtn.Foreground = new SolidColorBrush(Color.FromRgb(221, 214, 254));
            modelBtn.Background = new SolidColorBrush(Color.FromArgb(95, 58, 45, 102));
            modelBtn.FontSize = 11;
            modelBtn.FontFamily = new FontFamily("Microsoft JhengHei UI");
            modelBtn.BorderThickness = new Thickness(0);
            modelBtn.Cursor = Cursors.Hand;
            modelBtn.Template = MakeRoundedButtonTemplate(10);
            modelBtn.VerticalAlignment = VerticalAlignment.Bottom;
            modelBtn.Click += (s, e) => OpenModelMenu();
            Grid.SetColumn(modelBtn, 1);
            inputGrid.Children.Add(modelBtn);

            micBtn = new Button();
            micBtn.Content = "🎤";
            micBtn.ToolTip = "語音輸入（全局快捷鍵 F9，支援廣東話／國語／英文）";
            micBtn.Width = 32;
            micBtn.Height = 30;
            micBtn.Margin = new Thickness(5, 0, 0, 0);
            micBtn.Foreground = new SolidColorBrush(Color.FromRgb(245, 240, 255));
            micBtn.Background = new SolidColorBrush(Color.FromArgb(110, 139, 92, 246));
            micBtn.FontSize = 13;
            micBtn.BorderThickness = new Thickness(0);
            micBtn.Cursor = Cursors.Hand;
            micBtn.Template = MakeRoundedButtonTemplate(11);
            micBtn.VerticalAlignment = VerticalAlignment.Bottom;
            micBtn.Click += (s, e) => StartVoiceInput();
            Grid.SetColumn(micBtn, 2);
            inputGrid.Children.Add(micBtn);

            scriptBtn = new Button();
            scriptBtn.Content = "繁";
            scriptBtn.ToolTip = "點擊切換語音輸出：繁體中文／簡體中文";
            scriptBtn.Width = 26;
            scriptBtn.Height = 30;
            scriptBtn.Margin = new Thickness(4, 0, 0, 0);
            scriptBtn.Foreground = new SolidColorBrush(Color.FromRgb(221, 214, 254));
            scriptBtn.Background = new SolidColorBrush(Color.FromArgb(95, 58, 45, 102));
            scriptBtn.FontSize = 11.5;
            scriptBtn.FontWeight = FontWeights.SemiBold;
            scriptBtn.FontFamily = new FontFamily("Microsoft JhengHei UI");
            scriptBtn.BorderThickness = new Thickness(0);
            scriptBtn.Cursor = Cursors.Hand;
            scriptBtn.Template = MakeRoundedButtonTemplate(9);
            scriptBtn.VerticalAlignment = VerticalAlignment.Bottom;
            scriptBtn.Click += (s, e) =>
            {
                string next = ownerOrb.IsTraditionalScript ? "simplified" : "traditional";
                ownerOrb.SetVoiceScript(next);
            };
            Grid.SetColumn(scriptBtn, 3);
            inputGrid.Children.Add(scriptBtn);

            sendBtn = new Button();
            sendBtn.Content = "發送";
            sendBtn.Margin = new Thickness(5, 0, 0, 0);
            sendBtn.Padding = new Thickness(12, 6, 12, 6);
            sendBtn.Foreground = Brushes.White;
            sendBtn.FontSize = 12;
            sendBtn.FontWeight = FontWeights.SemiBold;
            sendBtn.FontFamily = new FontFamily("Microsoft JhengHei UI");
            sendBtn.Cursor = Cursors.Hand;
            sendBtn.BorderThickness = new Thickness(0);
            sendBtn.Background = new LinearGradientBrush(
                Color.FromRgb(139, 92, 246),
                Color.FromRgb(236, 72, 153),
                0.0);
            sendBtn.Template = MakeRoundedButtonTemplate(11);
            sendBtn.VerticalAlignment = VerticalAlignment.Bottom;
            sendBtn.Click += (s, e) => DoSend();
            Grid.SetColumn(sendBtn, 4);
            inputGrid.Children.Add(sendBtn);

            inputWrap.Child = inputGrid;
            Grid.SetRow(inputWrap, 4);
            root.Children.Add(inputWrap);

            // Subtle bottom-right resize grip (works cleanly with AllowsTransparency + rounded corners)
            System.Windows.Controls.Primitives.Thumb resizeGrip = new System.Windows.Controls.Primitives.Thumb
            {
                Width = 18,
                Height = 18,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 5, 5),
                Cursor = Cursors.SizeNWSE,
                ToolTip = "拖拉調整對話窗大小",
                Background = Brushes.Transparent
            };
            ControlTemplate gripTpl = new ControlTemplate(typeof(System.Windows.Controls.Primitives.Thumb));
            FrameworkElementFactory gripGrid = new FrameworkElementFactory(typeof(Grid));
            gripGrid.SetValue(Grid.BackgroundProperty, Brushes.Transparent);
            FrameworkElementFactory gripText = new FrameworkElementFactory(typeof(TextBlock));
            gripText.SetValue(TextBlock.TextProperty, "◢");
            gripText.SetValue(TextBlock.FontSizeProperty, 11.0);
            gripText.SetValue(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromArgb(115, 196, 181, 253)));
            gripText.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
            gripText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
            gripGrid.AppendChild(gripText);
            gripTpl.VisualTree = gripGrid;
            resizeGrip.Template = gripTpl;
            resizeGrip.DragDelta += (s, e) =>
            {
                double nextW = Math.Max(this.MinWidth, Math.Min(this.MaxWidth, this.Width + e.HorizontalChange));
                double nextH = Math.Max(this.MinHeight, Math.Min(this.MaxHeight, this.Height + e.VerticalChange));
                this.Width = nextW;
                this.Height = nextH;
                ResetAutoHideTimer();
            };
            resizeGrip.DragCompleted += (s, e) =>
            {
                ownerOrb.SavePanelSize(this.Width, this.Height);
                ResetAutoHideTimer();
            };

            Grid outerHost = new Grid();
            outerHost.Children.Add(root);
            outerHost.Children.Add(resizeGrip);
            outer.Child = outerHost;
            this.Content = outer;

            this.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    this.Hide();
                    e.Handled = true;
                }
            };

            autoHideTimer = new DispatcherTimer();
            autoHideTimer.Interval = TimeSpan.FromSeconds(20);
            autoHideTimer.Tick += (s, e) =>
            {
                if (!this.IsVisible)
                {
                    autoHideTimer.Stop();
                    return;
                }
                if (IsVoiceBusy || isSending || ownerOrb.IsTaskRunning || this.IsMouseOver || (this.IsActive && !string.IsNullOrWhiteSpace(inputBox.Text)))
                {
                    ResetAutoHideTimer();
                    return;
                }
                autoHideTimer.Stop();
                this.Hide();
                ownerOrb.OnVoiceFinished();
            };

            this.IsVisibleChanged += (s, e) =>
            {
                if (this.IsVisible) ResetAutoHideTimer();
                else autoHideTimer.Stop();
            };
            this.MouseEnter += (s, e) => ResetAutoHideTimer();
            this.MouseMove += (s, e) => ResetAutoHideTimer();
            this.PreviewMouseDown += (s, e) => ResetAutoHideTimer();
            this.PreviewKeyDown += (s, e) => ResetAutoHideTimer();
            inputBox.TextChanged += (s, e) => ResetAutoHideTimer();
        }

        public void ResetAutoHideTimer()
        {
            if (!this.IsVisible || autoHideTimer == null) return;
            autoHideTimer.Stop();
            autoHideTimer.Start();
        }

        private Button MakeIconButton(string symbol, string tooltip)
        {
            Button b = new Button();
            b.Content = symbol;
            b.ToolTip = tooltip;
            b.Width = 28;
            b.Height = 28;
            b.Margin = new Thickness(4, 0, 0, 0);
            b.Foreground = new SolidColorBrush(Color.FromRgb(221, 214, 254));
            b.Background = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255));
            b.FontSize = 15;
            b.BorderThickness = new Thickness(0);
            b.Cursor = Cursors.Hand;
            b.Template = MakeRoundedButtonTemplate(14);
            return b;
        }

        private ControlTemplate MakeRoundedButtonTemplate(double radius)
        {
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            border.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            tpl.VisualTree = border;
            return tpl;
        }

        private void InputBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift) == 0)
            {
                e.Handled = true;
                DoSend();
            }
        }

        private void DoSend()
        {
            if (isSending) return;
            string text = inputBox.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;
            isSending = true;
            sendBtn.IsEnabled = false;
            sendBtn.Content = "…";
            inputBox.Clear();
            Task.Factory.StartNew(() =>
            {
                bool ok = ownerOrb.SendMessage(text);
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    isSending = false;
                    sendBtn.IsEnabled = true;
                    sendBtn.Content = "發送";
                    if (!ok)
                    {
                        inputBox.Text = text;
                        statusLabel.Text = "發送失敗，請確認 Antigravity 已啟動";
                        statusDot.Fill = new SolidColorBrush(Color.FromRgb(244, 63, 94));
                    }
                    ResetAutoHideTimer();
                }));
            });
        }

        public void AnimateOpen()
        {
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimation fade = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease };
            DoubleAnimation sx = new DoubleAnimation(0.90, 1.0, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease };
            DoubleAnimation sy = new DoubleAnimation(0.90, 1.0, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease };
            outerCard.BeginAnimation(UIElement.OpacityProperty, fade);
            panelScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
            panelScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
            ResetAutoHideTimer();
        }

        public void UpdateScriptLabel(string script)
        {
            bool trad = (script != "simplified");
            scriptBtn.Content = trad ? "繁" : "簡";
            scriptBtn.ToolTip = trad
                ? "目前語音輸出：繁體中文（點擊切換為簡體中文）"
                : "目前語音輸出：簡體中文（點擊切換為繁體中文）";
        }

        public void UpdateModelLabel(string modelId)
        {
            if (string.IsNullOrEmpty(modelId)) modelBtn.Content = "預設 ▾";
            else if (modelId == "gemini-helium-low") modelBtn.Content = "Helium 低 ▾";
            else if (modelId == "gemini-helium-medium") modelBtn.Content = "Helium 中 ▾";
            else if (modelId == "gemini-helium-high") modelBtn.Content = "Helium 高 ▾";
            else if (modelId == "gemini-hydrogen-low") modelBtn.Content = "Hydrogen 低 ▾";
            else if (modelId == "gemini-hydrogen-medium") modelBtn.Content = "Hydrogen 中 ▾";
            else if (modelId == "gemini-hydrogen-high") modelBtn.Content = "Hydrogen 高 ▾";
            else if (modelId == "gemini-neon-low") modelBtn.Content = "Neon 低 ▾";
            else if (modelId == "gemini-neon-medium") modelBtn.Content = "Neon 中 ▾";
            else if (modelId == "gemini-neon-high") modelBtn.Content = "Neon 高 ▾";
            else if (modelId == "gemini-carbon-medium") modelBtn.Content = "Carbon 中 ▾";
            else if (modelId == "gemini-carbon-high") modelBtn.Content = "Carbon 高 ▾";
            else if (modelId == "flash") modelBtn.Content = "Flash ▾";
            else if (modelId == "pro") modelBtn.Content = "Pro ▾";
            else modelBtn.Content = modelId + " ▾";
        }

        private void OpenModelMenu()
        {
            ContextMenu menu = new ContextMenu();
            menu.Background = new SolidColorBrush(Color.FromRgb(28, 23, 50));
            menu.BorderBrush = new SolidColorBrush(Color.FromRgb(139, 92, 246));
            menu.PlacementTarget = modelBtn;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Top;

            string[][] choices = new string[][] {
                new string[] { "", "預設（跟隨主窗）" },
                new string[] { "-", "---" },
                new string[] { "gemini-helium-low", "Gemini Helium 低" },
                new string[] { "gemini-helium-medium", "Gemini Helium 中" },
                new string[] { "gemini-helium-high", "Gemini Helium 高" },
                new string[] { "-", "---" },
                new string[] { "gemini-hydrogen-low", "Gemini Hydrogen 低" },
                new string[] { "gemini-hydrogen-medium", "Gemini Hydrogen 中" },
                new string[] { "gemini-hydrogen-high", "Gemini Hydrogen 高" },
                new string[] { "-", "---" },
                new string[] { "gemini-neon-low", "Gemini Neon 低" },
                new string[] { "gemini-neon-medium", "Gemini Neon 中" },
                new string[] { "gemini-neon-high", "Gemini Neon 高" },
                new string[] { "-", "---" },
                new string[] { "gemini-carbon-medium", "Gemini Carbon 中" },
                new string[] { "gemini-carbon-high", "Gemini Carbon 高" },
                new string[] { "-", "---" },
                new string[] { "flash", "Flash（別名）" },
                new string[] { "pro", "Pro（別名）" }
            };
            string cur = ownerOrb.SelectedModel;
            for (int i = 0; i < choices.Length; i++)
            {
                string val = choices[i][0];
                if (val == "-")
                {
                    menu.Items.Add(new Separator());
                    continue;
                }
                string lbl = choices[i][1];
                MenuItem mi = new MenuItem();
                mi.Header = (cur == val ? "✓ " : "    ") + lbl;
                mi.Foreground = new SolidColorBrush(Color.FromRgb(240, 235, 255));
                mi.Background = new SolidColorBrush(Color.FromRgb(28, 23, 50));
                mi.FontFamily = new FontFamily("Microsoft JhengHei UI");
                mi.FontSize = 12;
                mi.Click += (s, e) => ownerOrb.SetSelectedModel(val);
                menu.Items.Add(mi);
            }
            menu.IsOpen = true;
        }

        public void UpdateSteps(List<StepItem> steps)
        {
            if (steps == null || steps.Count == 0 || sessionDrawerOpen)
            {
                if (steps == null || steps.Count == 0) stepsCard.Visibility = Visibility.Collapsed;
                return;
            }
            StringBuilder sig = new StringBuilder();
            int doneCount = 0;
            for (int i = 0; i < steps.Count; i++)
            {
                sig.Append(steps[i].status).Append(':').Append(steps[i].title).Append('|');
                if (steps[i].status == "done") doneCount++;
            }
            string s = sig.ToString();
            if (s == lastStepsSignature && stepsCard.Visibility == Visibility.Visible) return;
            lastStepsSignature = s;

            stepsPanel.Children.Clear();
            TextBlock hdr = new TextBlock
            {
                Text = "任務進度  " + doneCount + " / " + steps.Count,
                Foreground = new SolidColorBrush(Color.FromRgb(196, 181, 253)),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 4),
                FontFamily = new FontFamily("Microsoft JhengHei UI")
            };
            stepsPanel.Children.Add(hdr);

            for (int i = 0; i < steps.Count; i++)
            {
                StepItem st = steps[i];
                string icon = "○ ";
                Color col = Color.FromRgb(156, 150, 184);
                if (st.status == "done") { icon = "✓ "; col = Color.FromRgb(52, 211, 153); }
                else if (st.status == "in_progress") { icon = "◐ "; col = Color.FromRgb(251, 191, 36); }
                else if (st.status == "failed") { icon = "✕ "; col = Color.FromRgb(248, 113, 113); }
                TextBlock row = new TextBlock
                {
                    Text = icon + st.title,
                    Foreground = new SolidColorBrush(col),
                    FontSize = 11.5,
                    Margin = new Thickness(2, 1, 0, 1),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    FontFamily = new FontFamily("Microsoft JhengHei UI")
                };
                stepsPanel.Children.Add(row);
            }
            stepsCard.Visibility = Visibility.Visible;
        }

        public void FocusInput()
        {
            inputBox.Focus();
            Keyboard.Focus(inputBox);
        }

        private bool HasLocalSenseVoice(out string exePath, out string modelPath, out string tokensPath)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            exePath = System.IO.Path.Combine(baseDir, "voice", "sherpa-onnx-v2.0.4-win-x64-shared-MD-Release-no-tts", "bin", "sherpa-onnx-offline.exe");
            string modelDir = System.IO.Path.Combine(baseDir, "voice", "sherpa-onnx-sense-voice-zh-en-ja-ko-yue-int8-2024-07-17");
            modelPath = System.IO.Path.Combine(modelDir, "model.int8.onnx");
            tokensPath = System.IO.Path.Combine(modelDir, "tokens.txt");
            return File.Exists(exePath) && File.Exists(modelPath) && File.Exists(tokensPath);
        }

        private void ResetMicButton()
        {
            micBtn.Content = "🎤";
            micBtn.Background = new SolidColorBrush(Color.FromArgb(180, 48, 36, 86));
            micBtn.ToolTip = "本地 SenseVoice 語音輸入 (F9)";
            micBtn.IsEnabled = true;
            statusLabel.Text = "待機中";
        }

        public void StartVoiceInput(bool fromGlobalHotkey = false)
        {
            if (!fromGlobalHotkey)
            {
                this.Activate();
                FocusInput();
            }

            string exePath, modelPath, tokensPath;
            if (!HasLocalSenseVoice(out exePath, out modelPath, out tokensPath))
            {
                NativeMethods.LogOrb("[Voice] Local SenseVoice files missing (place under voice\\), falling back to Win+H"); statusLabel.Text = "未找到離線模型，改用 Win+H";
                Task.Factory.StartNew(() =>
                {
                    System.Threading.Thread.Sleep(80);
                    NativeMethods.TriggerVoiceTyping();
                });
                return;
            }

            if (isTranscribingVoice) return;

            if (!isRecordingVoice)
            {
                try
                {
                    voiceWavPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "agy_voice_" + DateTime.Now.Ticks + ".wav");
                    NativeMethods.mciSendString("close agyrec", null, 0, IntPtr.Zero);
                    int r1 = NativeMethods.mciSendString("open new Type waveaudio Alias agyrec", null, 0, IntPtr.Zero);
                    int rSet = NativeMethods.mciSendString("set agyrec bitspersample 16 channels 1 samplespersec 16000 alignment 2 bytespersec 32000", null, 0, IntPtr.Zero);
                    int r2 = NativeMethods.mciSendString("record agyrec", null, 0, IntPtr.Zero);
                    if (rSet != 0)
                    {
                        NativeMethods.LogOrb("[Voice] mci set warning rc=" + rSet + " (" + NativeMethods.GetMciError(rSet) + ")");
                    }
                    if (r1 != 0 || r2 != 0)
                    {
                        NativeMethods.LogOrb("[Voice] mci start failed open=" + r1 + " (" + NativeMethods.GetMciError(r1) + ") record=" + r2 + " (" + NativeMethods.GetMciError(r2) + ")");
                        NativeMethods.mciSendString("close agyrec", null, 0, IntPtr.Zero);
                        NativeMethods.PlayBeep(330, 90);
                        ResetMicButton();
                        statusLabel.Text = "麥克風啟動失敗";
                        if (fromGlobalHotkey) ownerOrb.UpdateVoicePill("⚠ 麥克風啟動失敗", Color.FromRgb(244, 63, 94), 1500);
                        ownerOrb.OnVoiceFinished();
                        return;
                    }
                    isRecordingVoice = true;
                    micBtn.Content = "■";
                    micBtn.Background = new SolidColorBrush(Color.FromArgb(230, 225, 29, 72));
                    micBtn.ToolTip = "停止錄音並轉文字 (F9 / F10)";
                    statusLabel.Text = "錄音中… (再按停止)";
                    statusDot.Fill = new SolidColorBrush(Color.FromRgb(244, 63, 94));
                    if (fromGlobalHotkey) ownerOrb.UpdateVoicePill("🎙 錄音中…", Color.FromRgb(244, 63, 94), 0);
                    NativeMethods.PlayBeep(880, 70);
                }
                catch (Exception ex)
                {
                    NativeMethods.LogOrb("[Voice] start exception: " + ex);
                    NativeMethods.PlayBeep(330, 90);
                    isRecordingVoice = false;
                    ResetMicButton();
                    if (fromGlobalHotkey) ownerOrb.UpdateVoicePill("⚠ 麥克風啟動失敗", Color.FromRgb(244, 63, 94), 1500);
                    ownerOrb.OnVoiceFinished();
                }
                return;
            }

            // Stop recording & save WAV on the UI thread (MCI aliases are per-thread in Windows)
            isRecordingVoice = false;
            string wavToRead = voiceWavPath;
            int rStop = -1;
            int rSave = -1;
            int rClose = -1;
            try
            {
                rStop = NativeMethods.mciSendString("stop agyrec", null, 0, IntPtr.Zero);
                rSave = NativeMethods.mciSendString("save agyrec \"" + wavToRead + "\"", null, 0, IntPtr.Zero);
                rClose = NativeMethods.mciSendString("close agyrec", null, 0, IntPtr.Zero);
                if (rStop != 0)
                {
                    NativeMethods.LogOrb("[Voice] mci stop warning rc=" + rStop + " (" + NativeMethods.GetMciError(rStop) + ")");
                }
                if (rClose != 0)
                {
                    NativeMethods.LogOrb("[Voice] mci close warning rc=" + rClose + " (" + NativeMethods.GetMciError(rClose) + ")");
                }
                if (rSave != 0 || !File.Exists(wavToRead))
                {
                    NativeMethods.LogOrb("[Voice] mci save failed rc=" + rSave + " (" + NativeMethods.GetMciError(rSave) + ") exists=" + File.Exists(wavToRead) + " path=" + wavToRead);
                    NativeMethods.PlayBeep(330, 90);
                    ResetMicButton();
                    statusLabel.Text = "錄音儲存失敗";
                    statusDot.Fill = new SolidColorBrush(Color.FromRgb(244, 63, 94));
                    if (fromGlobalHotkey) ownerOrb.UpdateVoicePill("⚠ 錄音儲存失敗", Color.FromRgb(244, 63, 94), 1500);
                    ownerOrb.OnVoiceFinished();
                    return;
                }
            }
            catch (Exception ex)
            {
                NativeMethods.LogOrb("[Voice] stop/save exception: " + ex);
                try { NativeMethods.mciSendString("close agyrec", null, 0, IntPtr.Zero); } catch { }
                NativeMethods.PlayBeep(330, 90);
                ResetMicButton();
                statusLabel.Text = "錄音儲存失敗";
                statusDot.Fill = new SolidColorBrush(Color.FromRgb(244, 63, 94));
                if (fromGlobalHotkey) ownerOrb.UpdateVoicePill("⚠ 錄音儲存失敗", Color.FromRgb(244, 63, 94), 1500);
                ownerOrb.OnVoiceFinished();
                return;
            }

            // Transcribe saved WAV with local SenseVoice on a background thread
            isTranscribingVoice = true;
            micBtn.Content = "…";
            micBtn.IsEnabled = false;
            statusLabel.Text = "本機辨識中…";
            statusDot.Fill = new SolidColorBrush(Color.FromRgb(251, 191, 36));
            if (fromGlobalHotkey) ownerOrb.UpdateVoicePill("⏳ 辨識中…", Color.FromRgb(251, 191, 36), 0);
            NativeMethods.PlayBeep(620, 60);

            Task.Factory.StartNew(() =>
            {
                string recognized = "";
                try
                {
                    System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                    psi.FileName = exePath;
                    psi.Arguments = string.Format("--tokens=\"{0}\" --sense-voice-model=\"{1}\" --sense-voice-use-itn=1 --num-threads=4 \"{2}\"", tokensPath, modelPath, wavToRead);
                    psi.WorkingDirectory = System.IO.Path.GetDirectoryName(exePath);
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    psi.StandardOutputEncoding = Encoding.UTF8;
                    psi.StandardErrorEncoding = Encoding.UTF8;

                    using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(psi))
                    {
                        // Read stdout and stderr concurrently to avoid pipe deadlocks
                        Task<string> stderrTask = Task.Factory.StartNew(() => p.StandardError.ReadToEnd());
                        string stdout = p.StandardOutput.ReadToEnd();
                        bool exited = p.WaitForExit(15000);
                        string stderr = "";
                        if (!exited)
                        {
                            NativeMethods.LogOrb("[Voice] sherpa-onnx-offline timed out after 15s");
                            try { p.Kill(); } catch { }
                        }
                        try
                        {
                            stderrTask.Wait(2000);
                            if (stderrTask.IsCompleted) stderr = stderrTask.Result;
                        }
                        catch { }

                        if (exited && p.ExitCode != 0)
                        {
                            NativeMethods.LogOrb("[Voice] sherpa-onnx-offline exit=" + p.ExitCode + " stderr=" + stderr.Trim());
                        }

                        string combined = stdout + "\n" + stderr;
                        string[] lines = combined.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                        JavaScriptSerializer ser = new JavaScriptSerializer();
                        for (int i = lines.Length - 1; i >= 0; i--)
                        {
                            string ln = lines[i].Trim();
                            if (ln.StartsWith("{") && ln.Contains("\"text\""))
                            {
                                Dictionary<string, object> obj = ser.Deserialize<Dictionary<string, object>>(ln);
                                if (obj != null && obj.ContainsKey("text") && obj["text"] != null)
                                {
                                    recognized = obj["text"].ToString().Trim();
                                    break;
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    NativeMethods.LogOrb("[Voice] transcribe exception: " + ex);
                }
                finally
                {
                    try { if (!string.IsNullOrEmpty(wavToRead) && File.Exists(wavToRead)) File.Delete(wavToRead); } catch { }
                }

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    isTranscribingVoice = false;
                    ResetMicButton();
                    if (!string.IsNullOrEmpty(recognized))
                    {
                        recognized = NativeMethods.ConvertChineseScript(recognized, ownerOrb.IsTraditionalScript);
                        NativeMethods.PlayBeep(1046, 60);
                        if (!fromGlobalHotkey || (this.IsVisible && this.IsActive))
                        {
                            if (!string.IsNullOrEmpty(inputBox.Text) && !inputBox.Text.EndsWith(" "))
                            {
                                inputBox.Text += " ";
                            }
                            inputBox.Text += recognized;
                            inputBox.CaretIndex = inputBox.Text.Length;
                            FocusInput();
                        }
                        else
                        {
                            // Zero-wait primary path: batch SendInput(KEYEVENTF_UNICODE) — bypasses clipboard completely!
                            IntPtr targetHwnd = ownerOrb.GetExternalPasteTargetHwnd();
                            string preview = recognized.Length > 18 ? (recognized.Substring(0, 18) + "…") : recognized;
                            string textToType = recognized;
                            statusLabel.Text = "已輸入：" + preview;
                            if (fromGlobalHotkey) ownerOrb.UpdateVoicePill("✓ 已輸入", Color.FromRgb(52, 211, 153), 1300);

                            Task.Factory.StartNew(() =>
                            {
                                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                                if (targetHwnd != IntPtr.Zero && NativeMethods.GetForegroundWindow() != targetHwnd)
                                {
                                    NativeMethods.SetForegroundWindow(targetHwnd);
                                    System.Threading.Thread.Sleep(25);
                                }
                                uint sent = NativeMethods.TypeUnicodeText(textToType);
                                sw.Stop();
                                if (sent > 0)
                                {
                                    NativeMethods.LogOrb("[Voice] typed via SendInput (len=" + textToType.Length + ", events=" + sent + ", ms=" + sw.ElapsedMilliseconds + ", hwnd=" + targetHwnd + ")");
                                }
                                else
                                {
                                    int sendErr = Marshal.GetLastWin32Error();
                                    bool clipOk = NativeMethods.SetClipboardTextWin32(textToType, 1, 0);
                                    if (clipOk)
                                    {
                                        NativeMethods.SendCtrlV();
                                        NativeMethods.LogOrb("[Voice] SendInput returned 0 (err=" + sendErr + "), fallback clipboard paste ok (len=" + textToType.Length + ", ms=" + sw.ElapsedMilliseconds + ", hwnd=" + targetHwnd + ")");
                                    }
                                    else
                                    {
                                        NativeMethods.LogOrb("[Voice] SendInput returned 0 (err=" + sendErr + ") and fallback clipboard failed (" + NativeMethods.DescribeClipboardOwner() + ", len=" + textToType.Length + ", ms=" + sw.ElapsedMilliseconds + ")");
                                    }
                                }
                            });
                        }
                    }
                    else
                    {
                        NativeMethods.PlayBeep(330, 90);
                        statusLabel.Text = "未辨識到語音";
                        if (fromGlobalHotkey) ownerOrb.UpdateVoicePill("未辨識到語音", Color.FromRgb(148, 163, 184), 1500);
                    }
                    ResetAutoHideTimer();
                    ownerOrb.OnVoiceFinished();
                }));
            });
        }

        public void UpdateSessions(List<SessionItem> sessions, string activeId)
        {
            cachedSessions = sessions ?? new List<SessionItem>();
            cachedActiveId = activeId ?? "";
            string label = "選擇對話";
            for (int i = 0; i < cachedSessions.Count; i++)
            {
                if (cachedSessions[i].id == cachedActiveId)
                {
                    label = cachedSessions[i].ToString();
                    break;
                }
            }
            if (cachedSessions.Count > 0 && label == "選擇對話")
            {
                label = cachedSessions[0].ToString();
            }
            if (label.Length > 34) label = label.Substring(0, 34) + "…";
            sessionBtn.Content = (sessionDrawerOpen ? "▲  " : "▾  ") + label;
            if (sessionDrawerOpen) RenderSessionDrawer();
        }

        private void ToggleSessionDrawer()
        {
            sessionDrawerOpen = !sessionDrawerOpen;
            if (sessionDrawerOpen)
            {
                RenderSessionDrawer();
                sessionDrawer.Opacity = 0;
                sessionDrawer.Visibility = Visibility.Visible;
                scrollViewer.Visibility = Visibility.Collapsed;
                DoubleAnimation fade = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                sessionDrawer.BeginAnimation(UIElement.OpacityProperty, fade);
                UpdateSessions(cachedSessions, cachedActiveId);
            }
            else
            {
                sessionDrawer.Visibility = Visibility.Collapsed;
                scrollViewer.Visibility = Visibility.Visible;
                UpdateSessions(cachedSessions, cachedActiveId);
            }
        }

        private void AddSectionHeader(string title)
        {
            Border bar = new Border();
            bar.Margin = new Thickness(2, 10, 2, 4);
            bar.Padding = new Thickness(8, 3, 8, 3);
            bar.CornerRadius = new CornerRadius(5);
            bar.Background = new SolidColorBrush(Color.FromArgb(140, 36, 32, 62));
            TextBlock tb = new TextBlock();
            tb.Text = title;
            tb.Foreground = new SolidColorBrush(Color.FromRgb(166, 160, 198));
            tb.FontSize = 11.5;
            tb.FontWeight = FontWeights.Medium;
            tb.FontFamily = new FontFamily("Microsoft JhengHei UI");
            bar.Child = tb;
            sessionListPanel.Children.Add(bar);
        }

        private void AddSessionRow(SessionItem item)
        {
            bool isActive = (!string.IsNullOrEmpty(cachedActiveId) && item.id == cachedActiveId);
            bool isRunning = (item.runState == "RUN_STATE_RUNNING");
            string targetId = item.id;

            Border row = new Border();
            row.Margin = new Thickness(2, 2, 2, 2);
            row.Padding = new Thickness(10, 7, 10, 7);
            row.CornerRadius = new CornerRadius(9);
            row.Cursor = Cursors.Hand;
            row.Background = isActive
                ? new SolidColorBrush(Color.FromArgb(190, 42, 36, 72))
                : Brushes.Transparent;
            row.BorderThickness = new Thickness(isActive ? 1.2 : 0);
            row.BorderBrush = isActive
                ? new SolidColorBrush(Color.FromArgb(200, 186, 200, 255))
                : Brushes.Transparent;

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (isRunning)
            {
                Ellipse dot = new Ellipse
                {
                    Width = 6,
                    Height = 6,
                    Fill = new SolidColorBrush(Color.FromRgb(251, 191, 36)),
                    Margin = new Thickness(0, 0, 7, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                left.Children.Add(dot);
            }
            TextBlock tTitle = new TextBlock();
            tTitle.Text = item.title;
            tTitle.Foreground = isActive
                ? new SolidColorBrush(Color.FromRgb(250, 248, 255))
                : new SolidColorBrush(Color.FromRgb(220, 216, 238));
            tTitle.FontSize = 12.5;
            tTitle.FontWeight = isActive ? FontWeights.Medium : FontWeights.Normal;
            tTitle.FontFamily = new FontFamily("Microsoft JhengHei UI");
            tTitle.TextTrimming = TextTrimming.CharacterEllipsis;
            left.Children.Add(tTitle);
            Grid.SetColumn(left, 0);
            g.Children.Add(left);

            TextBlock tTime = new TextBlock();
            tTime.Text = item.RelativeTime();
            tTime.Foreground = new SolidColorBrush(Color.FromRgb(148, 144, 176));
            tTime.FontSize = 11.5;
            tTime.FontFamily = new FontFamily("Microsoft JhengHei UI");
            tTime.Margin = new Thickness(8, 0, 0, 0);
            tTime.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(tTime, 1);
            g.Children.Add(tTime);

            row.Child = g;
            row.MouseEnter += (s, e) =>
            {
                if (!isActive) row.Background = new SolidColorBrush(Color.FromArgb(120, 48, 42, 82));
            };
            row.MouseLeave += (s, e) =>
            {
                if (!isActive) row.Background = Brushes.Transparent;
            };
            row.MouseLeftButtonUp += (s, e) =>
            {
                ownerOrb.RequestSelectSession(targetId);
                sessionDrawerOpen = false;
                sessionDrawer.Visibility = Visibility.Collapsed;
                scrollViewer.Visibility = Visibility.Visible;
                cachedActiveId = targetId;
                UpdateSessions(cachedSessions, cachedActiveId);
            };
            sessionListPanel.Children.Add(row);
        }

        private void RenderSessionDrawer()
        {
            sessionListPanel.Children.Clear();
            List<SessionItem> pinned = new List<SessionItem>();
            List<SessionItem> running = new List<SessionItem>();
            List<SessionItem> idle = new List<SessionItem>();

            for (int i = 0; i < cachedSessions.Count; i++)
            {
                SessionItem it = cachedSessions[i];
                if (it.pinned) pinned.Add(it);
                else if (it.runState == "RUN_STATE_RUNNING") running.Add(it);
                else idle.Add(it);
            }

            if (pinned.Count > 0)
            {
                AddSectionHeader("已釘選");
                for (int i = 0; i < pinned.Count; i++) AddSessionRow(pinned[i]);
            }
            if (running.Count > 0)
            {
                AddSectionHeader("執行中");
                for (int i = 0; i < running.Count; i++) AddSessionRow(running[i]);
            }
            if (idle.Count > 0)
            {
                AddSectionHeader("閒置");
                for (int i = 0; i < idle.Count; i++) AddSessionRow(idle[i]);
            }
            if (pinned.Count == 0 && running.Count == 0 && idle.Count == 0)
            {
                TextBlock empty = new TextBlock
                {
                    Text = "目前沒有可切換的對話",
                    Foreground = new SolidColorBrush(Color.FromRgb(150, 146, 178)),
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 32, 0, 0),
                    FontFamily = new FontFamily("Microsoft JhengHei UI")
                };
                sessionListPanel.Children.Add(empty);
            }
        }

        public void ResetMessageSignature()
        {
            lastRenderSignature = "";
        }

        public void UpdateStatus(string phaseText, Color dotColor)
        {
            if (isRecordingVoice || isTranscribingVoice) return;
            statusLabel.Text = phaseText;
            statusDot.Fill = new SolidColorBrush(dotColor);
        }

        public void UpdateMessages(List<ChatMessage> msgs)
        {
            StringBuilder sig = new StringBuilder();
            int start = Math.Max(0, msgs.Count - 24);
            for (int i = start; i < msgs.Count; i++)
            {
                sig.Append(msgs[i].id).Append('|').Append(msgs[i].text.Length).Append(';');
            }
            string newSig = sig.ToString();
            if (newSig == lastRenderSignature) return;
            bool wasNearBottom = scrollViewer.VerticalOffset >= scrollViewer.ScrollableHeight - 40;
            lastRenderSignature = newSig;

            msgPanel.Children.Clear();
            if (msgs.Count == 0)
            {
                TextBlock empty = new TextBlock
                {
                    Text = "在下面輸入訊息就能直接開始對話 ✨",
                    Foreground = new SolidColorBrush(Color.FromRgb(180, 168, 220)),
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(12, 36, 12, 12),
                    FontFamily = new FontFamily("Microsoft JhengHei UI")
                };
                msgPanel.Children.Add(empty);
                return;
            }

            for (int i = start; i < msgs.Count; i++)
            {
                ChatMessage m = msgs[i];
                bool isUser = m.role == "user";
                string clean = CleanMarkdown(m.text);
                List<string> imgPaths = ExtractLocalImages(m.text);

                Border bubble = new Border();
                bubble.CornerRadius = isUser ? new CornerRadius(14, 14, 4, 14) : new CornerRadius(14, 14, 14, 4);
                bubble.Padding = new Thickness(11, 8, 11, 8);
                bubble.Margin = isUser ? new Thickness(46, 4, 0, 4) : new Thickness(0, 4, 24, 4);
                bubble.HorizontalAlignment = isUser ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                bubble.Background = isUser
                    ? new SolidColorBrush(Color.FromArgb(200, 124, 58, 237))
                    : new SolidColorBrush(Color.FromArgb(185, 34, 29, 58));
                bubble.BorderThickness = new Thickness(1);
                bubble.BorderBrush = isUser
                    ? new SolidColorBrush(Color.FromArgb(140, 244, 114, 182))
                    : new SolidColorBrush(Color.FromArgb(80, 167, 139, 250));

                StackPanel bubbleStack = new StackPanel();
                if (!string.IsNullOrEmpty(clean))
                {
                    TextBox tb = new TextBox();
                    tb.Text = clean;
                    tb.IsReadOnly = true;
                    tb.Background = Brushes.Transparent;
                    tb.BorderThickness = new Thickness(0);
                    tb.Foreground = new SolidColorBrush(Color.FromRgb(245, 242, 255));
                    tb.FontSize = 12.5;
                    tb.TextWrapping = TextWrapping.Wrap;
                    tb.FontFamily = new FontFamily("Microsoft JhengHei UI");
                    tb.Padding = new Thickness(0);
                    bubbleStack.Children.Add(tb);
                }

                for (int k = 0; k < imgPaths.Count; k++)
                {
                    try
                    {
                        string p = imgPaths[k];
                        if (!File.Exists(p)) continue;
                        BitmapImage bi = new BitmapImage();
                        bi.BeginInit();
                        bi.UriSource = new Uri(p, UriKind.Absolute);
                        bi.DecodePixelWidth = 220;
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.EndInit();
                        bi.Freeze();

                        Image img = new Image();
                        img.Source = bi;
                        img.MaxWidth = 136;
                        img.MaxHeight = 136;
                        img.Stretch = Stretch.Uniform;
                        img.HorizontalAlignment = HorizontalAlignment.Left;
                        img.Margin = new Thickness(0, string.IsNullOrEmpty(clean) ? 0 : 8, 0, 0);
                        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                        bubbleStack.Children.Add(img);
                    }
                    catch { }
                }

                bubble.Child = bubbleStack;
                bubble.Opacity = 0;
                bubble.RenderTransform = new TranslateTransform(isUser ? 14 : -14, 6);
                msgPanel.Children.Add(bubble);

                CubicEase bEase = new CubicEase { EasingMode = EasingMode.EaseOut };
                DoubleAnimation bFade = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(200)) { EasingFunction = bEase };
                DoubleAnimation bX = new DoubleAnimation(isUser ? 14 : -14, 0.0, TimeSpan.FromMilliseconds(220)) { EasingFunction = bEase };
                DoubleAnimation bY = new DoubleAnimation(6.0, 0.0, TimeSpan.FromMilliseconds(220)) { EasingFunction = bEase };
                bubble.BeginAnimation(UIElement.OpacityProperty, bFade);
                ((TranslateTransform)bubble.RenderTransform).BeginAnimation(TranslateTransform.XProperty, bX);
                ((TranslateTransform)bubble.RenderTransform).BeginAnimation(TranslateTransform.YProperty, bY);
            }

            if (wasNearBottom || start == 0 || msgs.Count <= 2)
            {
                Dispatcher.BeginInvoke(new Action(() => scrollViewer.ScrollToEnd()), DispatcherPriority.Background);
            }
        }

        private static List<string> ExtractLocalImages(string s)
        {
            List<string> paths = new List<string>();
            if (string.IsNullOrEmpty(s)) return paths;
            MatchCollection ms = Regex.Matches(s, @"!\[[^\]]*\]\((file:///[^)]+)\)", RegexOptions.IgnoreCase);
            foreach (Match m in ms)
            {
                try
                {
                    string raw = m.Groups[1].Value.Trim();
                    Uri uri = new Uri(raw);
                    string local = uri.LocalPath;
                    if (!string.IsNullOrEmpty(local)) paths.Add(local);
                }
                catch { }
            }
            return paths;
        }

        private static string CleanMarkdown(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            // Hide raw markdown image tags (e.g. local file:// stickers) in compact orb text
            string r = Regex.Replace(s, @"!\[[^\]]*\]\([^)]+\)", "").Trim();
            // Simplify [label](url) -> label
            r = Regex.Replace(r, @"\[([^\]]+)\]\([^)]+\)", "$1");
            // Remove bold/code backtick markers lightly for clean compact reading
            r = r.Replace("**", "");
            return r.Trim();
        }
    }

    public class VoicePillWindow : Window
    {
        private readonly Border pillBorder;
        private readonly Ellipse dot;
        private readonly TextBlock label;
        private readonly DispatcherTimer hideTimer;

        public VoicePillWindow()
        {
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.Topmost = true;
            this.ShowInTaskbar = false;
            this.ShowActivated = false;
            this.Focusable = false;
            this.IsHitTestVisible = false;
            this.ResizeMode = ResizeMode.NoResize;
            this.SizeToContent = SizeToContent.WidthAndHeight;

            dot = new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = new SolidColorBrush(Color.FromRgb(244, 63, 94)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 7, 0)
            };

            label = new TextBlock
            {
                Text = "🎙 錄音中…",
                Foreground = new SolidColorBrush(Color.FromRgb(245, 243, 255)),
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };

            StackPanel row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            row.Children.Add(dot);
            row.Children.Add(label);

            pillBorder = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(Color.FromArgb(232, 20, 16, 38)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(190, 244, 63, 94)),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(11, 6, 12, 6),
                Margin = new Thickness(6),
                Child = row,
                Effect = new DropShadowEffect
                {
                    Color = Color.FromRgb(0, 0, 0),
                    BlurRadius = 10,
                    ShadowDepth = 2,
                    Opacity = 0.45
                }
            };

            this.Content = pillBorder;

            this.SourceInitialized += (s, e) =>
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
                NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, exStyle | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE);
            };

            hideTimer = new DispatcherTimer();
            hideTimer.Tick += (s, e) =>
            {
                hideTimer.Stop();
                DoubleAnimation fade = new DoubleAnimation(this.Opacity, 0.0, TimeSpan.FromMilliseconds(220));
                fade.Completed += (fs, fe) => { this.Hide(); };
                this.BeginAnimation(UIElement.OpacityProperty, fade);
            };
        }

        public void ShowStatus(string text, Color accentColor, Rect orbRect, Rect workArea, int autoHideMs, bool isDockedTop)
        {
            hideTimer.Stop();
            this.BeginAnimation(UIElement.OpacityProperty, null);
            label.Text = text;
            dot.Fill = new SolidColorBrush(accentColor);
            pillBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(200, accentColor.R, accentColor.G, accentColor.B));

            this.Opacity = 0.0;
            if (!this.IsVisible)
            {
                this.Show();
            }
            pillBorder.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            this.UpdateLayout();

            double pillW = this.ActualWidth > 0 ? this.ActualWidth : (pillBorder.DesiredSize.Width > 0 ? pillBorder.DesiredSize.Width : 120);
            double pillH = this.ActualHeight > 0 ? this.ActualHeight : (pillBorder.DesiredSize.Height > 0 ? pillBorder.DesiredSize.Height : 40);
            const double gap = 10.0;

            double left;
            double top;
            if (isDockedTop)
            {
                left = orbRect.Left + (orbRect.Width - pillW) / 2.0;
                top = orbRect.Bottom + gap;
            }
            else
            {
                bool onRightHalf = (orbRect.Left + orbRect.Width / 2.0) >= (workArea.Left + workArea.Width / 2.0);
                left = onRightHalf ? (orbRect.Left - pillW - gap) : (orbRect.Right + gap);
                top = orbRect.Top + (orbRect.Height - pillH) / 2.0;
                if (left < workArea.Left + 6) left = orbRect.Right + gap;
                if (left + pillW > workArea.Right - 6) left = orbRect.Left - pillW - gap;
            }

            if (left < workArea.Left + 6) left = workArea.Left + 6;
            if (left + pillW > workArea.Right - 6) left = workArea.Right - pillW - 6;
            if (top < workArea.Top + 6) top = workArea.Top + 6;
            if (top + pillH > workArea.Bottom - 6) top = workArea.Bottom - pillH - 6;

            this.Left = left;
            this.Top = top;

            try
            {
                IntPtr pillHwnd = new WindowInteropHelper(this).Handle;
                if (pillHwnd != IntPtr.Zero)
                {
                    NativeMethods.SetWindowPos(pillHwnd, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
                }
            }
            catch { }

            DoubleAnimation fadeIn = new DoubleAnimation(this.Opacity, 1.0, TimeSpan.FromMilliseconds(140));
            this.BeginAnimation(UIElement.OpacityProperty, fadeIn);

            if (autoHideMs > 0)
            {
                hideTimer.Interval = TimeSpan.FromMilliseconds(autoHideMs);
                hideTimer.Start();
            }
        }

        public void HideImmediately()
        {
            hideTimer.Stop();
            this.BeginAnimation(UIElement.OpacityProperty, null);
            this.Hide();
        }
    }

    public class OrbWindow : Window
    {
        private readonly SidecarClient client = new SidecarClient();
        private readonly ChatPanelWindow chatPanel;
        private readonly VoicePillWindow voicePill;
        private readonly DispatcherTimer pollTimer;
        private readonly Ellipse statusDot;
        private readonly Ellipse glowRing;
        private readonly string configPath;
        private readonly ImageSource avatarSource;

        private bool isDragging = false;
        private bool movedDuringDrag = false;
        private Point dragStartScreen;
        private double startLeft;
        private double startTop;
        private bool isPolling = false;
        private string currentPhase = "offline";
        public bool IsTaskRunning
        {
            get
            {
                return currentPhase == "thinking" || currentPhase == "running_tool" || currentPhase == "streaming";
            }
        }
        private bool autoHideEdge = true;
        private string selectedModel = "";
        public string SelectedModel { get { return selectedModel; } }
        private string voiceScript = "traditional";
        public bool IsTraditionalScript { get { return voiceScript != "simplified"; } }
        private MenuItem menuScriptTrad;
        private MenuItem menuScriptSimp;
        private bool enableF9 = true;
        private bool enableF10 = true;
        private MenuItem menuEnableF9;
        private MenuItem menuEnableF10;
        private double savedPanelWidth = 0;
        private double savedPanelHeight = 0;
        private enum DockEdge
        {
            None,
            Left,
            Right,
            Top
        }

        private const double DockSnapThreshold = 20.0;
        private const double UndockThreshold = 28.0;
        private const double EdgePeekOffset = 52.0;
        private const double EdgeOpenMargin = 4.0;

        private bool isDockedHidden = false;
        private bool isMouseOverOrb = false;
        private IntPtr lastExternalForegroundHwnd = IntPtr.Zero;
        private DockEdge dockEdge = DockEdge.None;
        private double dockedLeft = -1;
        private double dockedTop = -1;
        private readonly DispatcherTimer hideTimer;
        private readonly DispatcherTimer autoDockIdleTimer;
        private readonly ScaleTransform orbScale;
        private readonly RotateTransform ringRotate;

        public OrbWindow()
        {
            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            configPath = System.IO.Path.Combine(appDir, "orb-config.json");

            this.Title = "AgyOrb";
            this.Width = 104;
            this.Height = 104;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.Topmost = true;
            this.ShowInTaskbar = false;
            this.ResizeMode = ResizeMode.NoResize;

            string avatarPath = System.IO.Path.Combine(appDir, "avatar.jpg");
            if (File.Exists(avatarPath))
            {
                BitmapImage bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(avatarPath, UriKind.Absolute);
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze();
                avatarSource = bmp;
            }

            Grid canvas = new Grid();
            canvas.Width = 104;
            canvas.Height = 104;
            canvas.Background = Brushes.Transparent;
            canvas.Cursor = Cursors.Hand;
            canvas.RenderTransformOrigin = new Point(0.5, 0.5);
            orbScale = new ScaleTransform(1.0, 1.0);
            canvas.RenderTransform = orbScale;

            // Gentle idle breathing animation
            DoubleAnimation breathe = new DoubleAnimation(1.0, 1.045, TimeSpan.FromMilliseconds(2200));
            breathe.AutoReverse = true;
            breathe.RepeatBehavior = RepeatBehavior.Forever;
            breathe.EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut };
            orbScale.BeginAnimation(ScaleTransform.ScaleXProperty, breathe);
            orbScale.BeginAnimation(ScaleTransform.ScaleYProperty, breathe);

            // Outer glowing starlight ring (slow rotation)
            glowRing = new Ellipse();
            glowRing.Width = 84;
            glowRing.Height = 84;
            glowRing.StrokeThickness = 3.6;
            glowRing.RenderTransformOrigin = new Point(0.5, 0.5);
            ringRotate = new RotateTransform(0);
            glowRing.RenderTransform = ringRotate;
            DoubleAnimation spin = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(10));
            spin.RepeatBehavior = RepeatBehavior.Forever;
            ringRotate.BeginAnimation(RotateTransform.AngleProperty, spin);
            glowRing.Stroke = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(Color.FromRgb(167, 139, 250), 0.0),
                    new GradientStop(Color.FromRgb(244, 114, 182), 0.5),
                    new GradientStop(Color.FromRgb(251, 191, 36), 1.0)
                },
                new Point(0, 0), new Point(1, 1));
            glowRing.Effect = new DropShadowEffect
            {
                Color = Color.FromRgb(167, 139, 250),
                BlurRadius = 18,
                ShadowDepth = 0,
                Opacity = 0.90
            };
            canvas.Children.Add(glowRing);

            // Inner circular avatar
            Ellipse avatarEllipse = new Ellipse();
            avatarEllipse.Width = 76;
            avatarEllipse.Height = 76;
            if (avatarSource != null)
            {
                ImageBrush ib = new ImageBrush(avatarSource);
                ib.Stretch = Stretch.UniformToFill;
                ib.AlignmentY = AlignmentY.Top;
                ib.Viewbox = new Rect(0.06, 0.03, 0.88, 0.72);
                avatarEllipse.Fill = ib;
            }
            else
            {
                avatarEllipse.Fill = new SolidColorBrush(Color.FromRgb(124, 58, 237));
            }
            canvas.Children.Add(avatarEllipse);

            // Live status indicator dot
            statusDot = new Ellipse();
            statusDot.Width = 15;
            statusDot.Height = 15;
            statusDot.Fill = new SolidColorBrush(Color.FromRgb(52, 211, 153));
            statusDot.Stroke = new SolidColorBrush(Color.FromRgb(18, 15, 34));
            statusDot.StrokeThickness = 2.2;
            statusDot.HorizontalAlignment = HorizontalAlignment.Right;
            statusDot.VerticalAlignment = VerticalAlignment.Bottom;
            statusDot.Margin = new Thickness(0, 0, 14, 14);
            canvas.Children.Add(statusDot);

            canvas.ToolTip = "Agy Orb（單擊展開對話／拖動位置／右鍵選單）";
            canvas.MouseLeftButtonDown += Orb_MouseDown;
            canvas.MouseMove += Orb_MouseMove;
            canvas.MouseLeftButtonUp += Orb_MouseUp;
            canvas.MouseEnter += (s, e) =>
            {
                isMouseOverOrb = true;
                hideTimer.Stop();
                autoDockIdleTimer.Stop();
                if (isDockedHidden) PeekOutOrb();
            };
            canvas.MouseLeave += (s, e) =>
            {
                isMouseOverOrb = false;
                ScheduleEdgeHideOrAutoDock();
            };

            hideTimer = new DispatcherTimer();
            hideTimer.Interval = TimeSpan.FromMilliseconds(400);
            hideTimer.Tick += (s, e) =>
            {
                hideTimer.Stop();
                if (autoHideEdge && dockEdge != DockEdge.None && !isDragging && !chatPanel.IsVisible && !chatPanel.IsVoiceBusy)
                {
                    TuckToEdge();
                }
            };

            autoDockIdleTimer = new DispatcherTimer();
            autoDockIdleTimer.Interval = TimeSpan.FromSeconds(6);
            autoDockIdleTimer.Tick += (s, e) =>
            {
                autoDockIdleTimer.Stop();
                if (!autoHideEdge || dockEdge != DockEdge.None || isMouseOverOrb || isDragging || chatPanel.IsVisible || chatPanel.IsVoiceBusy || IsTaskRunning)
                {
                    return;
                }
                Rect work = GetWorkAreaForOrb(this.Left, this.Top);
                double center = this.Left + this.Width / 2.0;
                double distLeft = Math.Abs(center - work.Left);
                double distRight = Math.Abs(work.Right - center);
                dockEdge = (distLeft < distRight) ? DockEdge.Left : DockEdge.Right;
                double clampedTop = this.Top;
                if (clampedTop < work.Top + EdgeOpenMargin) clampedTop = work.Top + EdgeOpenMargin;
                if (clampedTop + this.Height > work.Bottom - EdgeOpenMargin) clampedTop = work.Bottom - this.Height - EdgeOpenMargin;
                dockedTop = clampedTop;
                dockedLeft = (dockEdge == DockEdge.Right) ? (work.Right - this.Width - EdgeOpenMargin) : (work.Left + EdgeOpenMargin);
                SavePosition();
                TuckToEdge();
            };

            // Context menu
            ContextMenu menu = new ContextMenu();
            MenuItem mToggle = new MenuItem { Header = "開啟／收起對話窗" };
            mToggle.Click += (s, e) => ToggleChat();
            MenuItem mNew = new MenuItem { Header = "開啟新對話" };
            mNew.Click += (s, e) => { RequestNewSession(); ShowChatNearOrb(); };
            MenuItem mVoice = new MenuItem { Header = "純語音輸入 (F9)" };
            mVoice.Click += (s, e) => TriggerVoiceFromHotkey();
            MenuItem mSummonVoice = new MenuItem { Header = "召喚視窗＋語音 (F10)" };
            mSummonVoice.Click += (s, e) => TriggerSummonVoiceFromHotkey();
            menuScriptTrad = new MenuItem { Header = "語音輸出：繁體中文", IsCheckable = true, IsChecked = true };
            menuScriptTrad.Click += (s, e) => SetVoiceScript("traditional");
            menuScriptSimp = new MenuItem { Header = "語音輸出：簡體中文", IsCheckable = true, IsChecked = false };
            menuScriptSimp.Click += (s, e) => SetVoiceScript("simplified");
            menuEnableF9 = new MenuItem { Header = "啟用 F9 純語音輸入", IsCheckable = true, IsChecked = enableF9 };
            menuEnableF9.Click += (s, e) => SetHotkeyEnabled(true, menuEnableF9.IsChecked);
            menuEnableF10 = new MenuItem { Header = "啟用 F10 喚出對話窗語音", IsCheckable = true, IsChecked = enableF10 };
            menuEnableF10.Click += (s, e) => SetHotkeyEnabled(false, menuEnableF10.IsChecked);
            MenuItem mAutoHide = new MenuItem { Header = "側邊自動收起", IsCheckable = true, IsChecked = autoHideEdge };
            mAutoHide.Click += (s, e) =>
            {
                autoHideEdge = mAutoHide.IsChecked;
                SavePosition();
                if (!autoHideEdge && isDockedHidden) PeekOutOrb();
                else if (autoHideEdge && dockEdge != DockEdge.None && !chatPanel.IsVisible && !chatPanel.IsVoiceBusy) TuckToEdge();
            };
            MenuItem mRight = new MenuItem { Header = "貼靠螢幕右緣" };
            mRight.Click += (s, e) => SnapToEdge(DockEdge.Right);
            MenuItem mLeft = new MenuItem { Header = "貼靠螢幕左緣" };
            mLeft.Click += (s, e) => SnapToEdge(DockEdge.Left);
            MenuItem mTop = new MenuItem { Header = "貼靠螢幕頂緣" };
            mTop.Click += (s, e) => SnapToEdge(DockEdge.Top);
            MenuItem mExit = new MenuItem { Header = "退出懸浮球" };
            mExit.Click += (s, e) => Application.Current.Shutdown();
            menu.Items.Add(mToggle);
            menu.Items.Add(mVoice);
            menu.Items.Add(mSummonVoice);
            menu.Items.Add(new Separator());
            menu.Items.Add(menuScriptTrad);
            menu.Items.Add(menuScriptSimp);
            menu.Items.Add(new Separator());
            menu.Items.Add(menuEnableF9);
            menu.Items.Add(menuEnableF10);
            menu.Items.Add(new Separator());
            menu.Items.Add(mNew);
            menu.Items.Add(mAutoHide);
            menu.Items.Add(new Separator());
            menu.Items.Add(mRight);
            menu.Items.Add(mLeft);
            menu.Items.Add(mTop);
            menu.Items.Add(new Separator());
            menu.Items.Add(mExit);
            canvas.ContextMenu = menu;

            this.Content = canvas;

            RestorePosition();

            chatPanel = new ChatPanelWindow(this, avatarSource);
            if (savedPanelWidth >= chatPanel.MinWidth && savedPanelHeight >= chatPanel.MinHeight)
            {
                chatPanel.Width = Math.Min(chatPanel.MaxWidth, savedPanelWidth);
                chatPanel.Height = Math.Min(chatPanel.MaxHeight, savedPanelHeight);
            }
            chatPanel.UpdateModelLabel(selectedModel);
            chatPanel.UpdateScriptLabel(voiceScript);
            if (menuScriptTrad != null) menuScriptTrad.IsChecked = IsTraditionalScript;
            if (menuScriptSimp != null) menuScriptSimp.IsChecked = !IsTraditionalScript;
            if (menuEnableF9 != null) menuEnableF9.IsChecked = enableF9;
            if (menuEnableF10 != null) menuEnableF10.IsChecked = enableF10;
            voicePill = new VoicePillWindow();
            this.SourceInitialized += (s, e) =>
            {
                try { voicePill.Owner = this; } catch { }
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
                NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, exStyle | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE);
                HwndSource hs = HwndSource.FromHwnd(hwnd);
                if (hs != null) hs.AddHook(WndProc);
                ApplyHotkeyRegistrations();
            };
            this.Closed += (s, e) =>
            {
                try
                {
                    IntPtr hwnd = new WindowInteropHelper(this).Handle;
                    if (hwnd != IntPtr.Zero)
                    {
                        NativeMethods.UnregisterHotKey(hwnd, NativeMethods.HOTKEY_ID_VOICE);
                        NativeMethods.UnregisterHotKey(hwnd, NativeMethods.HOTKEY_ID_SUMMON_VOICE);
                    }
                    voicePill.Close();
                }
                catch { }
            };

            pollTimer = new DispatcherTimer();
            pollTimer.Interval = TimeSpan.FromMilliseconds(1300);
            pollTimer.Tick += (s, e) => PollState();
            pollTimer.Start();
            PollState();
        }

        private void GetDpiScale(out double dpiX, out double dpiY)
        {
            dpiX = 1.0;
            dpiY = 1.0;
            PresentationSource src = PresentationSource.FromVisual(this);
            if (src != null && src.CompositionTarget != null)
            {
                dpiX = src.CompositionTarget.TransformToDevice.M11;
                dpiY = src.CompositionTarget.TransformToDevice.M22;
            }
        }

        private Rect GetWorkAreaForOrb(double left, double top)
        {
            double dpiX, dpiY;
            GetDpiScale(out dpiX, out dpiY);
            int cx = (int)Math.Round((left + this.Width / 2.0) * dpiX);
            int cy = (int)Math.Round((top + this.Height / 2.0) * dpiY);
            return NativeMethods.GetWorkAreaForPoint(cx, cy, dpiX, dpiY);
        }

        private static string DockEdgeToString(DockEdge edge)
        {
            switch (edge)
            {
                case DockEdge.Left: return "left";
                case DockEdge.Right: return "right";
                case DockEdge.Top: return "top";
                default: return "none";
            }
        }

        private static DockEdge ParseDockEdge(string value)
        {
            if (string.IsNullOrEmpty(value)) return DockEdge.None;
            string v = value.Trim().ToLowerInvariant();
            if (v == "left") return DockEdge.Left;
            if (v == "right") return DockEdge.Right;
            if (v == "top") return DockEdge.Top;
            return DockEdge.None;
        }

        private void ClearPositionAnimations()
        {
            double curLeft = this.Left;
            double curTop = this.Top;
            double curOpacity = this.Opacity;
            this.BeginAnimation(Window.LeftProperty, null);
            this.BeginAnimation(Window.TopProperty, null);
            this.BeginAnimation(UIElement.OpacityProperty, null);
            this.Left = curLeft;
            this.Top = curTop;
            this.Opacity = curOpacity;
        }

        private void RestorePosition()
        {
            Rect work = SystemParameters.WorkArea;
            double vsLeft = SystemParameters.VirtualScreenLeft;
            double vsTop = SystemParameters.VirtualScreenTop;
            double vsRight = vsLeft + SystemParameters.VirtualScreenWidth;
            double vsBottom = vsTop + SystemParameters.VirtualScreenHeight;
            try
            {
                if (File.Exists(configPath))
                {
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    OrbConfig cfg = js.Deserialize<OrbConfig>(File.ReadAllText(configPath, Encoding.UTF8));
                    if (cfg != null)
                    {
                        autoHideEdge = cfg.autoHideEdge;
                        selectedModel = cfg.selectedModel ?? "";
                        dockEdge = ParseDockEdge(cfg.dockEdge);
                        voiceScript = (cfg.voiceScript == "simplified") ? "simplified" : "traditional";
                        enableF9 = cfg.enableF9;
                        enableF10 = cfg.enableF10;
                        savedPanelWidth = cfg.panelWidth;
                        savedPanelHeight = cfg.panelHeight;
                    }
                    if (cfg != null && cfg.left >= vsLeft - 20 && cfg.left <= vsRight - 24 && cfg.top >= vsTop - 20 && cfg.top <= vsBottom - 24)
                    {
                        this.Left = cfg.left;
                        this.Top = cfg.top;
                        dockedLeft = this.Left;
                        dockedTop = this.Top;
                        return;
                    }
                }
            }
            catch { }
            this.Left = work.Right - this.Width - 16;
            this.Top = work.Top + (work.Height - this.Height) * 0.22;
            dockedLeft = this.Left;
            dockedTop = this.Top;
            dockEdge = DockEdge.Right;
        }

        private void SavePosition()
        {
            try
            {
                double saveLeft = (dockedLeft > -10000 && !isDockedHidden) ? this.Left : dockedLeft;
                double saveTop = (dockedTop > -10000 && !isDockedHidden) ? this.Top : dockedTop;
                if (double.IsNaN(saveLeft) || double.IsInfinity(saveLeft)) saveLeft = this.Left;
                if (double.IsNaN(saveTop) || double.IsInfinity(saveTop)) saveTop = this.Top;
                JavaScriptSerializer js = new JavaScriptSerializer();
                OrbConfig cfg = new OrbConfig
                {
                    left = saveLeft,
                    top = saveTop,
                    autoHideEdge = autoHideEdge,
                    selectedModel = selectedModel,
                    dockEdge = DockEdgeToString(dockEdge),
                    voiceScript = voiceScript,
                    enableF9 = enableF9,
                    enableF10 = enableF10,
                    panelWidth = (chatPanel != null && chatPanel.Width > 0) ? chatPanel.Width : savedPanelWidth,
                    panelHeight = (chatPanel != null && chatPanel.Height > 0) ? chatPanel.Height : savedPanelHeight
                };
                File.WriteAllText(configPath, js.Serialize(cfg), Encoding.UTF8);
            }
            catch { }
        }

        private void AnimateEdge(double targetLeft, double targetTop, double targetOpacity, int ms)
        {
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimation moveX = new DoubleAnimation(this.Left, targetLeft, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease };
            DoubleAnimation moveY = new DoubleAnimation(this.Top, targetTop, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease };
            DoubleAnimation fade = new DoubleAnimation(this.Opacity, targetOpacity, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease };
            this.BeginAnimation(Window.LeftProperty, moveX);
            this.BeginAnimation(Window.TopProperty, moveY);
            this.BeginAnimation(UIElement.OpacityProperty, fade);
        }

        private void TuckToEdge()
        {
            if (dockEdge == DockEdge.None || !autoHideEdge || isDragging || chatPanel.IsVisible || chatPanel.IsVoiceBusy) return;
            Rect work = GetWorkAreaForOrb(dockedLeft, dockedTop);
            double targetLeft = dockedLeft;
            double targetTop = dockedTop;
            if (dockEdge == DockEdge.Right)
            {
                targetLeft = work.Right - EdgePeekOffset;
            }
            else if (dockEdge == DockEdge.Left)
            {
                targetLeft = work.Left - this.Width + EdgePeekOffset;
            }
            else if (dockEdge == DockEdge.Top)
            {
                targetTop = work.Top - this.Height + EdgePeekOffset;
            }
            isDockedHidden = true;
            AnimateEdge(targetLeft, targetTop, 0.85, 220);
        }

        private void PeekOutOrb()
        {
            if (dockEdge == DockEdge.None)
            {
                isDockedHidden = false;
                this.Opacity = 1.0;
                return;
            }
            Rect work = GetWorkAreaForOrb(dockedLeft, dockedTop);
            double targetLeft = dockedLeft;
            double targetTop = dockedTop;
            if (dockEdge == DockEdge.Right)
            {
                targetLeft = work.Right - this.Width - EdgeOpenMargin;
            }
            else if (dockEdge == DockEdge.Left)
            {
                targetLeft = work.Left + EdgeOpenMargin;
            }
            else if (dockEdge == DockEdge.Top)
            {
                targetTop = work.Top + EdgeOpenMargin;
            }
            dockedLeft = targetLeft;
            dockedTop = targetTop;
            isDockedHidden = false;
            AnimateEdge(targetLeft, targetTop, 1.0, 180);
        }

        private void SnapToEdge(DockEdge edge)
        {
            Rect work = GetWorkAreaForOrb(this.Left, this.Top);
            dockEdge = edge;
            isDockedHidden = false;
            ClearPositionAnimations();
            this.Opacity = 1.0;
            if (edge == DockEdge.Right)
            {
                this.Left = work.Right - this.Width - EdgeOpenMargin;
                if (this.Top < work.Top) this.Top = work.Top + EdgeOpenMargin;
                if (this.Top + this.Height > work.Bottom) this.Top = work.Bottom - this.Height - EdgeOpenMargin;
            }
            else if (edge == DockEdge.Left)
            {
                this.Left = work.Left + EdgeOpenMargin;
                if (this.Top < work.Top) this.Top = work.Top + EdgeOpenMargin;
                if (this.Top + this.Height > work.Bottom) this.Top = work.Bottom - this.Height - EdgeOpenMargin;
            }
            else if (edge == DockEdge.Top)
            {
                this.Top = work.Top + EdgeOpenMargin;
                if (this.Left < work.Left) this.Left = work.Left + EdgeOpenMargin;
                if (this.Left + this.Width > work.Right) this.Left = work.Right - this.Width - EdgeOpenMargin;
            }
            dockedLeft = this.Left;
            dockedTop = this.Top;
            SavePosition();
            if (chatPanel.IsVisible) PositionChatNearOrb();
        }

        private void Orb_MouseDown(object sender, MouseButtonEventArgs e)
        {
            hideTimer.Stop();
            autoDockIdleTimer.Stop();
            ClearPositionAnimations();
            this.Opacity = 1.0;
            isDragging = true;
            movedDuringDrag = false;
            dragStartScreen = PointToScreen(e.GetPosition(this));
            startLeft = this.Left;
            startTop = this.Top;
            ((UIElement)sender).CaptureMouse();
        }

        private void Orb_MouseMove(object sender, MouseEventArgs e)
        {
            if (!isDragging) return;
            Point curScreen = PointToScreen(e.GetPosition(this));
            double dpiX, dpiY;
            GetDpiScale(out dpiX, out dpiY);
            double dx = (curScreen.X - dragStartScreen.X) / dpiX;
            double dy = (curScreen.Y - dragStartScreen.Y) / dpiY;
            if (Math.Abs(dx) > 4 || Math.Abs(dy) > 4) movedDuringDrag = true;
            if (movedDuringDrag)
            {
                double nextLeft = startLeft + dx;
                double nextTop = startTop + dy;
                double vsLeft = SystemParameters.VirtualScreenLeft;
                double vsTop = SystemParameters.VirtualScreenTop;
                double vsRight = vsLeft + SystemParameters.VirtualScreenWidth;
                double vsBottom = vsTop + SystemParameters.VirtualScreenHeight;
                if (nextLeft < vsLeft - this.Width + EdgePeekOffset) nextLeft = vsLeft - this.Width + EdgePeekOffset;
                if (nextLeft > vsRight - EdgePeekOffset) nextLeft = vsRight - EdgePeekOffset;
                if (nextTop < vsTop - this.Height + EdgePeekOffset) nextTop = vsTop - this.Height + EdgePeekOffset;
                if (nextTop > vsBottom - EdgePeekOffset) nextTop = vsBottom - EdgePeekOffset;

                this.Left = nextLeft;
                this.Top = nextTop;

                Rect work = GetWorkAreaForOrb(this.Left, this.Top);
                double distLeft = this.Left - work.Left;
                double distRight = work.Right - (this.Left + this.Width);
                double distTop = this.Top - work.Top;
                if (distLeft > UndockThreshold && distRight > UndockThreshold && distTop > UndockThreshold)
                {
                    dockEdge = DockEdge.None;
                    isDockedHidden = false;
                }

                if (chatPanel.IsVisible) PositionChatNearOrb();
            }
        }

        private void Orb_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!isDragging) return;
            isDragging = false;
            ((UIElement)sender).ReleaseMouseCapture();
            if (movedDuringDrag)
            {
                Rect work = GetWorkAreaForOrb(this.Left, this.Top);
                double distLeft = this.Left - work.Left;
                double distRight = work.Right - (this.Left + this.Width);
                double distTop = this.Top - work.Top;

                DockEdge newEdge = dockEdge;
                double minDist = double.MaxValue;
                if (distLeft <= DockSnapThreshold && distLeft < minDist)
                {
                    minDist = distLeft;
                    newEdge = DockEdge.Left;
                }
                if (distRight <= DockSnapThreshold && distRight < minDist)
                {
                    minDist = distRight;
                    newEdge = DockEdge.Right;
                }
                if (distTop <= DockSnapThreshold && distTop < minDist)
                {
                    minDist = distTop;
                    newEdge = DockEdge.Top;
                }
                if (minDist == double.MaxValue && distLeft > UndockThreshold && distRight > UndockThreshold && distTop > UndockThreshold)
                {
                    newEdge = DockEdge.None;
                }

                dockEdge = newEdge;
                isDockedHidden = false;

                if (dockEdge == DockEdge.Left)
                {
                    this.Left = work.Left + EdgeOpenMargin;
                    if (this.Top < work.Top) this.Top = work.Top + EdgeOpenMargin;
                    if (this.Top + this.Height > work.Bottom) this.Top = work.Bottom - this.Height - EdgeOpenMargin;
                }
                else if (dockEdge == DockEdge.Right)
                {
                    this.Left = work.Right - this.Width - EdgeOpenMargin;
                    if (this.Top < work.Top) this.Top = work.Top + EdgeOpenMargin;
                    if (this.Top + this.Height > work.Bottom) this.Top = work.Bottom - this.Height - EdgeOpenMargin;
                }
                else if (dockEdge == DockEdge.Top)
                {
                    this.Top = work.Top + EdgeOpenMargin;
                    if (this.Left < work.Left) this.Left = work.Left + EdgeOpenMargin;
                    if (this.Left + this.Width > work.Right) this.Left = work.Right - this.Width - EdgeOpenMargin;
                }
                else
                {
                    if (this.Left < work.Left) this.Left = work.Left + EdgeOpenMargin;
                    if (this.Left + this.Width > work.Right) this.Left = work.Right - this.Width - EdgeOpenMargin;
                    if (this.Top < work.Top) this.Top = work.Top + EdgeOpenMargin;
                    if (this.Top + this.Height > work.Bottom) this.Top = work.Bottom - this.Height - EdgeOpenMargin;
                }

                dockedLeft = this.Left;
                dockedTop = this.Top;
                SavePosition();
                if (chatPanel.IsVisible) PositionChatNearOrb();
                ScheduleEdgeHideOrAutoDock();
            }
            else
            {
                if (isDockedHidden) PeekOutOrb();
                else ToggleChat();
            }
        }

        private void ToggleChat()
        {
            if (chatPanel.IsVisible)
            {
                chatPanel.Hide();
            }
            else
            {
                ShowChatNearOrb();
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == NativeMethods.HOTKEY_ID_VOICE)
                {
                    TriggerVoiceFromHotkey();
                    handled = true;
                }
                else if (id == NativeMethods.HOTKEY_ID_SUMMON_VOICE)
                {
                    TriggerSummonVoiceFromHotkey();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        public void UpdateVoicePill(string text, Color accentColor, int autoHideMs = 0)
        {
            if (voicePill == null) return;
            double anchorLeft = (dockEdge != DockEdge.None && dockedLeft > -10000) ? dockedLeft : this.Left;
            double anchorTop = (dockEdge != DockEdge.None && dockedTop > -10000) ? dockedTop : this.Top;
            Rect orbRect = new Rect(anchorLeft, anchorTop, this.Width, this.Height);
            Rect work = GetWorkAreaForOrb(anchorLeft, anchorTop);
            voicePill.ShowStatus(text, accentColor, orbRect, work, autoHideMs, dockEdge == DockEdge.Top);
        }

        public void HideVoicePill()
        {
            if (voicePill != null) voicePill.HideImmediately();
        }

        private void ScheduleEdgeHideOrAutoDock()
        {
            if (!autoHideEdge || isDragging || chatPanel.IsVisible || chatPanel.IsVoiceBusy || isMouseOverOrb) return;
            if (dockEdge != DockEdge.None)
            {
                autoDockIdleTimer.Stop();
                hideTimer.Stop();
                hideTimer.Start();
            }
            else if (!IsTaskRunning)
            {
                hideTimer.Stop();
                autoDockIdleTimer.Stop();
                autoDockIdleTimer.Start();
            }
        }

        public void OnVoiceFinished()
        {
            ScheduleEdgeHideOrAutoDock();
        }

        public IntPtr GetExternalPasteTargetHwnd()
        {
            IntPtr orbHwnd = new WindowInteropHelper(this).Handle;
            IntPtr chatHwnd = new WindowInteropHelper(chatPanel).Handle;
            if (lastExternalForegroundHwnd != IntPtr.Zero && lastExternalForegroundHwnd != orbHwnd && lastExternalForegroundHwnd != chatHwnd)
            {
                return lastExternalForegroundHwnd;
            }
            return IntPtr.Zero;
        }

        private void TriggerVoiceFromHotkey()
        {
            IntPtr fg = NativeMethods.GetForegroundWindow();
            IntPtr orbHwnd = new WindowInteropHelper(this).Handle;
            IntPtr chatHwnd = new WindowInteropHelper(chatPanel).Handle;
            if (fg != IntPtr.Zero && fg != orbHwnd && fg != chatHwnd)
            {
                lastExternalForegroundHwnd = fg;
            }

            hideTimer.Stop();
            autoDockIdleTimer.Stop();
            if (isDockedHidden)
            {
                PeekOutOrb();
            }
            chatPanel.StartVoiceInput(true);
            if (!chatPanel.IsVoiceBusy)
            {
                OnVoiceFinished();
            }
        }

        private void TriggerSummonVoiceFromHotkey()
        {
            hideTimer.Stop();
            autoDockIdleTimer.Stop();
            HideVoicePill();
            if (isDockedHidden)
            {
                PeekOutOrb();
            }
            if (!chatPanel.IsVisible)
            {
                ShowChatNearOrb();
            }
            else
            {
                chatPanel.Activate();
                chatPanel.FocusInput();
                chatPanel.ResetAutoHideTimer();
            }
            chatPanel.StartVoiceInput(false);
        }

        private void ShowChatNearOrb()
        {
            hideTimer.Stop();
            autoDockIdleTimer.Stop();
            if (isDockedHidden) PeekOutOrb();
            PositionChatNearOrb();
            chatPanel.Show();
            chatPanel.AnimateOpen();
            chatPanel.Activate();
            chatPanel.FocusInput();
            PollState();
        }

        private void PositionChatNearOrb()
        {
            double anchorLeft = isDockedHidden ? dockedLeft : this.Left;
            double anchorTop = isDockedHidden ? dockedTop : this.Top;
            Rect work = GetWorkAreaForOrb(anchorLeft, anchorTop);
            double panelLeft;
            double panelTop;

            if (dockEdge == DockEdge.Left)
            {
                panelLeft = anchorLeft + this.Width - 6;
                panelTop = anchorTop + (this.Height / 2) - (chatPanel.Height / 2);
            }
            else if (dockEdge == DockEdge.Right)
            {
                panelLeft = anchorLeft - chatPanel.Width + 6;
                panelTop = anchorTop + (this.Height / 2) - (chatPanel.Height / 2);
            }
            else if (dockEdge == DockEdge.Top)
            {
                panelLeft = anchorLeft + (this.Width / 2) - (chatPanel.Width / 2);
                panelTop = anchorTop + this.Height - 6;
            }
            else
            {
                bool onRightHalf = (anchorLeft + this.Width / 2) >= (work.Left + work.Width / 2);
                panelLeft = onRightHalf ? (anchorLeft - chatPanel.Width + 6) : (anchorLeft + this.Width - 6);
                panelTop = anchorTop + (this.Height / 2) - (chatPanel.Height / 2);
            }

            if (panelLeft < work.Left + 6) panelLeft = work.Left + 6;
            if (panelLeft + chatPanel.Width > work.Right - 6) panelLeft = work.Right - chatPanel.Width - 6;
            if (panelTop < work.Top + 6) panelTop = work.Top + 6;
            if (panelTop + chatPanel.Height > work.Bottom - 6) panelTop = work.Bottom - chatPanel.Height - 6;
            chatPanel.Left = panelLeft;
            chatPanel.Top = panelTop;
        }

        private void ApplyHotkeyRegistrations()
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;

            NativeMethods.UnregisterHotKey(hwnd, NativeMethods.HOTKEY_ID_VOICE);
            if (enableF9)
            {
                bool hkOk = NativeMethods.RegisterHotKey(hwnd, NativeMethods.HOTKEY_ID_VOICE, NativeMethods.MOD_NONE, NativeMethods.VK_F9);
                if (!hkOk)
                {
                    int err = Marshal.GetLastWin32Error();
                    NativeMethods.LogOrb("[Hotkey] RegisterHotKey(F9) failed, win32Error=" + err);
                    enableF9 = false;
                }
                else
                {
                    NativeMethods.LogOrb("[Hotkey] RegisterHotKey(F9) registered successfully");
                }
            }
            else
            {
                NativeMethods.LogOrb("[Hotkey] F9 disabled (unregistered)");
            }

            NativeMethods.UnregisterHotKey(hwnd, NativeMethods.HOTKEY_ID_SUMMON_VOICE);
            if (enableF10)
            {
                bool hk10Ok = NativeMethods.RegisterHotKey(hwnd, NativeMethods.HOTKEY_ID_SUMMON_VOICE, NativeMethods.MOD_NONE, NativeMethods.VK_F10);
                if (!hk10Ok)
                {
                    int err10 = Marshal.GetLastWin32Error();
                    NativeMethods.LogOrb("[Hotkey] RegisterHotKey(F10) failed, win32Error=" + err10);
                    enableF10 = false;
                }
                else
                {
                    NativeMethods.LogOrb("[Hotkey] RegisterHotKey(F10) registered successfully");
                }
            }
            else
            {
                NativeMethods.LogOrb("[Hotkey] F10 disabled (unregistered)");
            }

            if (menuEnableF9 != null) menuEnableF9.IsChecked = enableF9;
            if (menuEnableF10 != null) menuEnableF10.IsChecked = enableF10;
        }

        public void SetHotkeyEnabled(bool isF9, bool enabled)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            string keyName = isF9 ? "F9" : "F10";
            int id = isF9 ? NativeMethods.HOTKEY_ID_VOICE : NativeMethods.HOTKEY_ID_SUMMON_VOICE;
            uint vk = isF9 ? NativeMethods.VK_F9 : NativeMethods.VK_F10;

            if (enabled)
            {
                if (hwnd != IntPtr.Zero)
                {
                    NativeMethods.UnregisterHotKey(hwnd, id);
                    bool ok = NativeMethods.RegisterHotKey(hwnd, id, NativeMethods.MOD_NONE, vk);
                    if (!ok)
                    {
                        int err = Marshal.GetLastWin32Error();
                        NativeMethods.LogOrb("[Hotkey] Enable " + keyName + " failed, win32Error=" + err);
                        if (isF9) enableF9 = false; else enableF10 = false;
                        if (menuEnableF9 != null) menuEnableF9.IsChecked = enableF9;
                        if (menuEnableF10 != null) menuEnableF10.IsChecked = enableF10;
                        UpdateVoicePill("⚠ " + keyName + " 已被其他程式佔用 (" + err + ")", Color.FromRgb(244, 63, 94), 2000);
                        SavePosition();
                        return;
                    }
                }
                if (isF9) enableF9 = true; else enableF10 = true;
                NativeMethods.LogOrb("[Hotkey] RegisterHotKey(" + keyName + ") registered successfully (enabled)");
                UpdateVoicePill("✓ 已啟用 " + keyName, Color.FromRgb(52, 211, 153), 1200);
            }
            else
            {
                if (hwnd != IntPtr.Zero)
                {
                    NativeMethods.UnregisterHotKey(hwnd, id);
                }
                if (isF9) enableF9 = false; else enableF10 = false;
                NativeMethods.LogOrb("[Hotkey] UnregisterHotKey(" + keyName + ") (disabled)");
                UpdateVoicePill("已停用 " + keyName, Color.FromRgb(148, 163, 184), 1200);
            }

            if (menuEnableF9 != null) menuEnableF9.IsChecked = enableF9;
            if (menuEnableF10 != null) menuEnableF10.IsChecked = enableF10;
            SavePosition();
        }

        public void SavePanelSize(double width, double height)
        {
            savedPanelWidth = width;
            savedPanelHeight = height;
            SavePosition();
        }

        public void SetVoiceScript(string script)
        {
            voiceScript = (script == "simplified") ? "simplified" : "traditional";
            if (menuScriptTrad != null) menuScriptTrad.IsChecked = IsTraditionalScript;
            if (menuScriptSimp != null) menuScriptSimp.IsChecked = !IsTraditionalScript;
            if (chatPanel != null) chatPanel.UpdateScriptLabel(voiceScript);
            SavePosition();
            NativeMethods.LogOrb("[Voice] script set to " + voiceScript);
        }

        public void SetSelectedModel(string modelId)
        {
            selectedModel = modelId ?? "";
            chatPanel.UpdateModelLabel(selectedModel);
            SavePosition();
        }

        public bool SendMessage(string text)
        {
            RuntimeInfo rt = client.LoadRuntime();
            if (rt == null) return false;
            try
            {
                bool ok = client.SendMessage(rt, text, selectedModel);
                if (ok) Dispatcher.BeginInvoke(new Action(PollState));
                return ok;
            }
            catch
            {
                return false;
            }
        }

        public void RequestNewSession()
        {
            Task.Factory.StartNew(() =>
            {
                try
                {
                    RuntimeInfo rt = client.LoadRuntime();
                    if (rt != null) client.NewSession(rt);
                }
                catch { }
                Dispatcher.BeginInvoke(new Action(() => { chatPanel.ResetMessageSignature(); PollState(); }));
            });
        }

        public void RequestSelectSession(string conversationId)
        {
            if (string.IsNullOrEmpty(conversationId)) return;
            Task.Factory.StartNew(() =>
            {
                try
                {
                    RuntimeInfo rt = client.LoadRuntime();
                    if (rt != null) client.SelectSession(rt, conversationId);
                }
                catch { }
                Dispatcher.BeginInvoke(new Action(() => { chatPanel.ResetMessageSignature(); PollState(); }));
            });
        }

        private void PollState()
        {
            if (isPolling) return;
            isPolling = true;
            Task.Factory.StartNew(() =>
            {
                Dictionary<string, object> state = null;
                try
                {
                    RuntimeInfo rt = client.LoadRuntime();
                    if (rt != null) state = client.GetState(rt);
                }
                catch { state = null; }

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    isPolling = false;
                    try
                    {
                        IntPtr hwnd = new WindowInteropHelper(this).Handle;
                        if (hwnd != IntPtr.Zero)
                        {
                            NativeMethods.SetWindowPos(hwnd, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
                        }
                    }
                    catch { }
                    if (state == null)
                    {
                        currentPhase = "offline";
                        statusDot.Fill = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                        chatPanel.UpdateStatus("未連線（請確認 Antigravity）", Color.FromRgb(148, 163, 184));
                        return;
                    }

                    string phase = state.ContainsKey("phase") && state["phase"] != null ? state["phase"].ToString() : "idle";
                    bool wasTaskRunning = IsTaskRunning;
                    currentPhase = phase;
                    if (phase == "thinking" || phase == "running_tool" || phase == "streaming")
                    {
                        statusDot.Fill = new SolidColorBrush(Color.FromRgb(251, 191, 36));
                        chatPanel.UpdateStatus("思考／執行中…", Color.FromRgb(251, 191, 36));
                        StartPulse();
                    }
                    else
                    {
                        statusDot.Fill = new SolidColorBrush(Color.FromRgb(52, 211, 153));
                        chatPanel.UpdateStatus("在線待機中", Color.FromRgb(52, 211, 153));
                        StopPulse();
                        if (wasTaskRunning && chatPanel.IsVisible)
                        {
                            chatPanel.ResetAutoHideTimer();
                        }
                    }

                    string activeId = state.ContainsKey("activeConversationId") && state["activeConversationId"] != null
                        ? state["activeConversationId"].ToString()
                        : "";
                    List<SessionItem> sessions = new List<SessionItem>();
                    if (state.ContainsKey("sessions") && state["sessions"] is System.Collections.IList)
                    {
                        System.Collections.IList sarr = (System.Collections.IList)state["sessions"];
                        for (int i = 0; i < sarr.Count && i < 30; i++)
                        {
                            Dictionary<string, object> sd = sarr[i] as Dictionary<string, object>;
                            if (sd == null) continue;
                            if (sd.ContainsKey("archived") && sd["archived"] is bool && (bool)sd["archived"]) continue;
                            string sid = sd.ContainsKey("id") && sd["id"] != null ? sd["id"].ToString() : "";
                            if (string.IsNullOrEmpty(sid)) continue;
                            string stitle = sd.ContainsKey("title") && sd["title"] != null ? sd["title"].ToString() : sid;
                            if (string.IsNullOrWhiteSpace(stitle)) stitle = "未命名對話";
                            string sstate = sd.ContainsKey("runState") && sd["runState"] != null ? sd["runState"].ToString() : "";
                            string supdate = sd.ContainsKey("updateTime") && sd["updateTime"] != null ? sd["updateTime"].ToString() : "";
                            bool spinned = (sd.ContainsKey("pinned") && sd["pinned"] is bool) ? (bool)sd["pinned"] : false;
                            sessions.Add(new SessionItem { id = sid, title = stitle, runState = sstate, updateTime = supdate, pinned = spinned });
                        }
                    }
                    chatPanel.UpdateSessions(sessions, activeId);

                    List<StepItem> steps = new List<StepItem>();
                    if (state.ContainsKey("liveSteps") && state["liveSteps"] is System.Collections.IList)
                    {
                        System.Collections.IList stArr = (System.Collections.IList)state["liveSteps"];
                        for (int i = 0; i < stArr.Count; i++)
                        {
                            Dictionary<string, object> std = stArr[i] as Dictionary<string, object>;
                            if (std == null) continue;
                            string title = std.ContainsKey("title") && std["title"] != null ? std["title"].ToString() : "";
                            string status = std.ContainsKey("status") && std["status"] != null ? std["status"].ToString() : "pending";
                            if (!string.IsNullOrEmpty(title)) steps.Add(new StepItem { title = title, status = status });
                        }
                    }
                    chatPanel.UpdateSteps(steps);

                    List<ChatMessage> msgs = new List<ChatMessage>();
                    if (state.ContainsKey("messages") && state["messages"] is System.Collections.IList)
                    {
                        System.Collections.IList arr = (System.Collections.IList)state["messages"];
                        for (int i = 0; i < arr.Count; i++)
                        {
                            Dictionary<string, object> d = arr[i] as Dictionary<string, object>;
                            if (d == null) continue;
                            string role = d.ContainsKey("role") && d["role"] != null ? d["role"].ToString() : "";
                            if (role != "user" && role != "assistant") continue;
                            string text = d.ContainsKey("text") && d["text"] != null ? d["text"].ToString() : "";
                            if (string.IsNullOrWhiteSpace(text)) continue;
                            string id = d.ContainsKey("id") && d["id"] != null ? d["id"].ToString() : i.ToString();
                            msgs.Add(new ChatMessage { id = id, role = role, text = text });
                        }
                    }
                    chatPanel.UpdateMessages(msgs);
                }));
            });
        }

        private bool isPulsing = false;
        private void StartPulse()
        {
            if (isPulsing) return;
            isPulsing = true;
            DoubleAnimation anim = new DoubleAnimation(1.0, 0.45, TimeSpan.FromMilliseconds(650));
            anim.AutoReverse = true;
            anim.RepeatBehavior = RepeatBehavior.Forever;
            glowRing.BeginAnimation(UIElement.OpacityProperty, anim);
        }

        private void StopPulse()
        {
            if (!isPulsing) return;
            isPulsing = false;
            glowRing.BeginAnimation(UIElement.OpacityProperty, null);
            glowRing.Opacity = 1.0;
        }
    }
}
