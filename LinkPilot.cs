// LinkPilot - open links in the browser that is already running.
//
// Behaviour when a link is clicked:
//   * exactly one browser window open  -> link opens there directly
//   * several browsers open            -> picker shows only the open ones
//   * no browser open                  -> picker shows all installed browsers
//   * hold SHIFT while clicking        -> picker always shows all browsers
//
// Build with build.bat (uses the C# compiler that ships with Windows).
// Written for C# 5 so the built-in csc.exe can compile it.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LinkPilot
{
    class Browser
    {
        public string Name;
        public string ExePath;
        public bool Running;
        // Filled in when the browser is running: the exact exe of the open
        // window and the profile arguments it was started with, so the link
        // goes into that same window instead of starting a new instance.
        public string RunExe;
        public int RunPid;   // profile args are read from this process only when the link is opened
    }

    static class Program
    {
        public const string AppName = "LinkPilot";
        const string ProgId = "LinkPilotURL";
        const string FileProgId = "LinkPilotHTML";
        static readonly string[] FileExts = { ".html", ".htm", ".xhtml", ".shtml", ".mhtml", ".mht" };

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Length > 0 && args[0] == "--register") { Register(); return 0; }
            if (args.Length > 0 && args[0] == "--unregister") { Unregister(); return 0; }

            if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
            {
                MessageBox.Show(
                    "LinkPilot is running correctly.\n\n" +
                    "Set it as your default browser (Settings > Apps > Default apps > LinkPilot)\n" +
                    "and click any link to use it.\n\n" +
                    "To register again:   LinkPilot.exe --register\n" +
                    "To remove:           LinkPilot.exe --unregister",
                    AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            string url = args[0];
            bool forceAll = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;

            List<Browser> all = BrowserFinder.GetInstalled();
            if (all.Count == 0)
            {
                MessageBox.Show("No browsers were found on this PC.", AppName,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }

            List<Browser> running = all.Where(b => b.Running).ToList();

            if (!forceAll && running.Count == 1)
            {
                Launcher.Open(running[0], url);
                return 0;
            }

            bool onlyRunning = !forceAll && running.Count > 1;
            List<Browser> shown = onlyRunning ? running : all;
            Application.Run(new PickerForm(url, shown, all, onlyRunning));
            return 0;
        }

        // ---------- registration (current user only, no admin needed) ----------

        static void Register()
        {
            string exe = Application.ExecutablePath;
            string openCmd = "\"" + exe + "\" \"%1\"";
            string icon = "\"" + exe + "\",0";
            string clientKey = @"Software\Clients\StartMenuInternet\" + AppName;

            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + ProgId))
            {
                k.SetValue("", "LinkPilot URL");
                using (RegistryKey i = k.CreateSubKey("DefaultIcon")) i.SetValue("", icon);
                using (RegistryKey c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", openCmd);
            }

            // ProgId for local HTML files
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + FileProgId))
            {
                k.SetValue("", "HTML Document (LinkPilot)");
                using (RegistryKey i = k.CreateSubKey("DefaultIcon")) i.SetValue("", icon);
                using (RegistryKey c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", openCmd);
            }

            // show LinkPilot in the "Open with" menu of these files
            foreach (string ext in FileExts)
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + ext + @"\OpenWithProgids"))
                    k.SetValue(FileProgId, new byte[0], RegistryValueKind.None);

            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(clientKey))
            {
                k.SetValue("", AppName);
                using (RegistryKey i = k.CreateSubKey("DefaultIcon")) i.SetValue("", icon);
                using (RegistryKey c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", "\"" + exe + "\"");
                using (RegistryKey cap = k.CreateSubKey("Capabilities"))
                {
                    cap.SetValue("ApplicationName", AppName);
                    cap.SetValue("ApplicationDescription", "Opens links in the browser that is already open.");
                    cap.SetValue("ApplicationIcon", icon);
                    using (RegistryKey sm = cap.CreateSubKey("StartMenu")) sm.SetValue("StartMenuInternet", AppName);
                    using (RegistryKey ua = cap.CreateSubKey("URLAssociations"))
                    {
                        ua.SetValue("http", ProgId);
                        ua.SetValue("https", ProgId);
                    }
                    using (RegistryKey fa = cap.CreateSubKey("FileAssociations"))
                        foreach (string ext in FileExts) fa.SetValue(ext, FileProgId);
                }
            }

            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications"))
                k.SetValue(AppName, clientKey + @"\Capabilities");

            NativeMethods.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);

            MessageBox.Show(
                "LinkPilot is registered.\n\n" +
                "Windows Settings will open now. Set LinkPilot as the default for HTTP, HTTPS, " +
                ".html and .htm (on Windows 11: click 'Set default' at the top).\n\n" +
                "Note: keep LinkPilot.exe in this folder. If you move it, run build.bat again.",
                AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);

            try { Process.Start("ms-settings:defaultapps?registeredAppUser=" + AppName); }
            catch
            {
                try { Process.Start("ms-settings:defaultapps"); } catch { }
            }
        }

        static void Unregister()
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\" + ProgId, false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\" + FileProgId, false); } catch { }
            foreach (string ext in FileExts)
            {
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + ext + @"\OpenWithProgids", true))
                        if (k != null) k.DeleteValue(FileProgId, false);
                }
                catch { }
            }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Clients\StartMenuInternet\" + AppName, false); } catch { }
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\RegisteredApplications", true))
                    if (k != null) k.DeleteValue(AppName, false);
            }
            catch { }
            NativeMethods.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
            MessageBox.Show("LinkPilot was removed. Pick a new default browser in Windows Settings.",
                AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    static class NativeMethods
    {
        [DllImport("shell32.dll")]
        public static extern void SHChangeNotify(int wEventId, int uFlags, IntPtr dwItem1, IntPtr dwItem2);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(int access, bool inherit, int pid);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);

        [DllImport("kernel32.dll")]
        public static extern bool CloseHandle(IntPtr h);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        public static extern int SetWindowTheme(IntPtr hwnd, string appName, string idList);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    }

    // ---------- light / dark theme (follows Windows "app mode") ----------

    static class Theme
    {
        public static readonly bool Dark = ReadDark();

        public static readonly Color Back      = Dark ? Color.FromArgb(32, 32, 32)    : SystemColors.Control;
        public static readonly Color Text      = Dark ? Color.FromArgb(240, 240, 240) : SystemColors.ControlText;
        public static readonly Color Dim       = Dark ? Color.FromArgb(160, 160, 160) : Color.DimGray;
        public static readonly Color BtnBack   = Dark ? Color.FromArgb(45, 45, 45)    : Color.White;
        public static readonly Color BtnHover  = Dark ? Color.FromArgb(60, 60, 60)    : Color.FromArgb(229, 241, 251);
        public static readonly Color BtnDown   = Dark ? Color.FromArgb(72, 72, 72)    : Color.FromArgb(204, 228, 247);
        public static readonly Color Border    = Dark ? Color.FromArgb(70, 70, 70)    : Color.FromArgb(200, 200, 200);
        public static readonly Color Accent    = Dark ? Color.FromArgb(96, 165, 250)  : Color.FromArgb(37, 99, 235);

        static bool ReadDark()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return v is int && (int)v == 0;
                }
            }
            catch { return false; }
        }

        public static void StyleButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.UseVisualStyleBackColor = false;
            b.BackColor = BtnBack;
            b.ForeColor = Text;
            b.FlatAppearance.BorderColor = Border;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = BtnHover;
            b.FlatAppearance.MouseDownBackColor = BtnDown;
            // highlight the keyboard-focused button with the accent colour
            b.GotFocus += delegate { b.FlatAppearance.BorderColor = Accent; };
            b.LostFocus += delegate { b.FlatAppearance.BorderColor = Border; };
        }

        public static void DarkTitleBar(IntPtr hwnd)
        {
            if (!Dark) return;
            int on = 1;
            try
            {
                // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE (Win10 20H1+ / Win11), 19 on older Win10 builds
                if (NativeMethods.DwmSetWindowAttribute(hwnd, 20, ref on, 4) != 0)
                    NativeMethods.DwmSetWindowAttribute(hwnd, 19, ref on, 4);
            }
            catch { }
        }
    }

    // ---------- finding browsers ----------

    static class BrowserFinder
    {
        // Some browsers register a launcher whose process has a different name.
        static readonly Dictionary<string, string[]> Aliases = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "launcher", new[] { "opera" } },   // Opera / Opera GX
        };

        public static List<Browser> GetInstalled()
        {
            var result = new List<Browser>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string self = Application.ExecutablePath;

            var roots = new List<RegistryKey>();
            try { roots.Add(RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default)); } catch { }
            try { roots.Add(RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)); } catch { }
            try { roots.Add(RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32)); } catch { }

            foreach (RegistryKey root in roots)
            {
                using (RegistryKey smi = root.OpenSubKey(@"SOFTWARE\Clients\StartMenuInternet"))
                {
                    if (smi == null) continue;
                    foreach (string sub in smi.GetSubKeyNames())
                    {
                        if (string.Equals(sub, Program.AppName, StringComparison.OrdinalIgnoreCase)) continue;
                        using (RegistryKey bk = smi.OpenSubKey(sub))
                        {
                            if (bk == null) continue;
                            string name = bk.GetValue("") as string;
                            if (string.IsNullOrWhiteSpace(name)) name = sub;

                            string cmd = null;
                            using (RegistryKey ck = bk.OpenSubKey(@"shell\open\command"))
                                if (ck != null) cmd = ck.GetValue("") as string;

                            string exe = ExeFromCommand(cmd);
                            if (exe == null || !File.Exists(exe)) continue;
                            if (string.Equals(exe, self, StringComparison.OrdinalIgnoreCase)) continue;
                            if (!seen.Add(exe)) continue;

                            var br = new Browser { Name = name, ExePath = exe };
                            FillRunning(br);
                            result.Add(br);
                        }
                    }
                }
                root.Dispose();
            }

            // open browsers first, then alphabetical
            return result.OrderByDescending(b => b.Running).ThenBy(b => b.Name).ToList();
        }

        static string ExeFromCommand(string cmd)
        {
            if (string.IsNullOrWhiteSpace(cmd)) return null;
            cmd = Environment.ExpandEnvironmentVariables(cmd.Trim());
            if (cmd.StartsWith("\""))
            {
                int end = cmd.IndexOf('"', 1);
                return end > 1 ? cmd.Substring(1, end - 1) : null;
            }
            int idx = cmd.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            return idx > 0 ? cmd.Substring(0, idx + 4) : cmd;
        }

        // "Running" means the browser has at least one visible window,
        // so background helpers (Edge startup boost etc.) don't count.
        static void FillRunning(Browser b)
        {
            var names = new List<string> { Path.GetFileNameWithoutExtension(b.ExePath) };
            string[] extra;
            if (Aliases.TryGetValue(names[0], out extra)) names.AddRange(extra);

            // Several browsers share a process name (Chrome and Chromium are both
            // chrome.exe), so a process only counts if its exe lives in this
            // browser's own install folder.
            string dir = Path.GetDirectoryName(b.ExePath).TrimEnd('\\') + "\\";

            foreach (string n in names)
            {
                Process[] procs = Process.GetProcessesByName(n);
                // pick the most recently started matching process that owns a visible window
                Process best = null;
                string bestPath = null;
                foreach (Process p in procs)
                {
                    try
                    {
                        if (p.MainWindowHandle == IntPtr.Zero) continue;
                        string path = ProcessPath(p);
                        if (path == null || !path.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) continue;
                        if (best == null || p.StartTime > best.StartTime)
                        {
                            best = p;
                            bestPath = path;
                        }
                    }
                    catch { }
                }

                if (best != null)
                {
                    b.Running = true;
                    b.RunExe = bestPath;
                    b.RunPid = best.Id;
                }
                foreach (Process p in procs) p.Dispose();
                if (b.Running) return;
            }
        }

        static string ProcessPath(Process p)
        {
            IntPtr h = NativeMethods.OpenProcess(0x1000 /* QUERY_LIMITED_INFORMATION */, false, p.Id);
            if (h == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(1024);
                int size = sb.Capacity;
                return NativeMethods.QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString() : null;
            }
            finally { NativeMethods.CloseHandle(h); }
        }

        public static string CommandLine(int pid)
        {
            try
            {
                using (var s = new ManagementObjectSearcher(
                    "SELECT CommandLine FROM Win32_Process WHERE ProcessId = " + pid))
                using (ManagementObjectCollection res = s.Get())
                    foreach (ManagementObject o in res)
                        return o["CommandLine"] as string;
            }
            catch { }
            return null;
        }

        // Keep only the arguments that decide WHICH browser instance/profile is used.
        static readonly Regex ProfileArg = new Regex(
            "(--user-data-dir=(\"[^\"]*\"|\\S+))|(--profile-directory=(\"[^\"]*\"|\\S+))" +
            "|((?<=\\s)-profile\\s+(\"[^\"]*\"|\\S+))|((?<=\\s)-P\\s+(\"[^\"]*\"|\\S+))",
            RegexOptions.IgnoreCase);

        public static string ProfileArgs(string cmd)
        {
            if (string.IsNullOrEmpty(cmd)) return "";
            var parts = new List<string>();
            foreach (Match m in ProfileArg.Matches(cmd)) parts.Add(m.Value);
            return string.Join(" ", parts);
        }
    }

    static class Launcher
    {
        public static void Open(Browser b, string url)
        {
            try
            {
                string exe = b.Running && b.RunExe != null ? b.RunExe : b.ExePath;
                string profile = b.Running ? BrowserFinder.ProfileArgs(BrowserFinder.CommandLine(b.RunPid)) : "";
                string args = profile + " \"" + url.Replace("\"", "%22") + "\"";
                var psi = new ProcessStartInfo(exe, args.Trim());
                psi.WorkingDirectory = Path.GetDirectoryName(exe);
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not open " + b.Name + ":\n" + ex.Message, Program.AppName,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    // ---------- picker window ----------

    class PickerForm : Form
    {
        readonly string url;
        readonly List<Browser> all;
        readonly FlowLayoutPanel list;
        readonly LinkLabel showAll;
        List<Browser> current;

        public PickerForm(string url, List<Browser> shown, List<Browser> all, bool onlyRunning)
        {
            this.url = url;
            this.all = all;

            Text = "Open link with...";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            KeyPreview = true;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Font = new Font("Segoe UI", 10f);
            Padding = new Padding(10);
            BackColor = Theme.Back;
            ForeColor = Theme.Text;

            var root = new FlowLayoutPanel();
            root.FlowDirection = FlowDirection.TopDown;
            root.WrapContents = false;
            root.AutoSize = true;
            root.AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var urlLabel = new Label();
            // for a local file show just its name; for a web link show the URL
            string label = url;
            try { if (File.Exists(url)) label = Path.GetFileName(url); } catch { }
            urlLabel.Text = Shorten(label, 60);
            urlLabel.AutoSize = true;
            urlLabel.ForeColor = Theme.Dim;
            urlLabel.Margin = new Padding(3, 0, 3, 8);
            root.Controls.Add(urlLabel);

            list = new FlowLayoutPanel();
            list.FlowDirection = FlowDirection.TopDown;
            list.WrapContents = false;
            list.AutoSize = true;
            list.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            // dark scrollbar (only shown when the list is taller than the screen)
            list.HandleCreated += delegate
            {
                if (Theme.Dark)
                    try { NativeMethods.SetWindowTheme(list.Handle, "DarkMode_Explorer", null); } catch { }
            };
            root.Controls.Add(list);

            var bottom = new FlowLayoutPanel();
            bottom.FlowDirection = FlowDirection.LeftToRight;
            bottom.AutoSize = true;
            bottom.Margin = new Padding(0, 8, 0, 0);

            var copy = new Button();
            copy.Text = "Copy link";
            copy.AutoSize = true;
            Theme.StyleButton(copy);
            copy.Click += delegate { try { Clipboard.SetText(this.url); } catch { } Close(); };
            bottom.Controls.Add(copy);

            var cancel = new Button();
            cancel.Text = "Cancel";
            cancel.AutoSize = true;
            Theme.StyleButton(cancel);
            cancel.Click += delegate { Close(); };
            bottom.Controls.Add(cancel);

            showAll = new LinkLabel();
            showAll.Text = "Show all browsers";
            showAll.AutoSize = true;
            showAll.Margin = new Padding(12, 8, 3, 3);
            showAll.LinkColor = Theme.Accent;
            showAll.ActiveLinkColor = Theme.Accent;
            showAll.VisitedLinkColor = Theme.Accent;
            showAll.Visible = onlyRunning && all.Count > shown.Count;
            showAll.LinkClicked += delegate { showAll.Visible = false; Fill(this.all); };
            bottom.Controls.Add(showAll);

            root.Controls.Add(bottom);
            Controls.Add(root);

            Fill(shown);

            KeyDown += OnKey;
            Load += delegate { PlaceNearCursor(); };
            // whenever the window grows (e.g. "Show all browsers"), pull it back inside the screen
            SizeChanged += delegate { if (IsHandleCreated) ClampToScreen(); };
            Shown += delegate { Activate(); if (list.Controls.Count > 0) list.Controls[0].Focus(); };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.DarkTitleBar(Handle);
        }

        void Fill(List<Browser> items)
        {
            current = items;
            list.SuspendLayout();
            list.Controls.Clear();
            for (int i = 0; i < items.Count; i++)
            {
                Browser b = items[i];
                var btn = new Button();
                btn.Text = (i < 9 ? (i + 1) + ".   " : "     ") + b.Name + (b.Running ? "   (open)" : "");
                btn.Width = 380;
                btn.Height = 42;
                btn.TextAlign = ContentAlignment.MiddleLeft;
                btn.ImageAlign = ContentAlignment.MiddleLeft;
                btn.TextImageRelation = TextImageRelation.ImageBeforeText;
                btn.Padding = new Padding(6, 0, 0, 0);
                btn.Margin = new Padding(3, 2, 3, 2);
                Theme.StyleButton(btn);
                try
                {
                    using (Icon ic = Icon.ExtractAssociatedIcon(b.ExePath))
                        btn.Image = new Bitmap(ic.ToBitmap(), new Size(24, 24));
                }
                catch { }
                btn.Click += delegate { Choose(b); };
                list.Controls.Add(btn);
            }
            // Size the list: grow to fit, or scroll vertically only if it won't fit on screen.
            const int rowH = 42 + 4;            // button height + top/bottom margin
            const int rowW = 380 + 6;           // button width + left/right margin
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int maxH = Math.Max(200, wa.Height - 180);
            if (items.Count * rowH > maxH)
            {
                list.AutoSize = false;
                list.AutoScroll = false;
                list.HorizontalScroll.Maximum = 0;
                list.HorizontalScroll.Enabled = false;
                list.HorizontalScroll.Visible = false;
                list.AutoScroll = true;
                list.Size = new Size(rowW + SystemInformation.VerticalScrollBarWidth + 4, maxH);
            }
            else
            {
                list.AutoScroll = false;
                list.AutoSize = true;
            }

            list.ResumeLayout();
            if (list.Controls.Count > 0) list.Controls[0].Focus();
        }

        void Choose(Browser b)
        {
            Hide();
            Launcher.Open(b, url);
            Close();
        }

        void OnKey(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Close(); return; }

            int n = -1;
            if (e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D9) n = e.KeyCode - Keys.D1;
            else if (e.KeyCode >= Keys.NumPad1 && e.KeyCode <= Keys.NumPad9) n = e.KeyCode - Keys.NumPad1;

            if (n >= 0 && n < current.Count)
            {
                e.Handled = true;
                Choose(current[n]);
            }
        }

        void PlaceNearCursor()
        {
            Point p = Cursor.Position;
            Rectangle wa = Screen.FromPoint(p).WorkingArea;
            int x = Math.Max(wa.Left, Math.Min(p.X - Width / 2, wa.Right - Width));
            int y = Math.Max(wa.Top, Math.Min(p.Y - 30, wa.Bottom - Height));
            Location = new Point(x, y);
        }

        void ClampToScreen()
        {
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            int x = Math.Max(wa.Left, Math.Min(Left, wa.Right - Width));
            int y = Math.Max(wa.Top, Math.Min(Top, wa.Bottom - Height));
            if (x != Left || y != Top) Location = new Point(x, y);
        }

        static string Shorten(string s, int max)
        {
            return s.Length <= max ? s : s.Substring(0, max - 3) + "...";
        }
    }
}
