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

class Program
{
    static string browserPath;
    static string userDataDir;
    static int port = 9224;
    static JavaScriptSerializer json = new JavaScriptSerializer();

    static Form mainForm;
    static Button btnStart;
    static TextBox txtLog;
    static bool isRunning = false;

    [STAThread]
    static void Main(string[] args)
    {
        try { Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); } catch { }

        userDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BiliCookieExport", "BrowserData");
        Directory.CreateDirectory(userDataDir);
        string ckDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ck");
        Directory.CreateDirectory(ckDir);

        mainForm = new Form();
        mainForm.Text = "自动提取 B 站 Cookie";
        mainForm.StartPosition = FormStartPosition.CenterScreen;
        mainForm.ClientSize = new Size(500, 340);
        mainForm.Font = new Font("Microsoft YaHei UI", 9F);
        mainForm.FormBorderStyle = FormBorderStyle.FixedSingle;
        mainForm.MaximizeBox = false;

        var lblTips = new Label();
        lblTips.Text = "使用说明：\r\n1. 点击下方按钮启动登录窗口\r\n2. 在弹出的浏览器中完成 B 站扫码/密码登录\r\n3. 本程序检测到登录态后会自动提取 Cookie，并根据用户名保存到 ck\\ 目录";
        lblTips.SetBounds(20, 15, 460, 75);
        mainForm.Controls.Add(lblTips);

        btnStart = new Button();
        btnStart.Text = "\U0001F310 启动浏览器登录";
        btnStart.Font = new Font("Segoe UI Emoji", 10F, FontStyle.Bold);
        btnStart.SetBounds(20, 100, 460, 45);
        btnStart.BackColor = Color.FromArgb(0, 161, 214);
        btnStart.ForeColor = Color.White;
        btnStart.FlatStyle = FlatStyle.Flat;
        btnStart.FlatAppearance.BorderSize = 0;
        btnStart.Click += delegate { StartLogin(); };
        mainForm.Controls.Add(btnStart);

        txtLog = new TextBox();
        txtLog.Multiline = true;
        txtLog.ReadOnly = true;
        txtLog.ScrollBars = ScrollBars.Vertical;
        txtLog.SetBounds(20, 160, 460, 160);
        txtLog.BackColor = Color.FromArgb(245, 245, 245);
        mainForm.Controls.Add(txtLog);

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

    static string FindBrowser()
    {
        string[] cs = new string[] {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft", "Edge", "Application", "msedge.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft", "Edge", "Application", "msedge.exe")
        };
        foreach (var p in cs) if (File.Exists(p)) return p;
        try
        {
            using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe"))
                if (k != null) { var v = k.GetValue(null) as string; if (!string.IsNullOrEmpty(v) && File.Exists(v)) return v; }
        } catch { }
        return null;
    }

    static void StartLogin()
    {
        if (isRunning) return;
        browserPath = FindBrowser();
        if (browserPath == null) { MessageBox.Show("未找到 Chrome 或 Edge 浏览器。"); return; }

        isRunning = true;
        btnStart.Enabled = false;
        btnStart.Text = "等待登录中...";

        // 关闭之前可能残留的专用实例
        KillSpecBrowser();
        Thread.Sleep(1000);

        Log("启动专用浏览器实例...");
        var psi = new ProcessStartInfo(browserPath);
        psi.Arguments = "--remote-debugging-port=" + port +
                        " --user-data-dir=\"" + userDataDir + "\"" +
                        " --no-first-run --no-default-browser-check" +
                        " https://www.bilibili.com";
        psi.UseShellExecute = false;
        Process.Start(psi);

        Thread t = new Thread(delegate() { PollLogin(); });
        t.IsBackground = true;
        t.Start();
    }

    static void KillSpecBrowser()
    {
        try
        {
            string procName = Path.GetFileNameWithoutExtension(browserPath);
            var q = "SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='" + procName + ".exe'";
            var list = new System.Management.ManagementObjectSearcher(q).Get();
            foreach (System.Management.ManagementObject mo in list)
            {
                string cmd = mo["CommandLine"] as string;
                if (cmd != null && cmd.IndexOf(userDataDir, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    try { Process.GetProcessById(Convert.ToInt32(mo["ProcessId"])).Kill(); } catch { }
                }
            }
        } catch { }
    }
    static bool PortInUse(int p)
    {
        try
        {
            var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + p + "/json/version");
            req.Timeout = 1000;
            req.Proxy = null;
            using (var resp = (HttpWebResponse)req.GetResponse()) { return resp.StatusCode == HttpStatusCode.OK; }
        }
        catch { return false; }
    }

    static void PollLogin()
    {
        Log("等待登录中...请在弹出的浏览器中完成登录（扫码或账号密码）。");
        int timeoutSec = 300; // 5分钟超时
        var sw = Stopwatch.StartNew();
        bool success = false;

        while (sw.Elapsed.TotalSeconds < timeoutSec)
        {
            if (!PortInUse(port))
            {
                Log("浏览器已关闭，停止检测。");
                break;
            }

            List<Dictionary<string, object>> cookies = GetCookiesFromCdp();
            if (cookies != null)
            {
                string sessdata = null, biliJct = null;
                foreach (var c in cookies)
                {
                    string name = c.ContainsKey("name") ? Convert.ToString(c["name"]) : "";
                    string val = c.ContainsKey("value") ? Convert.ToString(c["value"]) : "";
                    if (name == "SESSDATA") sessdata = val;
                    if (name == "bili_jct") biliJct = val;
                }

                if (!string.IsNullOrEmpty(sessdata) && !string.IsNullOrEmpty(biliJct))
                {
                    Log("\u68c0\u6d4b\u5230 SESSDATA\uff0c\u6b63\u5728\u5b8c\u6574\u6821\u9a8c...");
                    string uname = FullVerify(cookies);
                    if (!string.IsNullOrEmpty(uname))
                    {
                        Thread.Sleep(1200);
                        string uname2 = FullVerify(cookies);
                        if (!string.IsNullOrEmpty(uname2))
                        {
                            Log("\u767b\u5f55\u6210\u529f\uff01\u8d26\u53f7: " + uname2);
                            SaveCookies(uname2, cookies);
                            success = true;
                            break;
                        }
                        Log("\u9996\u6b21\u901a\u8fc7\u4f46\u590d\u6838\u5931\u8d25\uff0c\u7ee7\u7eed\u7b49\u5f85...");
                    }
                }
            }
            Thread.Sleep(2000);
        }

        if (!success) Log("未完成登录或已超时。");

        // 恢复UI
        if (btnStart.InvokeRequired)
        {
            btnStart.Invoke(new Action(delegate
            {
                btnStart.Text = "\U0001F310 启动浏览器登录";
                btnStart.Enabled = true;
                isRunning = false;
            }));
        }
    }

    static List<Dictionary<string, object>> GetCookiesFromCdp()
    {
        if (!PortInUse(port)) return null;
        try
        {
            string rawList = GetString("http://127.0.0.1:" + port + "/json/list");
            var arr = json.DeserializeObject(rawList) as object[];
            string pageWs = null;
            if (arr != null)
            {
                foreach (Dictionary<string, object> t in arr)
                {
                    if (Convert.ToString(t["type"]) == "page" && Convert.ToString(t["url"]).Contains("bilibili.com"))
                    {
                        pageWs = t["webSocketDebuggerUrl"] as string;
                        break;
                    }
                }
            }
            if (pageWs == null) return null;

            using (var ws = new ClientWebSocket())
            {
                ws.ConnectAsync(new Uri(pageWs), CancellationToken.None).Wait();
                var msg = new Dictionary<string, object>();
                msg["id"] = 1;
                msg["method"] = "Network.getAllCookies";
                msg["params"] = new Dictionary<string, object>();
                var bytes = Encoding.UTF8.GetBytes(json.Serialize(msg));
                ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None).Wait();

                var buf = new byte[65536];
                var sb = new StringBuilder();
                var timeout = Stopwatch.StartNew();
                while (timeout.ElapsedMilliseconds < 5000)
                {
                    var r = ws.ReceiveAsync(new ArraySegment<byte>(buf), CancellationToken.None).Result;
                    if (r.MessageType == WebSocketMessageType.Close) break;
                    sb.Append(Encoding.UTF8.GetString(buf, 0, r.Count));
                    if (r.EndOfMessage)
                    {
                        var obj = json.DeserializeObject(sb.ToString()) as Dictionary<string, object>;
                        if (obj != null && obj.ContainsKey("id") && Convert.ToInt32(obj["id"]) == 1)
                        {
                            var res = new List<Dictionary<string, object>>();
                            try
                            {
                                var result = obj["result"] as Dictionary<string, object>;
                                if (result != null && result.ContainsKey("cookies"))
                                {
                                    foreach (Dictionary<string, object> c in (object[])result["cookies"])
                                    {
                                        string host = c.ContainsKey("domain") ? Convert.ToString(c["domain"]) : "";
                                        if (host.Contains("bilibili.com") || host.Contains("bilibili.cn")) res.Add(c);
                                    }
                                }
                            }
                            catch { }
                            try { ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None).Wait(500); } catch { }
                            return res;
                        }
                        sb.Length = 0;
                    }
                }
                try { ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None).Wait(500); } catch { }
            }
        }
        catch { }
        return null;
    }

    static string GetString(string url)
    {
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Timeout = 3000;
        req.Proxy = null;
        using (var resp = (HttpWebResponse)req.GetResponse())
        using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            return sr.ReadToEnd();
    }

    static string GetUserName(string sessdata, string biliJct)
    {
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
                string jsonStr = sr.ReadToEnd();
                var dict = json.DeserializeObject(jsonStr) as Dictionary<string, object>;
                if (dict != null && dict.ContainsKey("code") && Convert.ToInt32(dict["code"]) == 0)
                {
                    var data = dict["data"] as Dictionary<string, object>;
                    if (data != null && data.ContainsKey("isLogin") && Convert.ToBoolean(data["isLogin"]))
                    {
                        return data.ContainsKey("uname") ? Convert.ToString(data["uname"]) : null;
                    }
                }
            }
        }
        catch { }
        return null;
    }

    static string BuildCookieString(List<Dictionary<string, object>> cookies)
    {
        var parts = new List<string>();
        var seen = new HashSet<string>();
        foreach (var c in cookies)
        {
            string n = c.ContainsKey("name") ? Convert.ToString(c["name"]) : "";
            string v = c.ContainsKey("value") ? Convert.ToString(c["value"]) : "";
            if (n.Length == 0 || v.Length == 0) continue;
            if (!seen.Add(n)) continue;
            parts.Add(n + "=" + v);
        }
        return string.Join("; ", parts.ToArray());
    }

    static string FullVerify(List<Dictionary<string, object>> cookies)
    {
        try
        {
            string cookieStr = BuildCookieString(cookies);
            if (cookieStr.Length == 0) return null;
            var req = (HttpWebRequest)WebRequest.Create("https://api.bilibili.com/x/web-interface/nav");
            req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";
            req.Referer = "https://www.bilibili.com/";
            req.Headers.Add("Cookie", cookieStr);
            req.Timeout = 8000;
            req.Proxy = null;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                string jsonStr = sr.ReadToEnd();
                var dict = json.DeserializeObject(jsonStr) as Dictionary<string, object>;
                if (dict != null && dict.ContainsKey("code") && Convert.ToInt32(dict["code"]) == 0)
                {
                    var data = dict["data"] as Dictionary<string, object>;
                    if (data != null && data.ContainsKey("isLogin") && Convert.ToBoolean(data["isLogin"]))
                        return data.ContainsKey("uname") ? Convert.ToString(data["uname"]) : null;
                }
            }
        }
        catch { }
        return null;
    }
    static void SaveCookies(string uname, List<Dictionary<string, object>> cookies)
    {
        string ckDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ck");
        string safeName = string.Join("_", uname.Split(Path.GetInvalidFileNameChars()));
        string path = Path.Combine(ckDir, safeName + ".txt");
        var linesOut = new List<string>();
        linesOut.Add("# Bilibili cookies exported at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        linesOut.Add("# format: domain|path|name=value");

        string[] keyOrder = new string[] {
            "SESSDATA","bili_jct","DedeUserID","DedeUserID__ckMd5","sid",
            "buvid3","buvid4","buvid_fp","b_nut","_uuid",
            "bili_ticket","bili_ticket_expires","rpdid","b_lsid",
            "user_site","home_feed_column","browser_resolution",
            "bmg_af_switch","bmg_af_sc","bmg_src_def_domain","DATE"
        };

        // \u5efa\u7d22\u5f15\uff1aname -> (\u4f18\u5148 .bilibili.com \u57df\u7684)\u6761\u76ee
        var best = new Dictionary<string, Dictionary<string, object>>();
        foreach (var c in cookies)
        {
            string nm = c.ContainsKey("name") ? Convert.ToString(c["name"]) : "";
            if (nm.Length == 0) continue;
            string dom = c.ContainsKey("domain") ? Convert.ToString(c["domain"]) : "";
            if (!best.ContainsKey(nm)) { best[nm] = c; continue; }
            string curDom = best[nm].ContainsKey("domain") ? Convert.ToString(best[nm]["domain"]) : "";
            if (curDom != ".bilibili.com" && dom == ".bilibili.com") best[nm] = c;
        }

        int written = 0;
        foreach (var k in keyOrder)
        {
            if (!best.ContainsKey(k)) continue;
            var c = best[k];
            string dom = c.ContainsKey("domain") ? Convert.ToString(c["domain"]) : ".bilibili.com";
            string pth = c.ContainsKey("path") ? Convert.ToString(c["path"]) : "/";
            string val = c.ContainsKey("value") ? Convert.ToString(c["value"]) : "";
            linesOut.Add(dom + "|" + pth + "|" + k + "=" + val);
            written++;
        }

        try
        {
            File.WriteAllLines(path, linesOut.ToArray(), new UTF8Encoding(false));
            Log("\u5df2\u4fdd\u5b58: ck\\" + safeName + ".txt\uff08" + written + " \u6761\uff09");
        }
        catch (Exception ex)
        {
            Log("\u4fdd\u5b58\u5931\u8d25: " + ex.Message);
        }
    }
}