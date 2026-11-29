using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Codex Quota Badges")]
[assembly: AssemblyDescription("Five-hour and weekly Codex quota indicators for Windows")]
[assembly: AssemblyVersion("1.0.0.0")]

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
            new { name = "codex_quota_tile", title = "Codex Quota Tile", version = "1.0.0" } } });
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

internal sealed class QuotaTray : NativeWindow, IDisposable
{
    private const uint Add = 0, Modify = 1, Delete = 2, SetVersion = 4;
    private const uint MessageFlag = 1, IconFlag = 2, TipFlag = 4, GuidFlag = 32;
    private const uint CallbackMessage = 0x8152;
    private readonly Guid[] ids = { new Guid("3d1347d1-df84-42d2-8550-e787d13f83e4"), new Guid("47348df0-a8f3-44e1-87b7-c2140eaa79bf") };
    private readonly string[] periods = { "5h", "7d" };
    private readonly CodexQuotaReader client = new CodexQuotaReader();
    private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 60000 };
    private readonly uint taskbarCreated;
    private readonly ContextMenuStrip menu = new ContextMenuStrip();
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

    public QuotaTray()
    {
        CreateHandle(new CreateParams { Caption = "Codex quota badges" });
        taskbarCreated = RegisterWindowMessage("TaskbarCreated");
        menu.Items.Add("Refresh quota", null, Refresh);
        menu.Items.Add("Exit", null, delegate { Application.ExitThread(); });
        Publish(true);
        timer.Tick += Refresh;
        timer.Start();
        Application.Idle += FirstRefresh;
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
            Publish(false);
        }
        finally { busy = false; }
    }

    private static IntPtr Draw(string period, int? percent, bool outdated, bool weekly)
    {
        using (var bitmap = new Bitmap(32, 32))
        using (var g = Graphics.FromImage(bitmap))
        using (var label = new Font("Segoe UI", 8, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var digits = new Font("Segoe UI", percent == 100 ? 16 : 20, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        using (var fill = new SolidBrush(Color.FromArgb(35, 42, 49)))
        using (var ink = new SolidBrush(outdated ? Color.FromArgb(174, 181, 187) : Color.FromArgb(245, 248, 251)))
        using (var accent = new SolidBrush(weekly ? Color.FromArgb(183, 206, 206) : Color.FromArgb(154, 187, 219)))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.FillRectangle(fill, 1, 1, 30, 30);
            g.DrawString(period, label, accent, new RectangleF(0, 1, 32, 10), format);
            g.DrawString(percent.HasValue ? percent.Value.ToString() : "--", digits, ink, new RectangleF(0, 9, 32, 22), format);
            return bitmap.GetHicon();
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
            data.Icon = Draw(periods[i], last[i], stale, i == 1);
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
        if ((uint)m.Msg == taskbarCreated) Publish(true);
        if ((uint)m.Msg == CallbackMessage)
        {
            var notification = m.LParam.ToInt64() & 0xffff;
            if (notification == 0x203) Refresh(this, EventArgs.Empty);
            if (notification == 0x7b)
            {
                SetForegroundWindow(Handle);
                menu.Show(Cursor.Position);
            }
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        closed = true;
        timer.Dispose();
        menu.Dispose();
        client.Dispose();
        for (var i = 0; i < ids.Length; i++) { var data = Data(i); Notify(Delete, ref data); }
        DestroyHandle();
    }

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--check")
        {
            using (var reader = new CodexQuotaReader())
            {
                var quota = reader.Read().GetAwaiter().GetResult();
                return quota != null && quota.Any(value => value.HasValue) ? 0 : 2;
            }
        }
        if (args.Length != 0) return 1;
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

