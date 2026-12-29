using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Codex Quota Badges")]
[assembly: AssemblyDescription("Five-hour and weekly Codex quota indicators for Windows")]
#if STACKED_EDITION
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]
#else
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]
#endif

internal static class Edition
{
#if STACKED_EDITION
    internal static readonly bool Stacked = true;
#else
    internal static readonly bool Stacked = false;
#endif
    internal static readonly string Version = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
}

internal sealed class CodexQuotaReader : IDisposable
{
    private readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 4000000 };
    private Process server;
    private int nextId;
    private volatile bool disposed;

    private static string Executable()
    {
        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpenAI", "Codex", "bin");
        if (Directory.Exists(root))
        {
            var latest = Directory.GetDirectories(root).Select(p => Path.Combine(p, "codex.exe"))
                .Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (latest != null) return latest;
        }
        foreach (string folder in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
        {
            if (String.IsNullOrWhiteSpace(folder)) continue;
            string file = Path.Combine(folder.Trim('"'), "codex.exe");
            if (File.Exists(file)) return file;
        }
        throw new FileNotFoundException("Codex is not installed.");
    }

    private void Send(object message)
    {
        server.StandardInput.WriteLine(json.Serialize(message));
        server.StandardInput.Flush();
    }

    private async Task<Dictionary<string, object>> Response(int id)
    {
        var timeout = Task.Delay(14000);
        while (!disposed)
        {
            var read = server.StandardOutput.ReadLineAsync();
            if (await Task.WhenAny(read, timeout).ConfigureAwait(false) != read)
                throw new TimeoutException();
            string line = await read.ConfigureAwait(false);
            if (line == null) throw new EndOfStreamException();
            var message = json.DeserializeObject(line) as Dictionary<string, object>;
            object identifier, value;
            if (message != null && message.TryGetValue("id", out identifier) && Object.Equals(identifier, id))
            {
                if (message.ContainsKey("error")) throw new IOException("Codex app-server request failed.");
                return message.TryGetValue("result", out value) ? value as Dictionary<string, object> : null;
            }
        }
        throw new OperationCanceledException();
    }

    private static void UseLocalProxy(ProcessStartInfo info)
    {
        using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings"))
        {
            if (key == null || Convert.ToInt32(key.GetValue("ProxyEnable", 0)) != 1) return;
            string value = Convert.ToString(key.GetValue("ProxyServer", ""));
            if (!Regex.IsMatch(value, @"^127\.0\.0\.1:\d{1,5}$")) return;
            info.EnvironmentVariables["HTTPS_PROXY"] = "http://" + value;
            info.EnvironmentVariables["HTTP_PROXY"] = "http://" + value;
        }
    }

    private async Task EnsureServer()
    {
        if (disposed) throw new ObjectDisposedException("CodexQuotaReader");
        if (server != null && !server.HasExited) return;
        StopServer();
        var info = new ProcessStartInfo(Executable(), "app-server --listen stdio://") {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        UseLocalProxy(info);
        server = Process.Start(info);
        server.ErrorDataReceived += delegate { };
        server.BeginErrorReadLine();
        var id = ++nextId;
        Send(new { id = id, method = "initialize", @params = new { clientInfo =
            new { name = "codex_quota_tile", title = "Codex Quota Tile", version = Edition.Version } } });
        if (await Response(id).ConfigureAwait(false) == null) throw new IOException("Codex initialization failed.");
        Send(new { method = "initialized" });
    }

    private static int? Window(Dictionary<string, object> limits, string entry, int duration)
    {
        object value, used, minutes;
        if (!limits.TryGetValue(entry, out value)) return null;
        var window = value as Dictionary<string, object>;
        if (window == null || !window.TryGetValue("windowDurationMins", out minutes) || Convert.ToInt32(minutes) != duration ||
            !window.TryGetValue("usedPercent", out used) || used == null) return null;
        return Math.Max(0, Math.Min(100, (int)Math.Round(100 - Convert.ToDouble(used))));
    }

    public async Task<int?[]> Read()
    {
        try
        {
            await EnsureServer().ConfigureAwait(false);
            var id = ++nextId;
            Send(new { id = id, method = "account/rateLimits/read" });
            var result = await Response(id).ConfigureAwait(false);
            object value;
            if (result == null || !result.TryGetValue("rateLimits", out value)) return null;
            var limits = value as Dictionary<string, object>;
            if (limits == null) return null;
            return new[] { Window(limits, "primary", 300) ?? Window(limits, "secondary", 300),
                Window(limits, "secondary", 10080) ?? Window(limits, "primary", 10080) };
        }
        catch (Exception ex)
        {
            if (!(ex is IOException || ex is TimeoutException || ex is InvalidOperationException ||
                ex is System.ComponentModel.Win32Exception || ex is ArgumentException || ex is OperationCanceledException)) throw;
            StopServer();
            return null;
        }
    }

    private void StopServer()
    {
        var p = server;
        server = null;
        if (p == null) return;
        try { p.StandardInput.Close(); if (!p.WaitForExit(300)) p.Kill(); }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
        catch (IOException) { }
        finally { p.Dispose(); }
    }
    public void Dispose() { disposed = true; StopServer(); }
}

internal sealed class StackedTaskbarBand : NativeWindow, IDisposable
{
    private readonly Action refresh;
    private readonly Action showMenu;
    private readonly Bitmap appIcon;
    private IntPtr parent;
    private Rectangle bounds;
    private string[] labels = { "5h  --", "7d  --" };
    private readonly bool lightTaskbar = Object.Equals(Registry.GetValue(
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
        "SystemUsesLightTheme", 0), 1);
    private bool stale;
    private bool attached;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct BandInfo
    {
        public uint Size, Mask, Style, Fore, Back;
        public IntPtr Text;
        public uint TextSize;
        public int Image;
        public IntPtr Child;
        public uint MinX, MinY, Width;
        public IntPtr Bitmap;
        public uint Id, ChildY, MaxY, IntegralY, IdealX;
        public IntPtr Parameter;
        public uint Header;
        public NativeRect Chevron;
        public uint ChevronState;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Blend { public byte Operation, Flags, Opacity, AlphaFormat; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }

    private delegate bool ChildCallback(IntPtr window, IntPtr state);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder name, int capacity);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr window, ChildCallback callback, IntPtr state);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out NativeRect rectangle);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UpdateLayeredWindow(
        IntPtr window, IntPtr screen, IntPtr position, ref NativePoint size, IntPtr source,
        ref NativePoint sourcePoint, int key, ref Blend blend, int flags);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32.dll")] private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wp, IntPtr lp, uint flags, uint timeout, out IntPtr result);
    [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(uint access, bool inherit, uint process);
    [DllImport("kernel32.dll")] private static extern IntPtr VirtualAllocEx(IntPtr process, IntPtr address, UIntPtr length, uint type, uint protect);
    [DllImport("kernel32.dll")] private static extern bool VirtualFreeEx(IntPtr process, IntPtr address, UIntPtr length, uint type);
    [DllImport("kernel32.dll")] private static extern bool WriteProcessMemory(IntPtr process, IntPtr address, byte[] value, UIntPtr length, out UIntPtr transferred);
    [DllImport("kernel32.dll")] private static extern bool ReadProcessMemory(IntPtr process, IntPtr address, byte[] value, UIntPtr length, out UIntPtr transferred);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
    private const int QuotaBandId = 0x43554244;

    public StackedTaskbarBand(Action refresh, Action showMenu)
    {
        this.refresh = refresh;
        this.showMenu = showMenu;
        appIcon = LoadInstalledChatGptIcon(lightTaskbar);
    }

    public bool Active { get { return attached && Handle != IntPtr.Zero && IsWindowVisible(Handle); } }

    private static Bitmap LoadInstalledChatGptIcon(bool lightBackground)
    {
        const string repository = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";
        using (var packages = Registry.CurrentUser.OpenSubKey(repository))
        {
            if (packages == null) return null;
            foreach (var name in packages.GetSubKeyNames().Where(name =>
                name.StartsWith("OpenAI.Codex_", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("OpenAI.CodexBeta_", StringComparison.OrdinalIgnoreCase)).OrderByDescending(name => name))
            {
                string root;
                using (var package = packages.OpenSubKey(name))
                    root = package == null ? "" : Convert.ToString(package.GetValue("PackageRootFolder"));
                if (String.IsNullOrEmpty(root)) continue;
                string asset = "Square44x44Logo.targetsize-24_altform-" +
                    (lightBackground ? "lightunplated.png" : "unplated.png");
                var path = Path.Combine(root, "assets", asset);
                if (!File.Exists(path)) continue;
                try
                {
                    using (var image = Image.FromFile(path)) return new Bitmap(image);
                }
                catch (IOException) { }
                catch (ArgumentException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
        return null;
    }

    private static string Name(IntPtr window, bool className)
    {
        var text = new StringBuilder(128);
        if (className) GetClassName(window, text, text.Capacity);
        else GetWindowText(window, text, text.Capacity);
        return text.ToString();
    }

    public void Reposition()
    {
        var root = FindWindow("Shell_TrayWnd", null);
        IntPtr rebar = IntPtr.Zero, tray = IntPtr.Zero;
        if (root != IntPtr.Zero)
            EnumChildWindows(root, delegate(IntPtr child, IntPtr state)
            {
                if (!IsWindowVisible(child)) return true;
                var name = Name(child, true);
                if (name == "ReBarWindow32") rebar = child;
                if (name == "TrayNotifyWnd") tray = child;
                return rebar == IntPtr.Zero || tray == IntPtr.Zero;
            }, IntPtr.Zero);

        NativeRect host, notifications;
        if (rebar == IntPtr.Zero || tray == IntPtr.Zero ||
            !GetWindowRect(root, out host) ||
            !GetWindowRect(tray, out notifications) || host.Right - host.Left < 200 ||
            host.Bottom - host.Top < 34)
        {
            Detach();
            return;
        }

        int height = host.Bottom - host.Top;
        int width = (int)(112 * height / 50f);
        if (Handle != IntPtr.Zero && IsWindow(Handle) && parent == rebar) return;
        Detach();
        parent = rebar;
        bounds = new Rectangle(0, 0, width, height - 4);
        CreateHandle(new CreateParams {
            Caption = "Codex Quota Stacked", Parent = parent, Style = 0x40000000, ExStyle = 0x80000,
            Width = bounds.Width, Height = bounds.Height
        });
        if (AttachBand(width, height - 4))
        {
            attached = true;
            if (RenderLayer()) ShowWindow(Handle, 8);
            else Detach();
        }
        else Detach();
    }

    private static void RemoveOwnedBands(IntPtr rebar)
    {
        IntPtr result;
        if (SendMessageTimeout(rebar, 0x040c, IntPtr.Zero, IntPtr.Zero, 2, 750, out result) == IntPtr.Zero) return;
        int count = result.ToInt32();
        if (count < 1 || count > 32) return;
        uint pid;
        GetWindowThreadProcessId(rebar, out pid);
        var process = OpenProcess(0x38, false, pid);
        if (process == IntPtr.Zero) return;
        IntPtr remote = IntPtr.Zero;
        try
        {
            int size = Marshal.SizeOf(typeof(BandInfo));
            int idOffset = Marshal.OffsetOf(typeof(BandInfo), "Id").ToInt32();
            var length = new UIntPtr((uint)size);
            var request = new byte[size];
            Array.Copy(BitConverter.GetBytes(size), request, 4);
            Array.Copy(BitConverter.GetBytes(0x100), 0, request, 4, 4);
            var reply = new byte[size];
            remote = VirtualAllocEx(process, IntPtr.Zero, length, 0x3000, 4);
            if (remote == IntPtr.Zero) return;
            for (int index = count - 1; index >= 0; index--)
            {
                UIntPtr transferred;
                if (!WriteProcessMemory(process, remote, request, length, out transferred) || transferred != length) return;
                if (SendMessageTimeout(rebar, 0x041c, new IntPtr(index), remote, 2, 750, out result) == IntPtr.Zero ||
                    result == IntPtr.Zero) continue;
                if (!ReadProcessMemory(process, remote, reply, length, out transferred) || transferred != length) return;
                if (BitConverter.ToInt32(reply, idOffset) == QuotaBandId)
                    SendMessageTimeout(rebar, 0x0402, new IntPtr(index), IntPtr.Zero, 2, 750, out result);
            }
        }
        finally
        {
            if (remote != IntPtr.Zero) VirtualFreeEx(process, remote, UIntPtr.Zero, 0x8000);
            CloseHandle(process);
        }
    }

    private bool AttachBand(int width, int height)
    {
        uint pid;
        GetWindowThreadProcessId(parent, out pid);
        var process = OpenProcess(0x28, false, pid);
        if (process == IntPtr.Zero) return false;
        var info = new BandInfo {
            Size = (uint)Marshal.SizeOf(typeof(BandInfo)), Mask = 0xb71, Style = 0x502,
            Child = Handle, MinX = (uint)width, MinY = (uint)height, Width = (uint)width,
            Id = QuotaBandId, IdealX = (uint)width
        };
        var length = new UIntPtr(info.Size);
        IntPtr remote = IntPtr.Zero;
        try
        {
            RemoveOwnedBands(parent);
            remote = VirtualAllocEx(process, IntPtr.Zero, length, 0x3000, 4);
            if (remote == IntPtr.Zero) return false;
            var bytes = new byte[info.Size];
            var local = Marshal.AllocHGlobal((int)info.Size);
            try
            {
                Marshal.StructureToPtr(info, local, false);
                Marshal.Copy(local, bytes, 0, bytes.Length);
            }
            finally { Marshal.FreeHGlobal(local); }
            UIntPtr written;
            if (!WriteProcessMemory(process, remote, bytes, length, out written) || written != length) return false;
            IntPtr result;
            return SendMessageTimeout(parent, 0x040a, new IntPtr(-1), remote, 2, 1000, out result) != IntPtr.Zero &&
                result != IntPtr.Zero;
        }
        finally
        {
            if (remote != IntPtr.Zero) VirtualFreeEx(process, remote, UIntPtr.Zero, 0x8000);
            CloseHandle(process);
        }
    }

    public void Update(int?[] quota, bool outdated)
    {
        labels = new[] { "5h " + (quota[0].HasValue ? quota[0] + "%" : "--"),
            "7d " + (quota[1].HasValue ? quota[1] + "%" : "--") };
        stale = outdated;
        if (attached) RenderLayer();
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x0202) refresh();
        if (message.Msg == 0x0205) showMenu();
        if (message.Msg == 0x0005 && message.LParam != IntPtr.Zero)
        {
            long size = message.LParam.ToInt64();
            bounds = new Rectangle(0, 0, (int)(size & 0xffff), (int)((size >> 16) & 0xffff));
        }
        base.WndProc(ref message);
    }

    // The preview uses the same text rendering as the taskbar, with fixed demo values.
    internal static Bitmap Preview()
    {
        return Paint(new Rectangle(0, 0, 88, 46), new[] { "5h 72%", "7d 41%" }, null, false, false);
    }

    private static Bitmap Paint(Rectangle bounds, string[] labels, Bitmap appIcon, bool lightTaskbar, bool stale)
    {
        int fontPixels = Math.Max(12, (int)Math.Round(bounds.Height * 0.37));
        var surface = new Bitmap(bounds.Width, bounds.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        try
        {
            using (var graphics = Graphics.FromImage(surface))
            using (var text = new SolidBrush(lightTaskbar ? (stale ? Color.DimGray : Color.FromArgb(22, 24, 28)) : (stale ? Color.LightGray : Color.White)))
            using (var valueFont = new Font("Segoe UI", fontPixels, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var format = new StringFormat(StringFormat.GenericTypographic) { LineAlignment = StringAlignment.Center })
            {
                graphics.Clear(Color.Transparent);
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                format.FormatFlags |= StringFormatFlags.NoWrap;
                int textX = 6;
                int rowHeight = bounds.Height / 2;
                if (appIcon != null)
                {
                    int iconSize = (int)Math.Round(bounds.Height * 0.52);
                    int iconX = 6, iconY = (bounds.Height - iconSize) / 2;
                    if (appIcon.Width == iconSize && appIcon.Height == iconSize)
                        graphics.DrawImageUnscaled(appIcon, iconX, iconY);
                    else
                    {
                        graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        graphics.DrawImage(appIcon, new Rectangle(iconX, iconY, iconSize, iconSize));
                    }
                    textX = iconX + iconSize + 8;
                }
                for (int i = 0; i < labels.Length; i++)
                    graphics.DrawString(labels[i], valueFont, text,
                        new RectangleF(textX, rowHeight * i, bounds.Width - textX - 2, rowHeight), format);
            }
            return surface;
        }
        catch
        {
            surface.Dispose();
            throw;
        }
    }

    private bool RenderLayer()
    {
        if (bounds.Width < 16 || bounds.Height < 16) return false;
        using (var surface = Paint(bounds, labels, appIcon, lightTaskbar, stale))
        {
            IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) return false;
            IntPtr bitmap = IntPtr.Zero, previous = IntPtr.Zero;
            try
            {
                bitmap = surface.GetHbitmap(Color.FromArgb(0));
                previous = SelectObject(dc, bitmap);
                var size = new NativePoint { X = bounds.Width, Y = bounds.Height };
                var origin = new NativePoint();
                var blend = new Blend { Opacity = 255, AlphaFormat = 1 };
                return UpdateLayeredWindow(Handle, IntPtr.Zero, IntPtr.Zero, ref size, dc, ref origin, 0, ref blend, 2);
            }
            finally
            {
                if (previous != IntPtr.Zero) SelectObject(dc, previous);
                if (bitmap != IntPtr.Zero) DeleteObject(bitmap);
                DeleteDC(dc);
            }
        }
    }

    private void Detach()
    {
        attached = false;
        if (parent != IntPtr.Zero && IsWindow(parent))
            RemoveOwnedBands(parent);
        if (Handle != IntPtr.Zero) DestroyHandle();
        parent = IntPtr.Zero;
    }

    public void Dispose()
    {
        Detach();
        if (appIcon != null) appIcon.Dispose();
    }
}

internal sealed class QuotaTray : NativeWindow, IDisposable
{
    private const uint Add = 0, Modify = 1, Delete = 2, SetVersion = 4;
    private const uint MessageFlag = 1, IconFlag = 2, TipFlag = 4, GuidFlag = 32;
    private const uint CallbackMessage = 0x8152;
    private const uint RefreshMessage = 0x8153, ExitMessage = 0x8154;
    private const string WindowCaption = "Codex quota badges";
    private readonly Guid[] ids = { new Guid("2592f680-a0a1-4375-af08-62f8c90e63dd"), new Guid("a0c73678-d35f-43c6-a48b-99494a98e8c4") };
    private readonly string[] periods = { "5h", "7d" };
    private readonly CodexQuotaReader client = new CodexQuotaReader();
    private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 60000 };
    private readonly uint taskbarCreated;
    private readonly ContextMenuStrip menu = new ContextMenuStrip();
    private readonly StackedTaskbarBand stacked;
    private readonly System.Windows.Forms.Timer placementTimer;
    private int?[] last = { null, null };
    private bool busy, closed, stale;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct IconData
    {
        public int Size;
        public IntPtr Window;
        public uint Id, Flags, Callback;
        public IntPtr Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public uint State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public uint Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string InfoTitle;
        public uint InfoFlags;
        public Guid Guid;
        public IntPtr BalloonIcon;
    }
    [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW")] private static extern bool Notify(uint code, ref IconData data);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessage(string name);

    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string className, string title);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    public QuotaTray()
    {
        CreateHandle(new CreateParams { Caption = WindowCaption });
        taskbarCreated = RegisterWindowMessage("TaskbarCreated");
        menu.Items.Add("Refresh quota", null, Refresh);
        menu.Items.Add("Exit", null, delegate { Application.ExitThread(); });
        if (!Edition.Stacked) Publish(true);
        timer.Tick += Refresh;
        timer.Start();
        if (Edition.Stacked)
        {
            stacked = new StackedTaskbarBand(delegate { Refresh(this, EventArgs.Empty); }, ShowMenu);
            placementTimer = new System.Windows.Forms.Timer { Interval = 750 };
            int attempts = 0;
            bool shown = false;
            placementTimer.Tick += delegate
            {
                stacked.Reposition();
                shown = shown || stacked.Active;
                if (shown || ++attempts < 12) return;
                placementTimer.Stop();
                MessageBox.Show("Could not attach to the Windows 10 taskbar. If Explorer is running, close any older copy and try launching normally.",
                    "Codex Quota Badges", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Application.ExitThread();
            };
            placementTimer.Start();
        }
        Application.Idle += FirstRefresh;
    }

    private void ShowMenu()
    {
        SetForegroundWindow(Handle);
        menu.Show(Cursor.Position);
    }

    private static bool CanAttachToTaskbar()
    {
        int build;
        var value = Convert.ToString(Registry.GetValue(
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", ""));
        return Environment.Is64BitProcess && Int32.TryParse(value, out build) && build >= 10240 && build < 22000;
    }

    private void FirstRefresh(object sender, EventArgs e)
    {
        Application.Idle -= FirstRefresh;
        Refresh(sender, e);
    }

    private async void Refresh(object sender, EventArgs e)
    {
        if (busy || closed) return;
        busy = true;
        try
        {
            var result = await client.Read();
            if (closed) return;
            stale = result == null;
            if (result != null) last = result;
            if (stacked == null) Publish(false);
            else stacked.Update(last, stale);
        }
        finally { busy = false; }
    }

    private static readonly string[] Digits = {
        "6|9|9|9|9|9|6", "2|6|2|2|2|2|7", "6|9|1|2|4|8|F",
        "E|1|1|6|1|1|E", "2|6|A|A|F|2|2", "F|8|8|E|1|1|E",
        "6|8|8|E|9|9|6", "F|1|2|2|4|4|4", "6|9|9|6|9|9|6",
        "6|9|9|7|1|1|6"
    };

    private static void PaintGlyph(Graphics graphics, Brush brush, string rows, int x, int y, int width)
    {
        foreach (var row in rows.Split('|'))
        {
            int bits = Convert.ToInt32(row, 16);
            for (int column = 0; column < width; column++)
                if ((bits & (1 << (width - 1 - column))) != 0)
                    graphics.FillRectangle(brush, x + column, y, 1, 1);
            y++;
        }
    }

    private static Bitmap Render(int? percent, bool outdated, bool weekly)
    {
        var bitmap = new Bitmap(16, 16);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var band = new SolidBrush(weekly ? Color.FromArgb(255, 210, 100) : Color.FromArgb(111, 228, 255)))
        using (var label = new SolidBrush(Color.FromArgb(11, 19, 28)))
        using (var value = new SolidBrush(outdated ? Color.FromArgb(170, 184, 198) : Color.White))
        {
            graphics.Clear(Color.FromArgb(17, 25, 36));
            graphics.FillRectangle(band, 0, 0, 16, 7);
            PaintGlyph(graphics, label, weekly ? "7|1|2|2|2" : "7|4|6|1|6", 4, 1, 3);
            PaintGlyph(graphics, label, weekly ? "1|1|3|5|3" : "4|4|6|5|5", 9, 1, 3);
            string digits = percent.HasValue ? percent.Value.ToString() : "--";
            int x = (16 - (digits.Length * 5 - 1)) / 2;
            foreach (char digit in digits)
            {
                PaintGlyph(graphics, value, digit == '-' ? "0|0|0|F|0|0|0" : Digits[digit - '0'], x, 8, 4);
                x += 5;
            }
        }
        return bitmap;
    }

    private static IntPtr Draw(int? percent, bool outdated, bool weekly)
    {
        using (var bitmap = Render(percent, outdated, weekly))
        {
            int size = Math.Max(16, GetSystemMetrics(49)); // SM_CXSMICON
            if (size == 16) return bitmap.GetHicon();
            using (var scaled = new Bitmap(size, size))
            {
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        scaled.SetPixel(x, y, bitmap.GetPixel((2 * x + 1) * 8 / size, (2 * y + 1) * 8 / size));
                return scaled.GetHicon();
            }
        }
    }

    private IconData Data(int slot)
    {
        return new IconData {
            Size = Marshal.SizeOf(typeof(IconData)), Window = Handle, Id = (uint)(slot+1),
            Flags = GuidFlag, Guid = ids[slot], Info = "", InfoTitle = "", Tip = ""
        };
    }

    private void Publish(bool register)
    {
        for (var i = 0; i < ids.Length; i++)
        {
            var data = Data(i);
            data.Flags |= IconFlag | MessageFlag | TipFlag | 128; // NIF_SHOWTIP with NOTIFYICON_VERSION_4
            data.Callback = CallbackMessage;
            data.Tip = "Codex " + periods[i] + " | " + (last[i].HasValue ? last[i].Value + "% remaining" : "Quota unavailable") + (stale && last[i].HasValue ? " (last known)" : "");
            data.Icon = Draw(last[i], stale, i == 1);
            try
            {
                if (register || !Notify(Modify, ref data))
                {
                    if (Notify(Add, ref data))
                    {
                        data.Version = 4;
                        Notify(SetVersion, ref data);
                    }
                }
            }
            finally { DestroyIcon(data.Icon); }
        }
    }

    protected override void WndProc(ref Message m)
    {
        if ((uint)m.Msg == RefreshMessage) Refresh(this, EventArgs.Empty);
        if ((uint)m.Msg == ExitMessage) Application.ExitThread();
        if (!Edition.Stacked && (uint)m.Msg == taskbarCreated) Publish(true);
        if ((uint)m.Msg == CallbackMessage)
        {
            var notification = m.LParam.ToInt64() & 0xffff;
            if (notification == 0x203 || notification == 0x400 || notification == 0x401) Refresh(this, EventArgs.Empty);
            if (notification == 0x7b) ShowMenu();
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        closed = true;
        timer.Dispose();
        if (placementTimer != null) placementTimer.Dispose();
        if (stacked != null) stacked.Dispose();
        menu.Dispose();
        client.Dispose();
        if (!Edition.Stacked)
            for (var i = 0; i < ids.Length; i++) { var data = Data(i); Notify(Delete, ref data); }
        DestroyHandle();
    }

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 1 && (args[0] == "--refresh-quota" || args[0] == "--exit"))
        {
            IntPtr tray = FindWindow(null, WindowCaption);
            uint message = args[0] == "--exit" ? ExitMessage : RefreshMessage;
            return tray != IntPtr.Zero && PostMessage(tray, message, IntPtr.Zero, IntPtr.Zero) ? 0 : 2;
        }
        if (args.Length == 2 && args[0] == "--preview")
        {
            if (Edition.Stacked)
            {
                using (var sample = StackedTaskbarBand.Preview())
                    sample.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                return 0;
            }
            using (var preview = new Bitmap(38, 16))
            using (var graphics = Graphics.FromImage(preview))
            using (var shortWindow = Render(72, false, false))
            using (var weeklyWindow = Render(41, false, true))
            {
                graphics.DrawImageUnscaled(shortWindow, 0, 0);
                graphics.DrawImageUnscaled(weeklyWindow, 22, 0);
                preview.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
            }
            return 0;
        }
        if (args.Length == 1 && args[0] == "--check")
        {
            using (var reader = new CodexQuotaReader())
            {
                var quota = reader.Read().GetAwaiter().GetResult();
                return quota != null && quota.Any(value => value.HasValue) ? 0 : 2;
            }
        }
        if (args.Length != 0) return 1;
        if (Edition.Stacked && !CanAttachToTaskbar())
        {
            MessageBox.Show("The stacked edition requires the Windows 10 x64 taskbar. Use v1.1.0 for Windows 11.",
                "Codex Quota Badges", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 2;
        }
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        bool unique;
        using (var guard = new Mutex(true, @"Local\CodexQuotaTwoBadges", out unique))
        {
            if (!unique) return 0;
            using (var tray = new QuotaTray()) Application.Run();
        }
        return 0;
    }


}
