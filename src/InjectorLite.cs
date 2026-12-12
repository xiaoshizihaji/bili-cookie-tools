using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Runtime.InteropServices;

class CookieEntry
{
    public string Name;
    public string Value;
    public string Domain;
    public string Path;
}

class Program
{
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    static string edgePath;
    static string userDataDir;
    static int port = 9333;
    static JavaScriptSerializer json = new JavaScriptSerializer();

    static Form mainForm;
    static ComboBox cmbFiles;
    static Button btnLogin;
    static Button btnClose;
    static Button btnRefresh;
    static TextBox txtLog;
    static string lastDecryptError = null;
    static RadioButton rbNormal;
    static RadioButton rbIncognito;
    static bool useIncognito = false;

    [STAThread]
    static void Main(string[] args)
    {
        try { Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); } catch { }

        Color colPrimary = Color.FromArgb(251, 114, 153);
        Color colPrimaryHover = Color.FromArgb(232, 92, 138);
        Color colBg = Color.FromArgb(247, 248, 250);
        Color colPanel = Color.White;
        Color colText = Color.FromArgb(24, 25, 28);
        Color colSubtle = Color.FromArgb(148, 153, 160);
        Color colBorder = Color.FromArgb(227, 229, 231);

        mainForm = new Form();
        mainForm.Text = "B\u7ad9\u5feb\u6377\u767b\u5f55";
        mainForm.StartPosition = FormStartPosition.CenterScreen;
        mainForm.ClientSize = new Size(520, 470);
        mainForm.Font = new Font("Microsoft YaHei", 9F);
        mainForm.FormBorderStyle = FormBorderStyle.FixedSingle;
        mainForm.MaximizeBox = false;
        mainForm.BackColor = colBg;

        int x = 25;
        int w = 470;

        var lblTitle = new Label();
        lblTitle.Text = "B \u7ad9\u5feb\u6377\u767b\u5f55";
        lblTitle.Font = new Font("Microsoft YaHei", 20F, FontStyle.Bold);
        lblTitle.ForeColor = colPrimary;
        lblTitle.SetBounds(x, 24, w, 42);
        mainForm.Controls.Add(lblTitle);

        var lblSub = new Label();
        lblSub.Text = "\u72ec\u7acb Edge \u73af\u5883 \u00b7 \u8d26\u53f7\u9694\u79bb \u00b7 \u4e00\u952e\u767b\u5f55";
        lblSub.ForeColor = colSubtle;
        lblSub.SetBounds(x, 68, w, 20);
        mainForm.Controls.Add(lblSub);

        var line = new Panel();
        line.SetBounds(x, 96, w, 1);
        line.BackColor = colBorder;
        mainForm.Controls.Add(line);

        var lblAcc = new Label();
        lblAcc.Text = "\u9009\u62e9\u8d26\u53f7";
        lblAcc.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);
        lblAcc.ForeColor = colText;
        lblAcc.SetBounds(x, 112, 200, 20);
        mainForm.Controls.Add(lblAcc);

        cmbFiles = new ComboBox();
        cmbFiles.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbFiles.Font = new Font("Microsoft YaHei", 10F);
        cmbFiles.SetBounds(x, 134, 376, 30);
        mainForm.Controls.Add(cmbFiles);

        btnRefresh = new Button();
        btnRefresh.Text = "\u5237\u65b0";
        btnRefresh.SetBounds(x + 386, 133, 84, 32);
        btnRefresh.FlatStyle = FlatStyle.Flat;
        btnRefresh.FlatAppearance.BorderColor = colBorder;
        btnRefresh.BackColor = colPanel;
        btnRefresh.ForeColor = colText;
        btnRefresh.Cursor = Cursors.Hand;
        btnRefresh.Click += delegate { LoadCookieFiles(); };
        mainForm.Controls.Add(btnRefresh);

        rbNormal = new RadioButton();
        rbNormal.Text = "\u666e\u901a\u6a21\u5f0f";
        rbNormal.ForeColor = colText;
        rbNormal.SetBounds(x, 178, 100, 24);
        rbNormal.Checked = true;
        rbNormal.CheckedChanged += delegate { if (rbNormal.Checked) useIncognito = false; };
        mainForm.Controls.Add(rbNormal);

        rbIncognito = new RadioButton();
        rbIncognito.Text = "\u9690\u79c1\u6a21\u5f0f";
        rbIncognito.ForeColor = colText;
        rbIncognito.SetBounds(x + 110, 178, 100, 24);
        rbIncognito.CheckedChanged += delegate { if (rbIncognito.Checked) useIncognito = true; };
        mainForm.Controls.Add(rbIncognito);

        btnLogin = new Button();
        btnLogin.Text = "\u542f\u52a8\u5e76\u767b\u5f55 B \u7ad9";
        btnLogin.Font = new Font("Microsoft YaHei", 11F, FontStyle.Bold);
        btnLogin.SetBounds(x, 214, w, 46);
        btnLogin.BackColor = colPrimary;
        btnLogin.ForeColor = Color.White;
        btnLogin.FlatStyle = FlatStyle.Flat;
        btnLogin.FlatAppearance.BorderSize = 0;
        btnLogin.Cursor = Cursors.Hand;
        btnLogin.Click += delegate { StartLogin(); };
        btnLogin.MouseEnter += delegate { btnLogin.BackColor = colPrimaryHover; };
        btnLogin.MouseLeave += delegate { btnLogin.BackColor = colPrimary; };
        mainForm.Controls.Add(btnLogin);

        btnClose = new Button();
        btnClose.Text = "\u5173\u95ed\u4e13\u7528 Edge";
        btnClose.SetBounds(x, 270, w, 32);
        btnClose.FlatStyle = FlatStyle.Flat;
        btnClose.FlatAppearance.BorderColor = colBorder;
        btnClose.BackColor = colPanel;
        btnClose.ForeColor = colPrimary;
        btnClose.Cursor = Cursors.Hand;
        btnClose.Click += delegate { CloseEdge(); };
        mainForm.Controls.Add(btnClose);

        var lblLog = new Label();
        lblLog.Text = "\u8fd0\u884c\u65e5\u5fd7";
        lblLog.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);
        lblLog.ForeColor = colText;
        lblLog.SetBounds(x, 314, 200, 20);
        mainForm.Controls.Add(lblLog);

        txtLog = new TextBox();
        txtLog.Multiline = true;
        txtLog.ReadOnly = true;
        txtLog.ScrollBars = ScrollBars.Vertical;
        txtLog.SetBounds(x, 336, w, 112);
        txtLog.Font = new Font("SimSun", 9F);
        txtLog.BackColor = colPanel;
        txtLog.ForeColor = colText;
        txtLog.BorderStyle = BorderStyle.FixedSingle;
        mainForm.Controls.Add(txtLog);

        LoadCookieFiles();
        LoadConfig();

        Application.Run(mainForm);
    }

    static void Log(string msg)
    {
        if (txtLog.InvokeRequired)
        {
            txtLog.Invoke(new Action(delegate { Log(msg); }));
            return;
        }
        txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg + "\r\n");
    }

    static void SetUiEnabled(bool enabled)
    {
        if (btnLogin.InvokeRequired)
        {
            btnLogin.Invoke(new Action(delegate { SetUiEnabled(enabled); }));
            return;
        }
        btnLogin.Enabled = enabled;
        btnRefresh.Enabled = enabled;
        cmbFiles.Enabled = enabled;
        btnClose.Enabled = enabled;
    }

    static string GetCkDir()
    {
        string d = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ck");
        if (!Directory.Exists(d)) Directory.CreateDirectory(d);
        return d;
    }

    static void LoadCookieFiles()
    {
        cmbFiles.Items.Clear();
        string ckDir = GetCkDir();
        try
        {
            string[] files = Directory.GetFiles(ckDir, "*.txt");
            Array.Sort(files);
            foreach (var f in files) cmbFiles.Items.Add(Path.GetFileName(f));
            if (cmbFiles.Items.Count > 0) cmbFiles.SelectedIndex = 0;
            else cmbFiles.Text = "(\u0074\u0078\u0074 \u6587\u4ef6\u4e3a\u7a7a)";
            Log("\u5df2\u626b\u63cf\u5230 " + files.Length + " \u4e2a cookie \u6587\u4ef6\u3002");
        }
        catch (Exception ex)
        {
            Log("\u626b\u63cf\u5931\u8d25: " + ex.Message);
        }
    }

    static string PromptPassword(string filePath)
    {
        using (var f = new Form())
        {
            f.Text = "\u8f93\u5165\u5bc6\u7801";
            f.StartPosition = FormStartPosition.CenterScreen;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MinimizeBox = false;
            f.MaximizeBox = false;
            f.ClientSize = new Size(360, 150);
            f.Font = new Font("Microsoft YaHei", 9F);
            f.TopMost = true;

            var lbl = new Label();
            lbl.Text = "\u89e3\u5f00 " + Path.GetFileName(filePath) + " \u9700\u8981\u5bc6\u7801\uff1a";
            lbl.SetBounds(15, 15, 330, 20);
            f.Controls.Add(lbl);

            var tb = new TextBox();
            tb.UseSystemPasswordChar = true;
            tb.SetBounds(15, 42, 330, 26);
            f.Controls.Add(tb);

            var btnOk = new Button();
            btnOk.Text = "\u786e\u5b9a";
            btnOk.DialogResult = DialogResult.OK;
            btnOk.SetBounds(180, 90, 80, 30);
            f.Controls.Add(btnOk);

            var btnCancel = new Button();
            btnCancel.Text = "\u53d6\u6d88";
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.SetBounds(270, 90, 80, 30);
            f.Controls.Add(btnCancel);

            f.AcceptButton = btnOk;
            f.CancelButton = btnCancel;
            f.ActiveControl = tb;

            if (f.ShowDialog() != DialogResult.OK) return null;
            return tb.Text;
        }
    }

    static List<CookieEntry> ParseCookieFile(string path)
    {
        var list = new List<CookieEntry>();
        var seen = new HashSet<string>();
        lastDecryptError = null;
        byte[] rawBytes = File.ReadAllBytes(path);
        string all = null;
        if (rawBytes.Length >= 4 && rawBytes[0] == (byte)'B' && rawBytes[1] == (byte)'K' && rawBytes[2] == (byte)'C' && (rawBytes[3] == (byte)'1' || rawBytes[3] == (byte)'2' || rawBytes[3] == (byte)'3'))
        {
            bool isV2 = (rawBytes[3] == (byte)'2');
            bool isV3 = (rawBytes[3] == (byte)'3');
            string fileRoot = Path.GetPathRoot(Path.GetFullPath(path));
            bool onRemovable = false;
            try { onRemovable = (new DriveInfo(fileRoot).DriveType == DriveType.Removable); } catch { }
            if (!onRemovable)
            {
                lastDecryptError = "locked_path";
                return new List<CookieEntry>();
            }
            byte[] plain = null;
            if (isV3)
            {
                string pwd3 = PromptPassword(path);
                if (pwd3 == null)
                {
                    lastDecryptError = "cancelled";
                    return new List<CookieEntry>();
                }
                var r3 = CookieVaultV3Strict.Decrypt(rawBytes, path, pwd3);
                if (r3.Status == "wrong_drive")
                {
                    lastDecryptError = "wrong_drive";
                    return new List<CookieEntry>();
                }
                if (r3.Status == "bad_password")
                {
                    lastDecryptError = "bad_password";
                    return new List<CookieEntry>();
                }
                if (r3.Status != "ok")
                {
                    lastDecryptError = "need_drive";
                    return new List<CookieEntry>();
                }
                plain = r3.Plain;
            }
            else if (isV2)
            {
                string pwd = PromptPassword(path);
                if (pwd == null)
                {
                    lastDecryptError = "cancelled";
                    return new List<CookieEntry>();
                }
                plain = CookieVaultDriveStrict.DecryptWithFileDrive(rawBytes, path, pwd, true);
                if (plain == null)
                {
                    lastDecryptError = "bad_password";
                    return new List<CookieEntry>();
                }
            }
            else
            {
                plain = CookieVaultDriveStrict.DecryptWithFileDrive(rawBytes, path, null, false);
                if (plain == null)
                {
                    lastDecryptError = "need_drive";
                    return new List<CookieEntry>();
                }
            }
            all = Encoding.UTF8.GetString(plain);
        }
        else
        {
            all = Encoding.UTF8.GetString(rawBytes);
        }
        foreach (var raw in all.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;

            // \u65e7\u683c\u5f0f\uff1aCookie: xxx; yyy \u6216 name=value
            if (line.IndexOf('|') < 0)
            {
                if (line.StartsWith("Cookie:", StringComparison.OrdinalIgnoreCase)) line = line.Substring(7).Trim();
                foreach (var seg in line.Split(';'))
                {
                    var s = seg.Trim();
                    if (s.Length == 0) continue;
                    int eq0 = s.IndexOf('=');
                    if (eq0 <= 0) continue;
                    var c0 = new CookieEntry();
                    c0.Name = s.Substring(0, eq0).Trim();
                    c0.Value = s.Substring(eq0 + 1).Trim();
                    c0.Domain = null;
                    c0.Path = null;
                    if (c0.Name.Length > 0 && seen.Add(c0.Name)) list.Add(c0);
                }
                continue;
            }

            // \u65b0\u683c\u5f0f\uff1adomain|path|name=value\uff08value \u4e2d\u53ef\u80fd\u542b |\uff09
            int eq = line.IndexOf('=');
            if (eq <= 0) continue;
            string left = line.Substring(0, eq);
            string value = line.Substring(eq + 1);
            int lastPipe = left.LastIndexOf('|');
            if (lastPipe <= 0) continue;
            string name = left.Substring(lastPipe + 1).Trim();
            string rest = left.Substring(0, lastPipe);
            int firstPipe = rest.IndexOf('|');
            string dom, pth;
            if (firstPipe > 0)
            {
                dom = rest.Substring(0, firstPipe).Trim();
                pth = rest.Substring(firstPipe + 1).Trim();
            }
            else
            {
                dom = rest.Trim();
                pth = "/";
            }
            if (name.Length == 0) continue;
            if (!seen.Add(dom + "|" + pth + "|" + name)) continue;
            var c = new CookieEntry();
            c.Name = name;
            c.Value = value.Trim();
            c.Domain = dom;
            c.Path = pth;
            list.Add(c);
        }
        return list;
    }

    static void StartLogin()
    {
        if (cmbFiles.SelectedItem == null) { MessageBox.Show("\u8bf7\u5148\u9009\u62e9 ck \u6587\u4ef6\u5939\u4e2d\u7684\u8d26\u53f7\u6587\u4ef6\uff01"); return; }
        string filename = cmbFiles.SelectedItem.ToString();
        string filepath = Path.Combine(GetCkDir(), filename);
        if (!File.Exists(filepath)) { Log("\u6587\u4ef6\u4e0d\u5b58\u5728: " + filepath); return; }

        SetUiEnabled(false);
        Thread t = new Thread(delegate() { RunLogin(filepath); });
        t.IsBackground = true;
        t.Start();
    }

    static string GetConfigPath() { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "last_login.txt"); }

    static void LoadConfig()
    {
        try
        {
            string cfg = GetConfigPath();
            if (File.Exists(cfg))
            {
                string last = File.ReadAllText(cfg).Trim();
                if (!string.IsNullOrEmpty(last) && cmbFiles.Items.Contains(last))
                {
                    cmbFiles.SelectedItem = last;
                }
            }
        }
        catch { }
    }

    static void SaveConfig(string filename)
    {
        try { File.WriteAllText(GetConfigPath(), filename); } catch { }
    }

    static string GetModeConfigPath() { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mode.txt"); }

    static void LoadModeConfig()
    {
        try
        {
            string cp = GetModeConfigPath();
            if (File.Exists(cp))
            {
                string v = File.ReadAllText(cp).Trim();
                if (v == "incognito") { useIncognito = true; if (rbIncognito != null) rbIncognito.Checked = true; }
                else { useIncognito = false; if (rbNormal != null) rbNormal.Checked = true; }
            }
        }
        catch { }
    }

    static void SaveModeConfig()
    {
        try { File.WriteAllText(GetModeConfigPath(), useIncognito ? "incognito" : "normal"); } catch { }
    }

    static string FindEdge()
    {
        string[] cs = new string[] {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft", "Edge", "Application", "msedge.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft", "Edge", "Application", "msedge.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Edge", "Application", "msedge.exe")
        };
        foreach (var p in cs) if (File.Exists(p)) return p;
        try
        {
            using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe"))
                if (k != null) { var v = k.GetValue(null) as string; if (!string.IsNullOrEmpty(v) && File.Exists(v)) return v; }
        } catch { }
        return null;
    }
    static bool FetchAndInjectBiliJct(List<CookieEntry> cookies)
    {
        string sessdata = "";
        foreach (var c in cookies) if (c.Name == "SESSDATA") sessdata = c.Value;
        if (string.IsNullOrEmpty(sessdata)) { Log("  \u65e0 SESSDATA"); return false; }

        string jct = null;
        try
        {
            var req = (HttpWebRequest)WebRequest.Create("https://api.bilibili.com/x/web-interface/nav");
            req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";
            req.Referer = "https://www.bilibili.com/";
            req.Headers.Add("Cookie", "SESSDATA=" + sessdata);
            req.Timeout = 8000;
            req.Proxy = null;
            using (var resp = (HttpWebResponse)req.GetResponse())
            {
                string setCookie = resp.Headers["Set-Cookie"];
                if (!string.IsNullOrEmpty(setCookie))
                {
                    int i1 = setCookie.IndexOf("bili_jct=");
                    if (i1 >= 0)
                    {
                        int vs = i1 + 9;
                        int ve = setCookie.IndexOf(';', vs);
                        if (ve < 0) ve = setCookie.Length;
                        jct = setCookie.Substring(vs, ve - vs).Trim();
                    }
                }
            }
        }
        catch (Exception ex) { Log("  API\u8bf7\u6c42\u5f02\u5e38: " + ex.Message); }

        if (string.IsNullOrEmpty(jct)) { Log("  API \u672a\u8fd4\u56de bili_jct"); return false; }
        Log("  \u4ece API \u83b7\u53d6 bili_jct\uff08" + jct.Length + " \u5b57\u7b26\uff09");
        try
        {
            string wsUrl = GetPageWebSocketUrl();
            if (wsUrl == null) return false;
            using (var ws = new ClientWebSocket())
            {
                ws.ConnectAsync(new Uri(wsUrl), CancellationToken.None).Wait();
                int id = 1;
                CallCdp(ws, id++, "Network.enable", new Dictionary<string, object>());
                long exp = (long)(DateTime.UtcNow.AddDays(180) - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
                var p = new Dictionary<string, object>();
                p["name"] = "bili_jct";
                p["value"] = jct;
                p["domain"] = ".bilibili.com";
                p["path"] = "/";
                p["secure"] = true;
                p["httpOnly"] = false;
                p["sameSite"] = "Lax";
                p["expires"] = exp;
                p["sourceScheme"] = "Secure";
                p["sourcePort"] = 443;
                var r = CallCdp(ws, id++, "Network.setCookie", p);
                bool ok = false;
                try
                {
                    if (r != null && r["result"] is Dictionary<string, object>)
                    {
                        var rr = (Dictionary<string, object>)r["result"];
                        if (rr.ContainsKey("success")) ok = Convert.ToBoolean(rr["success"]);
                    }
                }
                catch { }
                try { ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None).Wait(500); } catch { }
                if (ok) Log("  \u2705 bili_jct \u5df2\u6ce8\u5165\u6d4f\u89c8\u5668");
                else Log("  \u274c bili_jct \u6ce8\u5165\u5931\u8d25");
                return ok;
            }
        }
        catch (Exception ex) { Log("  \u6ce8\u5165\u5f02\u5e38: " + ex.Message); return false; }
    }


    static void CheckBiliJct()
    {
        try
        {
            string wsUrl = GetPageWebSocketUrl();
            if (wsUrl == null) { Log("\u8bca\u65ad: \u65e0\u6cd5\u8fde\u63a5\u6d4f\u89c8\u5668"); return; }
            using (var ws = new ClientWebSocket())
            {
                ws.ConnectAsync(new Uri(wsUrl), CancellationToken.None).Wait();
                var prm = new Dictionary<string, object>();
                prm["expression"] = "document.cookie.indexOf('bili_jct')>=0 ? 'YES' : 'NO'";
                prm["returnByValue"] = true;
                var r = CallCdp(ws, 1, "Runtime.evaluate", prm);
                string result = "(null)";
                try
                {
                    if (r != null && r["result"] is Dictionary<string, object>)
                    {
                        var rr = (Dictionary<string, object>)r["result"];
                        if (rr["result"] is Dictionary<string, object>)
                        {
                            var inner = (Dictionary<string, object>)rr["result"];
                            if (inner.ContainsKey("value")) result = Convert.ToString(inner["value"]);
                        }
                    }
                }
                catch { }
                try { ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None).Wait(500); } catch { }
                if (result == "YES")
                {
                    Log("\u8bca\u65ad: \u2705 B\u7ad9\u5df2\u4e0b\u53d1\u5199\u64cd\u4f5c token\uff0c\u70b9\u8d5e/\u8bc4\u8bba\u5e94\u6b63\u5e38");
                }
                else
                {
                    Log("\u8bca\u65ad: \u26a0 \u672a\u68c0\u6d4b\u5230\u5199\u64cd\u4f5c token\uff0c\u53ef\u80fd\u88ab\u98ce\u63a7\u9650\u5236");
                    Log("  \u63d0\u793a\uff1a\u5c1d\u8bd5\u624b\u52a8\u5237\u65b0\u9875\u9762\u4e00\u6b21\uff0c\u6216\u6362\u7f51\u7edc\u73af\u5883\u91cd\u8bd5");
                }
            }
        }
        catch (Exception ex) { Log("\u8bca\u65ad\u5f02\u5e38: " + ex.Message); }
    }

    static void VerifyLogin(List<CookieEntry> cookies)
    {
        string sessdata = "", biliJct = "";
        foreach (var c in cookies)
        {
            if (c.Name == "SESSDATA") sessdata = c.Value;
            if (c.Name == "bili_jct") biliJct = c.Value;
        }
        if (string.IsNullOrEmpty(sessdata)) { Log("\u6821\u9a8c\u5931\u8d25\uff1a\u672a\u627e\u5230 SESSDATA"); return; }

        Log("\u6b63\u5728\u6821\u9a8c\u767b\u5f55\u6001...");
        try
        {
            var req = (HttpWebRequest)WebRequest.Create("https://api.bilibili.com/x/web-interface/nav");
            req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";
            req.Referer = "https://www.bilibili.com/";
            req.Headers.Add("Cookie", "SESSDATA=" + sessdata + "; bili_jct=" + biliJct);
            req.Timeout = 8000;
            req.Proxy = null;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                string str = sr.ReadToEnd();
                var dict = json.DeserializeObject(str) as Dictionary<string, object>;
                if (dict != null && dict.ContainsKey("code") && Convert.ToInt32(dict["code"]) == 0)
                {
                    var data = dict["data"] as Dictionary<string, object>;
                    if (data != null && data.ContainsKey("isLogin") && Convert.ToBoolean(data["isLogin"]))
                    {
                        string uname = data.ContainsKey("uname") ? Convert.ToString(data["uname"]) : "\u672a\u77e5";
                        Log("\u2705 \u6821\u9a8c\u6210\u529f\uff0c\u5f53\u524d\u8d26\u53f7\uff1a" + uname);
                        return;
                    }
                }
                Log("\u274c \u6821\u9a8c\u5931\u8d25\uff1aCookie \u65e0\u6548\u6216\u5df2\u8fc7\u671f\u3002");
            }
        }
        catch (Exception ex)
        {
            Log("\u6821\u9a8c\u5f02\u5e38: " + ex.Message);
        }
    }

    static void BringEdgeToFront()
    {
        try
        {
            var q = "SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='msedge.exe'";
            var list = new System.Management.ManagementObjectSearcher(q).Get();
            foreach (System.Management.ManagementObject mo in list)
            {
                string cmd = mo["CommandLine"] as string;
                if (cmd != null && cmd.IndexOf(userDataDir, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var p = Process.GetProcessById(Convert.ToInt32(mo["ProcessId"]));
                    if (p.MainWindowHandle != IntPtr.Zero)
                    {
                        ShowWindow(p.MainWindowHandle, 9);
                        SetForegroundWindow(p.MainWindowHandle);
                        return;
                    }
                }
            }
        }
        catch { }
    }

    static void CloseEdge()
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BiliCookieLogin", "EdgeData");
            var q = "SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='msedge.exe'";
            var list = new System.Management.ManagementObjectSearcher(q).Get();
            int killed = 0;
            foreach (System.Management.ManagementObject mo in list)
            {
                string cmd = mo["CommandLine"] as string;
                if (cmd != null && cmd.IndexOf(dir, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    try { Process.GetProcessById(Convert.ToInt32(mo["ProcessId"])).Kill(); killed++; } catch { }
                }
            }
            if (killed > 0) Log("\u5df2\u5173\u95ed\u4e13\u7528 Edge (" + killed + " \u4e2a\u8fdb\u7a0b)");
            else Log("\u6ca1\u6709\u6b63\u5728\u8fd0\u884c\u7684\u4e13\u7528 Edge\u3002");
        }
        catch { }
    }

    static void RunLogin(string cookieFile)
    {
        try
        {
            string fileName = Path.GetFileName(cookieFile);
            Log("\u5f00\u59cb\u5904\u7406: " + fileName);
            SaveConfig(fileName);

            var cookies = ParseCookieFile(cookieFile);
            if (cookies.Count == 0) { if (lastDecryptError == "cancelled") { Log("\u5df2\u53d6\u6d88\u5bc6\u7801\u8f93\u5165\u3002"); } else if (lastDecryptError == "wrong_drive") { Log("\u9519\u8bef\uff1a\u8be5\u6587\u4ef6\u4e0d\u662f\u5728\u8fd9\u5757\u76d8\u4e0a\u52a0\u5bc6\u7684\uff0c\u65e0\u6cd5\u89e3\u5f00\u3002"); } else if (lastDecryptError == "bad_password") { Log("\u5bc6\u7801\u9519\u8bef\uff0c\u65e0\u6cd5\u89e3\u5f00\u3002"); } else if (lastDecryptError == "need_drive") { Log("\u9519\u8bef\uff1a\u8be5\u6587\u4ef6\u5df2\u52a0\u5bc6\uff0c\u8bf7\u63d2\u5165\u5df2\u7ed1\u5b9a\u7684 U \u76d8\u540e\u91cd\u8bd5\u3002"); } else if (lastDecryptError == "locked_path") { Log("\u9519\u8bef\uff1a\u52a0\u5bc6\u6587\u4ef6\u5fc5\u987b\u653e\u5728 U \u76d8\u4e0a\u8fd0\u884c\uff0c\u4e0d\u80fd\u62f7\u5230\u786c\u76d8\u3002"); } else { Log("\u9519\u8bef\uff1a\u6587\u4ef6\u4e3a\u7a7a\u6216\u683c\u5f0f\u9519\u8bef\u3002"); } SetUiEnabled(true); return; }
            bool hasSess = false;
            foreach (var c in cookies) if (c.Name == "SESSDATA") hasSess = true;
            Log("\u89e3\u6790\u5230 " + cookies.Count + " \u4e2a Cookie" + (hasSess ? "\uff08\u542bSESSDATA\uff09" : "\uff08\u8b66\u544a\uff1a\u65e0SESSDATA\uff09"));
            if (!hasSess) { Log("\u7f3a\u5c11 SESSDATA\uff0c\u65e0\u6cd5\u767b\u5f55\u3002"); SetUiEnabled(true); return; }

            edgePath = FindEdge();
            if (edgePath == null) { Log("\u9519\u8bef\uff1a\u672a\u627e\u5230 Microsoft Edge\u3002"); SetUiEnabled(true); return; }

            string sub = useIncognito ? "EdgeData_Incognito" : "EdgeData";
            userDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BiliCookieLogin", sub);
            Directory.CreateDirectory(userDataDir);

            if (!PortInUse(port))
            {
                Log("\u6b63\u5728\u542f\u52a8\u72ec\u7acb Edge \u5b9e\u4f8b...");
                StartEdge();
                if (!WaitForCDP(20000)) { Log("\u9519\u8bef\uff1a\u7b49\u5f85\u8c03\u8bd5\u7aef\u53e3\u8d85\u65f6\u3002"); SetUiEnabled(true); return; }
            }
            else
            {
                if (!IsOurEdgeInstance()) { Log("\u9519\u8bef\uff1a" + port + " \u7aef\u53e3\u88ab\u5176\u4ed6\u7a0b\u5e8f\u5360\u7528\uff08\u53ef\u80fd\u662f\u4f60\u81ea\u5df1\u6253\u5f00\u7684 Edge\uff09\u3002\u8bf7\u5173\u95ed\u540e\u91cd\u8bd5\uff0c\u6216\u6539\u7528\u65e0\u75d5\u6a21\u5f0f\u3002"); SetUiEnabled(true); return; }
                Log("\u4e13\u7528 Edge \u5df2\u5728\u8fd0\u884c\uff0c\u590d\u7528\u5b9e\u4f8b\u3002");
            }
            Log("\u6b63\u5728\u6ce8\u5165 Cookie...");
            int ok = InjectCookies(cookies);
            Log("\u6ce8\u5165\u7ed3\u679c: " + ok + " / " + cookies.Count + " \u6761\u6210\u529f");

            Log("\u6b63\u5728\u6253\u5f00 B \u7ad9...");
            NavigateTo("https://www.bilibili.com");

            Thread.Sleep(3500);
            Log("\u5c1d\u8bd5\u4ece API \u83b7\u53d6\u5199\u64cd\u4f5c token...");
            FetchAndInjectBiliJct(cookies);
            Thread.Sleep(500);
            CheckBiliJct();

            Thread.Sleep(2500);
            VerifyLogin(cookies);

            Log("\u6b63\u5728\u5207\u6362 Edge \u5230\u524d\u53f0...");
            BringEdgeToFront();

            Log("\u2705 \u5b8c\u6210\uff01");
        }
        catch (Exception ex)
        {
            Log("\u5f02\u5e38: " + ex.Message);
        }
        finally
        {
            SetUiEnabled(true);
        }
    }



    static bool IsOurEdgeInstance()
    {
        try
        {
            var q = "SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='msedge.exe'";
            var list = new System.Management.ManagementObjectSearcher(q).Get();
            string tag = "--remote-debugging-port=" + port;
            foreach (System.Management.ManagementObject mo in list)
            {
                string cmd = mo["CommandLine"] as string;
                if (cmd == null) continue;
                if (cmd.IndexOf(userDataDir, StringComparison.OrdinalIgnoreCase) >= 0 &&
                    cmd.IndexOf(tag, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
        }
        catch { }
        return false;
    }

    static bool PortInUse(int p)
    {
        try
        {
            var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + p + "/json/version");
            req.Timeout = 800;
            req.Proxy = null;
            using (var resp = (HttpWebResponse)req.GetResponse()) { return resp.StatusCode == HttpStatusCode.OK; }
        }
        catch { return false; }
    }

    static void StartEdge()
    {
        var psi = new ProcessStartInfo(edgePath);
        string incog = useIncognito ? " --inprivate" : "";
        psi.Arguments = "--remote-debugging-port=" + port +
                        " --user-data-dir=\"" + userDataDir + "\"" +
                        " --no-first-run --no-default-browser-check" + incog +
                        " about:blank";
        psi.UseShellExecute = false;
        Process.Start(psi);
    }

    static bool WaitForCDP(int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            if (PortInUse(port)) return true;
            Thread.Sleep(400);
        }
        return false;
    }

    static string GetString(string url)
    {
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Timeout = 5000;
        req.Proxy = null;
        using (var resp = (HttpWebResponse)req.GetResponse())
        using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            return sr.ReadToEnd();
    }

    static string GetPageWebSocketUrl()
    {
        var arr = json.DeserializeObject(GetString("http://127.0.0.1:" + port + "/json/list")) as object[];
        if (arr != null)
        {
            foreach (Dictionary<string, object> t in arr)
            {
                var typ = t.ContainsKey("type") ? t["type"] as string : null;
                if (typ == "page")
                {
                    var url = t.ContainsKey("url") ? t["url"] as string : "";
                    if (url.StartsWith("http") || url.StartsWith("about:"))
                        return t["webSocketDebuggerUrl"] as string;
                }
            }
        }
        var ver = json.DeserializeObject(GetString("http://127.0.0.1:" + port + "/json/version")) as Dictionary<string, object>;
        return (ver != null && ver.ContainsKey("webSocketDebuggerUrl")) ? ver["webSocketDebuggerUrl"] as string : null;
    }

    static Dictionary<string, object> CallCdp(ClientWebSocket ws, int id, string method, object prm)
    {
        var msg = new Dictionary<string, object>();
        msg["id"] = id;
        msg["method"] = method;
        msg["params"] = prm;
        var bytes = Encoding.UTF8.GetBytes(json.Serialize(msg));
        ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None).Wait();

        var buf = new byte[65536];
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 15000)
        {
            var sb = new StringBuilder();
            while (true)
            {
                WebSocketReceiveResult r;
                try { r = ws.ReceiveAsync(new ArraySegment<byte>(buf), CancellationToken.None).Result; }
                catch { return null; }
                if (r.MessageType == WebSocketMessageType.Close) return null;
                sb.Append(Encoding.UTF8.GetString(buf, 0, r.Count));
                if (r.EndOfMessage) break;
            }
            Dictionary<string, object> obj;
            try { obj = json.DeserializeObject(sb.ToString()) as Dictionary<string, object>; }
            catch { continue; }
            if (obj == null) continue;
            if (!obj.ContainsKey("id")) continue;
            if (Convert.ToInt32(obj["id"]) == id) return obj;
        }
        return null;
    }

    static int InjectCookies(List<CookieEntry> cookies)
    {
        string wsUrl = GetPageWebSocketUrl();
        if (wsUrl == null) { Log("  \u65e0\u6cd5\u83b7\u53d6\u8c03\u8bd5\u7aef\u70b9"); return 0; }
        int ok = 0;
        using (var ws = new ClientWebSocket())
        {
            ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(5);
            ws.ConnectAsync(new Uri(wsUrl), CancellationToken.None).Wait();
            int id = 1;
            CallCdp(ws, id++, "Network.enable", new Dictionary<string, object>());

            long exp = (long)(DateTime.UtcNow.AddDays(180) - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;

            foreach (var c in cookies)
            {
                if (c.Name != "SESSDATA" && c.Name != "DedeUserID" && c.Name != "DedeUserID__ckMd5")
                {
                    continue;
                }
                string dom = (string.IsNullOrEmpty(c.Domain)) ? ".bilibili.com" : c.Domain;
                string pth = (string.IsNullOrEmpty(c.Path)) ? "/" : c.Path;
                bool httpOnly = (c.Name == "SESSDATA" || c.Name == "bili_jct");

                var p = new Dictionary<string, object>();
                p["name"] = c.Name;
                p["value"] = c.Value;
                p["domain"] = dom;
                p["path"] = pth;
                p["secure"] = true;
                p["httpOnly"] = httpOnly;
                p["sameSite"] = "Lax";
                p["expires"] = exp;
                p["sourceScheme"] = "Secure";
                p["sourcePort"] = 443;

                var r = CallCdp(ws, id++, "Network.setCookie", p);
                bool success = false;
                try
                {
                    if (r != null && r["result"] is Dictionary<string, object>)
                    {
                        var rr = (Dictionary<string, object>)r["result"];
                        if (rr.ContainsKey("success")) success = Convert.ToBoolean(rr["success"]);
                    }
                }
                catch { }
                if (success) ok++;
                else Log("  \u5931\u8d25: " + c.Name + " @ " + dom);
            }
            try { ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None).Wait(1000); } catch { }
        }
        return ok;
    }
    static void NavigateTo(string url)
    {
        string wsUrl = GetPageWebSocketUrl();
        if (wsUrl == null) return;
        using (var ws = new ClientWebSocket())
        {
            ws.ConnectAsync(new Uri(wsUrl), CancellationToken.None).Wait();
            var p = new Dictionary<string, object>();
            p["url"] = url;
            CallCdp(ws, 1, "Page.navigate", p);
            try { ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None).Wait(1000); } catch { }
        }
    }
}