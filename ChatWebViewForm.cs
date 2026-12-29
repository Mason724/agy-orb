using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace AgyOrb
{
    public class ChatWebViewForm : Form
    {
        private readonly OrbWindow ownerOrb;
        private readonly WebView2 webView;
        private readonly Timer autoHideTimer;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        private bool webReady = false;
        private bool hasDraft = false;
        private int autoHideSeconds = 20;
        private bool isRecordingVoice = false;
        private bool isTranscribingVoice = false;
        private string voiceWavPath = "";
        private string lastMsgSig = "";
        private bool isDraggingHeader = false;
        private int dragStartScreenX;
        private int dragStartScreenY;
        private int dragStartFormLeft;
        private int dragStartFormTop;
        private double dragStartOrbLeft;
        private double dragStartOrbTop;
        private List<SessionItem> cachedSessions = new List<SessionItem>();
        private string cachedActiveId = "";
        private List<ChatMessage> cachedMessages = new List<ChatMessage>();
        private List<StepItem> cachedSteps = new List<StepItem>();
        private string lastStepsSig = "";
        private string pendingStatusText = "待機中";
        private string pendingStatusHex = "#34d399";
        private string pendingModelId = "";
        private string pendingScript = "traditional";

        public event EventHandler<System.Windows.DependencyPropertyChangedEventArgs> IsVisibleChanged;

        public bool IsVoiceBusy { get { return isRecordingVoice || isTranscribingVoice; } }
        public bool IsVisible { get { return this.Visible; } }
        public bool IsActive { get { return Form.ActiveForm == this; } }
        public double MinWidth { get { return 300; } }
        public double MinHeight { get { return 360; } }
        public double MaxWidth { get { return 960; } }
        public double MaxHeight { get { return 1080; } }

        public double WpfLeft
        {
            get { return this.Left / GetDpiX(); }
            set { this.Left = (int)Math.Round(value * GetDpiX()); }
        }

        public double WpfTop
        {
            get { return this.Top / GetDpiY(); }
            set { this.Top = (int)Math.Round(value * GetDpiY()); }
        }

        public double WpfWidth
        {
            get { return this.Width / GetDpiX(); }
            set { this.Width = (int)Math.Round(Math.Max(MinWidth, Math.Min(MaxWidth, value)) * GetDpiX()); }
        }

        public double WpfHeight
        {
            get { return this.Height / GetDpiY(); }
            set { this.Height = (int)Math.Round(Math.Max(MinHeight, Math.Min(MaxHeight, value)) * GetDpiY()); }
        }

        private double GetDpiX()
        {
            try
            {
                using (Graphics g = this.CreateGraphics())
                {
                    return g.DpiX / 96.0;
                }
            }
            catch { return 1.0; }
        }

        private double GetDpiY()
        {
            try
            {
                using (Graphics g = this.CreateGraphics())
                {
                    return g.DpiY / 96.0;
                }
            }
            catch { return 1.0; }
        }

        public ChatWebViewForm(OrbWindow orb)
        {
            this.ownerOrb = orb;
            this.json.MaxJsonLength = int.MaxValue;
            this.Text = "";
            this.ControlBox = false;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.StartPosition = FormStartPosition.Manual;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.BackColor = Color.FromArgb(19, 15, 29);
            this.Padding = new Padding(0);
            this.MinimumSize = new Size(300, 360);
            this.MaximumSize = new Size(960, 1080);
            this.Size = new Size(416, 560);
            this.DoubleBuffered = true;

            webView = new WebView2();
            webView.Dock = DockStyle.Fill;
            webView.DefaultBackgroundColor = Color.FromArgb(19, 15, 29);
            this.Controls.Add(webView);

            autoHideTimer = new Timer();
            autoHideTimer.Interval = 20000;
            autoHideTimer.Tick += (s, e) =>
            {
                if (!this.Visible)
                {
                    autoHideTimer.Stop();
                    return;
                }
                bool cursorInside = this.Bounds.Contains(Cursor.Position);
                if (IsVoiceBusy || ownerOrb.IsTaskRunning || cursorInside || (this.IsActive && hasDraft))
                {
                    ResetAutoHideTimer();
                    return;
                }
                autoHideTimer.Stop();
                this.Hide();
            };

            this.HandleCreated += (s, e) =>
            {
                try
                {
                    int one = 1;
                    int darkBgr = 0x001D0F13;   // #130F1D in BGR
                    int colorNone = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE: disable system white border
                    int roundPref = NativeMethods.DWMWCP_ROUND;
                    NativeMethods.DwmSetWindowAttribute(this.Handle, 20, ref one, Marshal.SizeOf(typeof(int)));       // DWMWA_USE_IMMERSIVE_DARK_MODE
                    NativeMethods.DwmSetWindowAttribute(this.Handle, 33, ref roundPref, Marshal.SizeOf(typeof(int))); // DWMWA_WINDOW_CORNER_PREFERENCE
                    NativeMethods.DwmSetWindowAttribute(this.Handle, 34, ref colorNone, Marshal.SizeOf(typeof(int))); // DWMWA_BORDER_COLOR
                    NativeMethods.DwmSetWindowAttribute(this.Handle, 35, ref darkBgr, Marshal.SizeOf(typeof(int)));   // DWMWA_CAPTION_COLOR
                }
                catch { }
                ApplyRoundedRegion();
            };

            this.SizeChanged += (s, e) => ApplyRoundedRegion();

            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible) ResetAutoHideTimer();
                else autoHideTimer.Stop();
                if (IsVisibleChanged != null)
                {
                    IsVisibleChanged(this, default(System.Windows.DependencyPropertyChangedEventArgs));
                }
            };

            this.Activated += (s, e) => { ownerOrb.BringOrbAbovePanel(); };
            this.ResizeEnd += (s, e) =>
            {
                ownerOrb.SavePanelSize(this.WpfWidth, this.WpfHeight);
                ownerOrb.BringOrbAbovePanel();
                ResetAutoHideTimer();
            };

            InitializeWebViewAsync();
        }

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("user32.dll")]
        private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);

        private void ApplyRoundedRegion()
        {
            try
            {
                if (!this.IsHandleCreated || this.Width <= 0 || this.Height <= 0) return;
                IntPtr rgn = CreateRoundRectRgn(0, 0, this.Width + 1, this.Height + 1, 36, 36);
                if (rgn != IntPtr.Zero)
                {
                    if (SetWindowRgn(this.Handle, rgn, true) == 0)
                    {
                        DeleteObject(rgn);
                    }
                }
            }
            catch { }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_NCCALCSIZE = 0x0083;
            const int WM_NCHITTEST = 0x0084;
            const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;
            if (m.Msg == WM_NCCALCSIZE && m.WParam != IntPtr.Zero)
            {
                m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == WM_NCHITTEST)
            {
                base.WndProc(ref m);
                int lp = m.LParam.ToInt32();
                int x = (short)(lp & 0xFFFF);
                int y = (short)((lp >> 16) & 0xFFFF);
                Point pt = this.PointToClient(new Point(x, y));
                const int grip = 6;
                bool left = pt.X <= grip;
                bool right = pt.X >= this.ClientSize.Width - grip;
                bool top = pt.Y <= grip;
                bool bottom = pt.Y >= this.ClientSize.Height - grip;
                if (top && left) m.Result = (IntPtr)HTTOPLEFT;
                else if (top && right) m.Result = (IntPtr)HTTOPRIGHT;
                else if (bottom && left) m.Result = (IntPtr)HTBOTTOMLEFT;
                else if (bottom && right) m.Result = (IntPtr)HTBOTTOMRIGHT;
                else if (left) m.Result = (IntPtr)HTLEFT;
                else if (right) m.Result = (IntPtr)HTRIGHT;
                else if (top) m.Result = (IntPtr)HTTOP;
                else if (bottom) m.Result = (IntPtr)HTBOTTOM;
                return;
            }
            base.WndProc(ref m);
        }

        private async void InitializeWebViewAsync()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string userData = Path.Combine(baseDir, "webview2-data");
                if (!Directory.Exists(userData)) Directory.CreateDirectory(userData);
                CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, userData, null);
                await webView.EnsureCoreWebView2Async(env);
                webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
                webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
                webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
                webView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
                webView.CoreWebView2.AddWebResourceRequestedFilter("https://orb-local.invalid/*", CoreWebView2WebResourceContext.Image);
                webView.CoreWebView2.WebResourceRequested += (rs, re) =>
                {
                    try
                    {
                        Uri reqUri = new Uri(re.Request.Uri);
                        string q = reqUri.Query ?? "";
                        string pEncoded = "";
                        if (q.StartsWith("?p=")) pEncoded = q.Substring(3);
                        string local = Uri.UnescapeDataString(pEncoded);
                        if (!string.IsNullOrEmpty(local) && File.Exists(local))
                        {
                            string ext = Path.GetExtension(local).ToLowerInvariant();
                            if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".webp" || ext == ".gif" || ext == ".bmp")
                            {
                                FileStream fs = new FileStream(local, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                                string headers = "Content-Type: " + GetMimeType(local) + "\r\nCache-Control: max-age=3600";
                                re.Response = webView.CoreWebView2.Environment.CreateWebResourceResponse(fs, 200, "OK", headers);
                                return;
                            }
                        }
                        re.Response = webView.CoreWebView2.Environment.CreateWebResourceResponse(null, 404, "Not Found", "");
                    }
                    catch (Exception ex)
                    {
                        NativeMethods.LogOrb("[WebView2] img serve error: " + ex.Message);
                    }
                };
                webView.CoreWebView2.NavigationStarting += (ns, ne) =>
                {
                    if (ne.Uri.StartsWith("http://") || ne.Uri.StartsWith("https://"))
                    {
                        ne.Cancel = true;
                        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ne.Uri) { UseShellExecute = true }); } catch { }
                    }
                };
                webView.CoreWebView2.NewWindowRequested += (ns, ne) =>
                {
                    ne.Handled = true;
                    if (ne.Uri.StartsWith("http://") || ne.Uri.StartsWith("https://"))
                    {
                        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ne.Uri) { UseShellExecute = true }); } catch { }
                    }
                };

                string htmlPath = Path.Combine(baseDir, "chat-ui.html");
                if (File.Exists(htmlPath))
                {
                    webView.CoreWebView2.Navigate(new Uri(htmlPath).AbsoluteUri);
                }
                else
                {
                    webView.CoreWebView2.NavigateToString("<body style='background:#130f1d;color:#f5f0ff;font-family:sans-serif;padding:20px'>chat-ui.html missing</body>");
                }
                NativeMethods.LogOrb("[WebView2] Initialized successfully");
            }
            catch (Exception ex)
            {
                NativeMethods.LogOrb("[WebView2] Init error: " + ex);
            }
        }

        private void ExecJs(string script)
        {
            if (!webReady || webView.IsDisposed || webView.CoreWebView2 == null) return;
            try
            {
                if (this.InvokeRequired)
                {
                    this.BeginInvoke(new Action(() => ExecJs(script)));
                    return;
                }
                webView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch { }
        }

        private string ToJsJson(object obj)
        {
            return json.Serialize(obj);
        }

        private void OnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                Dictionary<string, object> msg = json.Deserialize<Dictionary<string, object>>(e.WebMessageAsJson);
                if (msg == null || !msg.ContainsKey("type")) return;
                string type = msg["type"].ToString();

                if (type == "ready")
                {
                    webReady = true;
                    PushInitialState();
                }
                else if (type == "hide")
                {
                    this.Hide();
                }
                else if (type == "newSession")
                {
                    ForceClearChat();
                    ownerOrb.RequestNewSession();
                }
                else if (type == "startResize" && msg.ContainsKey("ht"))
                {
                    int ht = Convert.ToInt32(msg["ht"]);
                    if (ht >= 10 && ht <= 17)
                    {
                        NativeMethods.ReleaseCapture();
                        NativeMethods.SendMessage(this.Handle, NativeMethods.WM_NCLBUTTONDOWN, new IntPtr(ht), IntPtr.Zero);
                    }
                }
                else if (type == "selectSession" && msg.ContainsKey("id") && msg["id"] != null)
                {
                    ownerOrb.RequestSelectSession(msg["id"].ToString());
                }
                else if (type == "selectModel" && msg.ContainsKey("model") && msg["model"] != null)
                {
                    ownerOrb.SetSelectedModel(msg["model"].ToString());
                }
                else if (type == "toggleVoice")
                {
                    StartVoiceInput(false);
                }
                else if (type == "toggleScript")
                {
                    ownerOrb.SetVoiceScript(ownerOrb.IsTraditionalScript ? "simplified" : "traditional");
                }
                else if (type == "pickFiles")
                {
                    OpenFilePicker();
                }
                else if (type == "pasteImageBase64" && msg.ContainsKey("dataUrl") && msg["dataUrl"] != null)
                {
                    SavePastedDataUrl(msg["dataUrl"].ToString());
                }
                else if (type == "openUrl" && msg.ContainsKey("url") && msg["url"] != null)
                {
                    string url = msg["url"].ToString();
                    if (url.StartsWith("http://") || url.StartsWith("https://"))
                    {
                        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
                    }
                }
                else if (type == "active")
                {
                    if (msg.ContainsKey("hasDraft") && msg["hasDraft"] is bool)
                    {
                        hasDraft = (bool)msg["hasDraft"];
                    }
                    ResetAutoHideTimer();
                }
                else if (type == "dragStart")
                {
                    isDraggingHeader = true;
                    dragStartScreenX = Convert.ToInt32(msg["sx"]);
                    dragStartScreenY = Convert.ToInt32(msg["sy"]);
                    dragStartFormLeft = this.Left;
                    dragStartFormTop = this.Top;
                    dragStartOrbLeft = ownerOrb.Left;
                    dragStartOrbTop = ownerOrb.Top;
                    ownerOrb.BeginPanelLinkedDrag();
                }
                else if (type == "dragMove" && isDraggingHeader)
                {
                    if ((NativeMethods.GetAsyncKeyState(0x01) & 0x8000) == 0)
                    {
                        isDraggingHeader = false;
                        ownerOrb.EndPanelLinkedDrag();
                        ResetAutoHideTimer();
                        return;
                    }
                    int sx = Convert.ToInt32(msg["sx"]);
                    int sy = Convert.ToInt32(msg["sy"]);
                    int dx = sx - dragStartScreenX;
                    int dy = sy - dragStartScreenY;
                    this.Location = new Point(dragStartFormLeft + dx, dragStartFormTop + dy);
                    double dpiX = GetDpiX();
                    double dpiY = GetDpiY();
                    ownerOrb.MoveLinkedFromPanel(dragStartOrbLeft + (dx / dpiX), dragStartOrbTop + (dy / dpiY));
                }
                else if (type == "dragEnd" && isDraggingHeader)
                {
                    isDraggingHeader = false;
                    ownerOrb.EndPanelLinkedDrag();
                    ResetAutoHideTimer();
                }
                else if (type == "send")
                {
                    string text = msg.ContainsKey("text") && msg["text"] != null ? msg["text"].ToString().Trim() : "";
                    StringBuilder payload = new StringBuilder();
                    if (!string.IsNullOrEmpty(text)) payload.Append(text);
                    if (msg.ContainsKey("attachments") && msg["attachments"] is System.Collections.IList)
                    {
                        foreach (object o in (System.Collections.IList)msg["attachments"])
                        {
                            string path = o != null ? o.ToString() : "";
                            if (string.IsNullOrEmpty(path)) continue;
                            if (payload.Length > 0) payload.Append("\n");
                            payload.Append("[Attachment: " + GetMimeType(path) + " (" + path + ")]");
                        }
                    }
                    string finalText = payload.ToString();
                    if (!string.IsNullOrEmpty(finalText))
                    {
                        hasDraft = false;
                        Task.Factory.StartNew(() =>
                        {
                            ownerOrb.SendMessage(finalText);
                        });
                    }
                    ResetAutoHideTimer();
                }
            }
            catch (Exception ex)
            {
                NativeMethods.LogOrb("[WebView2] msg error: " + ex.Message);
            }
        }

        private void PushInitialState()
        {
            string avatarPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "avatar.jpg");
            if (File.Exists(avatarPath))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(avatarPath);
                    string b64 = "data:image/jpeg;base64," + Convert.ToBase64String(bytes);
                    ExecJs("window.orbHost.setAvatar(" + ToJsJson(b64) + ");");
                }
                catch { }
            }
            ApplyLanguage();
            UpdateModelLabel(pendingModelId);
            UpdateScriptLabel(pendingScript);
            ExecJs("window.orbHost.setStatus(" + ToJsJson(pendingStatusText) + "," + ToJsJson(pendingStatusHex) + ");");
            UpdateSessions(cachedSessions, cachedActiveId);
            UpdateSteps(cachedSteps);
            UpdateMessages(cachedMessages);
        }

        private void OpenFilePicker()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = NativeMethods.Tr("選擇要附加的圖片或檔案", "选择要附加的图片或文件", "Select images or files");
                dlg.Multiselect = true;
                dlg.Filter = "All Files (*.*)|*.*|Images (*.png;*.jpg;*.jpeg;*.webp;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.webp;*.gif;*.bmp";
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.FileNames != null)
                {
                    foreach (string f in dlg.FileNames)
                    {
                        if (!string.IsNullOrEmpty(f) && File.Exists(f))
                        {
                            AddAttachmentToUi(f);
                        }
                    }
                }
            }
        }

        private void SavePastedDataUrl(string dataUrl)
        {
            try
            {
                int comma = dataUrl.IndexOf(',');
                if (comma < 0) return;
                byte[] bytes = Convert.FromBase64String(dataUrl.Substring(comma + 1));
                string uploadDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "uploads");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);
                string filePath = Path.Combine(uploadDir, "paste_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png");
                File.WriteAllBytes(filePath, bytes);
                AddAttachmentToUi(filePath);
            }
            catch (Exception ex)
            {
                NativeMethods.LogOrb("[WebView2] paste image error: " + ex.Message);
            }
        }

        private void AddAttachmentToUi(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            bool isImg = ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".webp" || ext == ".gif" || ext == ".bmp";
            string thumb = "";
            if (isImg)
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    if (bytes.Length < 4 * 1024 * 1024)
                    {
                        thumb = "data:" + GetMimeType(path) + ";base64," + Convert.ToBase64String(bytes);
                    }
                }
                catch { }
            }
            var item = new Dictionary<string, object>
            {
                { "path", path },
                { "name", Path.GetFileName(path) },
                { "thumb", thumb }
            };
            ExecJs("window.orbHost.addAttachment(" + ToJsJson(item) + ");");
        }

        private static string GetMimeType(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".jpg" || ext == ".jpeg") return "image/jpeg";
            if (ext == ".png") return "image/png";
            if (ext == ".webp") return "image/webp";
            if (ext == ".gif") return "image/gif";
            if (ext == ".bmp") return "image/bmp";
            if (ext == ".pdf") return "application/pdf";
            if (ext == ".txt" || ext == ".log") return "text/plain";
            if (ext == ".md") return "text/markdown";
            if (ext == ".json") return "application/json";
            if (ext == ".zip") return "application/zip";
            return "application/octet-stream";
        }

        public void AnimateOpen()
        {
            ResetAutoHideTimer();
        }

        public void FocusInput()
        {
            ExecJs("window.orbHost.focusInput();");
        }

        public void ApplyAutoHideSeconds(int seconds)
        {
            autoHideSeconds = Math.Max(0, Math.Min(600, seconds));
            if (autoHideSeconds <= 0) autoHideTimer.Stop();
            else
            {
                autoHideTimer.Interval = autoHideSeconds * 1000;
                if (this.Visible) ResetAutoHideTimer();
            }
        }

        public void ResetAutoHideTimer()
        {
            if (!this.Visible) return;
            autoHideTimer.Stop();
            if (autoHideSeconds > 0) autoHideTimer.Start();
        }

        public void ApplyLanguage()
        {
            ExecJs("window.orbHost.setLanguage(" + ToJsJson(NativeMethods.CurrentLanguage) + ");");
            ExecJs("window.orbHost.setTitle(" + ToJsJson(NativeMethods.Tr("Agy Orb", "Agy Orb", "Agy Orb")) + ");");
            ExecJs("window.orbHost.setEmptyTip(" + ToJsJson(NativeMethods.Tr("在下方輸入訊息即可開始對話 ✨", "在下方输入消息即可开始对话 ✨", "Type a message below to chat ✨")) + ");");
        }

        public void UpdateModelLabel(string modelId)
        {
            pendingModelId = modelId ?? "";
            ExecJs("window.orbHost.setModel(" + ToJsJson(pendingModelId) + ");");
        }

        public void UpdateScriptLabel(string script)
        {
            pendingScript = script ?? "traditional";
            ExecJs("window.orbHost.setScript(" + ToJsJson(pendingScript) + ");");
        }

        public void UpdateResizeGripSide(bool orbOnRight) { }
        public void ResetMessageSignature() { lastMsgSig = "__RESET__"; lastStepsSig = "__RESET__"; }

        public void ForceClearChat()
        {
            cachedMessages = new List<ChatMessage>();
            cachedSteps = new List<StepItem>();
            lastMsgSig = "__EMPTY__";
            lastStepsSig = "__EMPTY__";
            ExecJs("window.orbHost.clearChat();");
        }

        public void UpdateSteps(List<StepItem> steps)
        {
            cachedSteps = steps ?? new List<StepItem>();
            StringBuilder sb = new StringBuilder();
            foreach (StepItem st in cachedSteps)
            {
                sb.Append(st.status).Append(':').Append(st.title).Append('|');
            }
            string sig = sb.ToString();
            if (sig == lastStepsSig) return;
            lastStepsSig = sig;
            var arr = new List<Dictionary<string, object>>();
            foreach (StepItem st in cachedSteps)
            {
                arr.Add(new Dictionary<string, object>
                {
                    { "title", st.title ?? "" },
                    { "status", st.status ?? "pending" }
                });
            }
            ExecJs("window.orbHost.setSteps(" + ToJsJson(arr) + ");");
        }

        public void UpdateStatus(string phaseText, System.Windows.Media.Color dotColor)
        {
            pendingStatusText = phaseText ?? "";
            pendingStatusHex = string.Format("#{0:X2}{1:X2}{2:X2}", dotColor.R, dotColor.G, dotColor.B);
            ExecJs("window.orbHost.setStatus(" + ToJsJson(pendingStatusText) + "," + ToJsJson(pendingStatusHex) + ");");
        }

        public void UpdateSessions(List<SessionItem> sessions, string activeId)
        {
            cachedSessions = sessions ?? new List<SessionItem>();
            cachedActiveId = activeId ?? "";
            var arr = new List<Dictionary<string, object>>();
            foreach (SessionItem s in cachedSessions)
            {
                arr.Add(new Dictionary<string, object>
                {
                    { "id", s.id },
                    { "title", s.title },
                    { "runState", s.runState },
                    { "pinned", s.pinned },
                    { "relTime", s.RelativeTime() }
                });
            }
            ExecJs("window.orbHost.setSessions(" + ToJsJson(arr) + "," + ToJsJson(cachedActiveId) + ");");
        }

        private static string DecodeFileUrlToLocalPath(string rawUrl)
        {
            try
            {
                string trimmed = (rawUrl ?? "").Trim();
                if (trimmed.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                {
                    Uri uri = new Uri(trimmed);
                    string p = Uri.UnescapeDataString(uri.LocalPath);
                    if (File.Exists(p)) return p;
                    string alt = Uri.UnescapeDataString(trimmed.Substring(7)).TrimStart('/').Replace('/', '\\');
                    if (File.Exists(alt)) return alt;
                }
                else if (File.Exists(trimmed))
                {
                    return trimmed;
                }
            }
            catch { }
            return "";
        }

        private static List<string> ExtractLocalImagesAsDataUrls(string s)
        {
            List<string> outUrls = new List<string>();
            if (string.IsNullOrEmpty(s)) return outUrls;
            System.Text.RegularExpressions.MatchCollection ms = System.Text.RegularExpressions.Regex.Matches(s, @"!\[[^\]]*\]\((file://[^)\s]+)\)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            foreach (System.Text.RegularExpressions.Match m in ms)
            {
                try
                {
                    string raw = m.Groups[1].Value;
                    if (raw == "file:///...") continue;
                    string local = DecodeFileUrlToLocalPath(raw);
                    if (!string.IsNullOrEmpty(local) && File.Exists(local))
                    {
                        outUrls.Add("https://orb-local.invalid/img?p=" + Uri.EscapeDataString(local));
                    }
                    else
                    {
                        NativeMethods.LogOrb("[WebView2] local image not found: " + raw);
                    }
                }
                catch (Exception ex)
                {
                    NativeMethods.LogOrb("[WebView2] local image error: " + ex.Message);
                }
            }
            return outUrls;
        }

        public void UpdateMessages(List<ChatMessage> msgs)
        {
            cachedMessages = msgs ?? new List<ChatMessage>();
            StringBuilder sb = new StringBuilder();
            foreach (ChatMessage m in cachedMessages)
            {
                sb.Append(m.id).Append(':').Append((m.text ?? "").Length).Append('|');
            }
            string sig = sb.ToString();
            if (sig == lastMsgSig) return;
            lastMsgSig = sig;
            var arr = new List<Dictionary<string, object>>();
            foreach (ChatMessage m in cachedMessages)
            {
                arr.Add(new Dictionary<string, object>
                {
                    { "id", m.id },
                    { "role", m.role },
                    { "text", m.text },
                    { "images", ExtractLocalImagesAsDataUrls(m.text) }
                });
            }
            ExecJs("window.orbHost.setMessages(" + ToJsJson(arr) + ");");
        }

        private bool HasLocalSenseVoice(out string exePath, out string modelPath, out string tokensPath)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            exePath = Path.Combine(baseDir, "voice", "sherpa-onnx-v2.0.4-win-x64-shared-MD-Release-no-tts", "bin", "sherpa-onnx-offline.exe");
            string modelDir = Path.Combine(baseDir, "voice", "sherpa-onnx-sense-voice-zh-en-ja-ko-yue-int8-2024-07-17");
            modelPath = Path.Combine(modelDir, "model.int8.onnx");
            tokensPath = Path.Combine(modelDir, "tokens.txt");
            return File.Exists(exePath) && File.Exists(modelPath) && File.Exists(tokensPath);
        }

        public void StartVoiceInput(bool fromGlobalHotkey = false)
        {
            string exePath, modelPath, tokensPath;
            if (!HasLocalSenseVoice(out exePath, out modelPath, out tokensPath))
            {
                NativeMethods.LogOrb("[Voice] Local SenseVoice files missing, falling back to Win+H");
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
                    if (!fromGlobalHotkey) ExecJs("window.orbHost.captureSelection();");
                    voiceWavPath = Path.Combine(Path.GetTempPath(), "agyorb_voice_" + DateTime.Now.Ticks + ".wav");
                    NativeMethods.mciSendString("close agyorbrec", null, 0, IntPtr.Zero);
                    int r1 = NativeMethods.mciSendString("open new Type waveaudio Alias agyorbrec", null, 0, IntPtr.Zero);
                    NativeMethods.mciSendString("set agyorbrec bitspersample 16 channels 1 samplespersec 16000 alignment 2 bytespersec 32000", null, 0, IntPtr.Zero);
                    int r2 = NativeMethods.mciSendString("record agyorbrec", null, 0, IntPtr.Zero);
                    if (r1 != 0 || r2 != 0)
                    {
                        NativeMethods.LogOrb("[Voice] mci start failed open=" + r1 + " record=" + r2);
                        NativeMethods.mciSendString("close agyorbrec", null, 0, IntPtr.Zero);
                        NativeMethods.PlayBeep(330, 90);
                        ExecJs("window.orbHost.setMicState('idle');");
                        if (fromGlobalHotkey) ownerOrb.UpdateVoicePill(NativeMethods.Tr("⚠ 麥克風啟動失敗", "⚠ 麦克风启动失败", "⚠ Mic start failed"), System.Windows.Media.Color.FromRgb(244, 63, 94), ownerOrb.VoicePillHoldMs);
                        ownerOrb.OnVoiceFinished();
                        return;
                    }
                    isRecordingVoice = true;
                    ExecJs("window.orbHost.setMicState('recording');");
                    UpdateStatus(NativeMethods.Tr("錄音中… (再按停止)", "录音中… (再按停止)", "Recording…"), System.Windows.Media.Color.FromRgb(244, 63, 94));
                    if (fromGlobalHotkey) ownerOrb.UpdateVoicePill(NativeMethods.Tr("🎙 錄音中…", "🎙 录音中…", "🎙 Recording…"), System.Windows.Media.Color.FromRgb(244, 63, 94), 0);
                    NativeMethods.PlayBeep(880, 70);
                }
                catch (Exception ex)
                {
                    NativeMethods.LogOrb("[Voice] start exception: " + ex);
                    NativeMethods.PlayBeep(330, 90);
                    isRecordingVoice = false;
                    ExecJs("window.orbHost.setMicState('idle');");
                    ownerOrb.OnVoiceFinished();
                }
                return;
            }

            isRecordingVoice = false;
            string wavToRead = voiceWavPath;
            int rStop = NativeMethods.mciSendString("stop agyorbrec", null, 0, IntPtr.Zero);
            int rSave = NativeMethods.mciSendString("save agyorbrec \"" + wavToRead + "\"", null, 0, IntPtr.Zero);
            NativeMethods.mciSendString("close agyorbrec", null, 0, IntPtr.Zero);
            if (rSave != 0 || !File.Exists(wavToRead))
            {
                NativeMethods.LogOrb("[Voice] mci save failed stop=" + rStop + " save=" + rSave);
                NativeMethods.PlayBeep(330, 90);
                ExecJs("window.orbHost.setMicState('idle');");
                if (fromGlobalHotkey) ownerOrb.UpdateVoicePill(NativeMethods.Tr("⚠ 錄音儲存失敗", "⚠ 录音保存失败", "⚠ Save failed"), System.Windows.Media.Color.FromRgb(244, 63, 94), ownerOrb.VoicePillHoldMs);
                ownerOrb.OnVoiceFinished();
                return;
            }

            isTranscribingVoice = true;
            ExecJs("window.orbHost.setMicState('transcribing');");
            UpdateStatus(NativeMethods.Tr("本機辨識中…", "本地识别中…", "Transcribing…"), System.Windows.Media.Color.FromRgb(251, 191, 36));
            if (fromGlobalHotkey) ownerOrb.UpdateVoicePill(NativeMethods.Tr("⏳ 辨識中…", "⏳ 识别中…", "⏳ Transcribing…"), System.Windows.Media.Color.FromRgb(251, 191, 36), 0);
            NativeMethods.PlayBeep(620, 60);

            Task.Factory.StartNew(() =>
            {
                string recognized = "";
                try
                {
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = exePath,
                        Arguments = string.Format("--tokens=\"{0}\" --sense-voice-model=\"{1}\" --sense-voice-use-itn=1 --num-threads=4 \"{2}\"", tokensPath, modelPath, wavToRead),
                        WorkingDirectory = Path.GetDirectoryName(exePath),
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8
                    };
                    using (var p = System.Diagnostics.Process.Start(psi))
                    {
                        var errTask = Task.Factory.StartNew(() => p.StandardError.ReadToEnd());
                        string stdout = p.StandardOutput.ReadToEnd();
                        p.WaitForExit(15000);
                        string stderr = errTask.Wait(2000) ? errTask.Result : "";
                        string[] lines = (stdout + "\n" + stderr).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                        var ser = new JavaScriptSerializer();
                        for (int i = lines.Length - 1; i >= 0; i--)
                        {
                            string ln = lines[i].Trim();
                            if (ln.StartsWith("{") && ln.Contains("\"text\""))
                            {
                                var obj = ser.Deserialize<Dictionary<string, object>>(ln);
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

                this.BeginInvoke(new Action(() =>
                {
                    isTranscribingVoice = false;
                    ExecJs("window.orbHost.setMicState('idle');");
                    if (!string.IsNullOrEmpty(recognized))
                    {
                        recognized = NativeMethods.ConvertChineseScript(recognized, ownerOrb.IsTraditionalScript);
                        NativeMethods.PlayBeep(1046, 60);
                        if (!fromGlobalHotkey || (this.Visible && this.IsActive))
                        {
                            ExecJs("window.orbHost.insertTextAtCaret(" + ToJsJson(recognized) + ");");
                        }
                        else
                        {
                            IntPtr targetHwnd = ownerOrb.GetExternalPasteTargetHwnd();
                            string textToType = recognized;
                            if (fromGlobalHotkey) ownerOrb.UpdateVoicePill(NativeMethods.Tr("✓ 已輸入", "✓ 已输入", "✓ Typed"), System.Windows.Media.Color.FromRgb(52, 211, 153), ownerOrb.VoicePillHoldMs);
                            Task.Factory.StartNew(() =>
                            {
                                var sw = System.Diagnostics.Stopwatch.StartNew();
                                if (targetHwnd != IntPtr.Zero && NativeMethods.GetForegroundWindow() != targetHwnd)
                                {
                                    NativeMethods.SetForegroundWindow(targetHwnd);
                                    System.Threading.Thread.Sleep(25);
                                }
                                uint sent = NativeMethods.TypeUnicodeText(textToType);
                                sw.Stop();
                                NativeMethods.LogOrb("[Voice] typed via SendInput (len=" + textToType.Length + ", events=" + sent + ", ms=" + sw.ElapsedMilliseconds + ", hwnd=" + targetHwnd + ")");
                            });
                        }
                    }
                    else
                    {
                        NativeMethods.PlayBeep(330, 90);
                        if (fromGlobalHotkey) ownerOrb.UpdateVoicePill(NativeMethods.Tr("未辨識到語音", "未识别到语音", "No speech detected"), System.Windows.Media.Color.FromRgb(148, 163, 184), ownerOrb.VoicePillHoldMs);
                    }
                    ResetAutoHideTimer();
                    ownerOrb.OnVoiceFinished();
                }));
            });
        }
    }
}
