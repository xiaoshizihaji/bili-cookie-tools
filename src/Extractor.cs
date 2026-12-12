using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

class Program
{
    static Form mainForm;
    static Button btnOpen;
    static Button btnPaste;
    static Button btnGenerate;
    static TextBox txtInput;
    static TextBox txtLog;
    static JavaScriptSerializer json = new JavaScriptSerializer();
    static bool busy = false;

    [STAThread]
    static void Main(string[] args)
    {
        try { Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); } catch { }

        Color colPrimary = Color.FromArgb(139, 26, 43);
        Color colPrimaryHover = Color.FromArgb(178, 48, 70);
        Color colBg = Color.FromArgb(250, 246, 242);
        Color colText = Color.FromArgb(58, 46, 46);
        Color colSubtle = Color.FromArgb(150, 136, 132);
        Color colBorder = Color.FromArgb(226, 216, 210);

        mainForm = new Form();
        mainForm.Text = "\u63d0\u53d6\u6d4f\u89c8\u5668 Cookie";
        mainForm.StartPosition = FormStartPosition.CenterScreen;
        mainForm.ClientSize = new Size(800, 560);
        mainForm.Font = new Font("Microsoft YaHei", 9F);
        mainForm.FormBorderStyle = FormBorderStyle.FixedSingle;
        mainForm.MaximizeBox = false;
        mainForm.BackColor = colBg;

        try
        {
            var asmIco = System.Reflection.Assembly.GetExecutingAssembly();
            var sIco = asmIco.GetManifestResourceStream("app.ico");
            if (sIco != null) { using (sIco) { mainForm.Icon = new Icon(sIco); } }
        }
        catch { }

        var picBg = new PictureBox();
        picBg.SetBounds(0, 0, 340, 560);
        picBg.SizeMode = PictureBoxSizeMode.Zoom;
        picBg.BackColor = Color.White;
        try
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            var s = asm.GetManifestResourceStream("image_bg.jpg");
            if (s != null) { using (s) { picBg.Image = Image.FromStream(s); } }
        }
        catch { }
        mainForm.Controls.Add(picBg);
        int x = 365;
        int w = 410;

        var lblTitle = new Label();
        lblTitle.Text = "\u63d0\u53d6\u6d4f\u89c8\u5668 Cookie";
        lblTitle.Font = new Font("Microsoft YaHei", 18F, FontStyle.Bold);
        lblTitle.ForeColor = colPrimary;
        lblTitle.SetBounds(x, 22, w, 40);
        mainForm.Controls.Add(lblTitle);

        var lblSub = new Label();
        lblSub.Text = "F12 \u624b\u52a8\u590d\u5236 \u00b7 \u81ea\u52a8\u89e3\u6790\u4fdd\u5b58";
        lblSub.ForeColor = colSubtle;
        lblSub.SetBounds(x, 64, w, 20);
        mainForm.Controls.Add(lblSub);

        var line = new Panel();
        line.SetBounds(x, 90, w, 1);
        line.BackColor = colBorder;
        mainForm.Controls.Add(line);

        var lblSteps = new Label();
        lblSteps.Text =
            "\u6b65\u9aa4\uff1a\r\n" +
            "1. \u70b9\u300c\u6253\u5f00 B \u7ad9\u300d\uff0c\u786e\u8ba4\u5df2\u767b\u5f55\r\n" +
            "2. \u6309 F12 \u2192 \u5207\u5230\u300c\u5e94\u7528 / Application\u300d\r\n" +
            "3. \u5de6\u4fa7 Cookies \u4e0b\u70b9\u5f00\u5404\u4e2a bilibili \u6761\u76ee\r\n" +
            "4. \u9010\u4e2a\u770b\uff0c\u627e\u5230\u542b SESSDATA \u7684\u90a3\u4e2a\u8868\u683c\r\n" +
            "   \uff08\u5e38\u89c1\uff1amessage.bilibili.com \u6216 .bilibili.com\uff09\r\n" +
            "5. \u70b9\u8868\u683c\u533a\u57df Ctrl+A \u5168\u9009 \u2192 Ctrl+C\r\n" +
            "6. \u56de\u6765\u70b9\u300c\u7c98\u8d34\u526a\u8d34\u677f\u300d\r\n" +
            "7. \u70b9\u300c\u751f\u6210\u5e76\u9a8c\u8bc1\u300d\r\n" +
            "\u5907\u9009\uff1a\u82e5\u90fd\u627e\u4e0d\u5230\uff0c\u7528 Network \u9762\u677f\uff08F5 \u5237\u65b0 \u2192 \u8bf7\u6c42\u6807\u5934 Cookie \u6574\u884c\uff09";        lblSteps.Font = new Font("Microsoft YaHei", 8.5F);
        lblSteps.ForeColor = colText;
        lblSteps.SetBounds(x, 100, w, 152);
        mainForm.Controls.Add(lblSteps);
        btnOpen = new Button();
        btnOpen.Text = "\u2460 \u6253\u5f00 B \u7ad9";
        btnOpen.Font = new Font("Microsoft YaHei", 9.5F, FontStyle.Bold);
        btnOpen.SetBounds(x, 260, 196, 34);
        btnOpen.BackColor = colPrimary;
        btnOpen.ForeColor = Color.White;
        btnOpen.FlatStyle = FlatStyle.Flat;
        btnOpen.FlatAppearance.BorderSize = 0;
        btnOpen.Cursor = Cursors.Hand;
        btnOpen.Click += delegate { OpenBilibili(); };
        mainForm.Controls.Add(btnOpen);

        btnPaste = new Button();
        btnPaste.Text = "\u2461 \u7c98\u8d34\u526a\u8d34\u677f";
        btnPaste.Font = new Font("Microsoft YaHei", 9.5F, FontStyle.Bold);
        btnPaste.SetBounds(x + 214, 260, 196, 34);
        btnPaste.BackColor = Color.White;
        btnPaste.ForeColor = colPrimary;
        btnPaste.FlatStyle = FlatStyle.Flat;
        btnPaste.FlatAppearance.BorderColor = colBorder;
        btnPaste.Cursor = Cursors.Hand;
        btnPaste.Click += delegate { PasteFromClipboard(); };
        mainForm.Controls.Add(btnPaste);

        var lblInput = new Label();
        lblInput.Text = "\u7c98\u8d34\u7684 Cookie \u5185\u5bb9\uff1a";
        lblInput.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);
        lblInput.ForeColor = colText;
        lblInput.SetBounds(x, 302, 300, 18);
        mainForm.Controls.Add(lblInput);

        txtInput = new TextBox();
        txtInput.Multiline = true;
        txtInput.ScrollBars = ScrollBars.Both;
        txtInput.WordWrap = false;
        txtInput.SetBounds(x, 322, w, 72);
        txtInput.Font = new Font("Consolas", 8.5F);
        txtInput.BackColor = Color.White;
        txtInput.BorderStyle = BorderStyle.FixedSingle;
        mainForm.Controls.Add(txtInput);
        btnGenerate = new Button();
        btnGenerate.Text = "\u2462 \u751f\u6210\u5e76\u9a8c\u8bc1";
        btnGenerate.Font = new Font("Microsoft YaHei", 11F, FontStyle.Bold);
        btnGenerate.SetBounds(x, 402, w, 44);
        btnGenerate.BackColor = colPrimary;
        btnGenerate.ForeColor = Color.White;
        btnGenerate.FlatStyle = FlatStyle.Flat;
        btnGenerate.FlatAppearance.BorderSize = 0;
        btnGenerate.Cursor = Cursors.Hand;
        btnGenerate.Click += delegate { StartGenerate(); };
        btnGenerate.MouseEnter += delegate { btnGenerate.BackColor = colPrimaryHover; };
        btnGenerate.MouseLeave += delegate { btnGenerate.BackColor = colPrimary; };
        mainForm.Controls.Add(btnGenerate);

        var lblLog = new Label();
        lblLog.Text = "\u8fd0\u884c\u65e5\u5fd7";
        lblLog.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);
        lblLog.ForeColor = colText;
        lblLog.SetBounds(x, 452, 200, 18);
        mainForm.Controls.Add(lblLog);

        txtLog = new TextBox();
        txtLog.Multiline = true;
        txtLog.ReadOnly = true;
        txtLog.ScrollBars = ScrollBars.Vertical;
        txtLog.SetBounds(x, 470, w, 72);
        txtLog.Font = new Font("SimSun", 9F);
        txtLog.BackColor = Color.White;
        txtLog.ForeColor = colText;
        txtLog.BorderStyle = BorderStyle.FixedSingle;
        mainForm.Controls.Add(txtLog);

        Log("\u5c31\u7eea\u3002\u8bf7\u6309\u6b65\u9aa4\u64cd\u4f5c\u3002");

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

    static void SetBusy(bool b)
    {
        if (btnGenerate.InvokeRequired)
        {
            btnGenerate.Invoke(new Action(delegate { SetBusy(b); }));
            return;
        }
        busy = b;
        btnGenerate.Enabled = !b;
        btnGenerate.Text = b ? "\u6b63\u5728\u5904\u7406..." : "\u2462 \u751f\u6210\u5e76\u9a8c\u8bc1";
    }

    static string GetCkDir()
    {
        string d = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ck");
        if (!Directory.Exists(d)) Directory.CreateDirectory(d);
        return d;
    }

    static void OpenBilibili()
    {
        try
        {
            Process.Start(new ProcessStartInfo("https://www.bilibili.com") { UseShellExecute = true });
            Log("\u5df2\u6253\u5f00 B \u7ad9\uff0c\u8bf7\u5728\u6d4f\u89c8\u5668\u4e2d\u6309 F12 \u64cd\u4f5c\u3002");
        }
        catch (Exception ex) { Log("\u6253\u5f00\u5931\u8d25: " + ex.Message); }
    }

    static void PasteFromClipboard()
    {
        try
        {
            if (Clipboard.ContainsText())
            {
                txtInput.Text = Clipboard.GetText();
                Log("\u5df2\u7c98\u8d34 " + txtInput.Text.Length + " \u4e2a\u5b57\u7b26\u3002");
            }
            else Log("\u526a\u8d34\u677f\u4e2d\u6ca1\u6709\u6587\u672c\u3002");
        }
        catch (Exception ex) { Log("\u7c98\u8d34\u5931\u8d25: " + ex.Message); }
    }

    static void StartGenerate()
    {
        if (busy) return;
        string raw = (txtInput.Text ?? "").Trim();
        if (raw.Length == 0) { Log("\u8bf7\u5148\u7c98\u8d34 Cookie \u5185\u5bb9\u3002"); return; }
        SetBusy(true);
        Thread t = new Thread(delegate() { RunGenerate(raw); });
        t.IsBackground = true;
        t.Start();
    }
    static List<string[]> ParseInput(string raw)
    {
        var result = new List<string[]>();
        var seen = new HashSet<string>();

        // 1) F12 \u8868\u683c\u683c\u5f0f\uff1a\u6bcf\u884c Name<TAB>Value<TAB>Domain<TAB>Path...
        if (raw.IndexOf('\t') >= 0)
        {
            foreach (var line in raw.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var cols = line.Split('\t');
                if (cols.Length < 4) continue;
                string name = cols[0].Trim();
                string value = cols[1].Trim();
                string dom = cols[2].Trim();
                string pth = cols[3].Trim();
                if (name.Length == 0 || name == "Name") continue;
                if (dom.IndexOf("bilibili", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (pth.Length == 0) pth = "/";
                string key = dom + "|" + pth + "|" + name;
                if (seen.Add(key)) result.Add(new string[] { dom, pth, name, value });
            }
            if (result.Count > 0) return result;
        }

        // 2) name=value; name2=value2 \u683c\u5f0f
        string s2 = raw.Trim();
        if (s2.StartsWith("Cookie:", StringComparison.OrdinalIgnoreCase)) s2 = s2.Substring(7).Trim();
        // \u82e5\u591a\u884c\uff0c\u53d6\u542b SESSDATA \u7684\u90a3\u884c
        if (s2.IndexOf('\n') >= 0)
        {
            string best = null;
            foreach (var l in s2.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (l.IndexOf("SESSDATA", StringComparison.OrdinalIgnoreCase) >= 0) { best = l; break; }
            }
            if (best != null) s2 = best;
            else s2 = s2.Replace("\r", " ").Replace("\n", " ");
        }

        foreach (var seg in s2.Split(';'))
        {
            var seg2 = seg.Trim();
            if (seg2.Length == 0) continue;
            int eq = seg2.IndexOf('=');
            if (eq <= 0) continue;
            string n = seg2.Substring(0, eq).Trim();
            string v = seg2.Substring(eq + 1).Trim();
            if (n.Length == 0) continue;
            if (seen.Add(n)) result.Add(new string[] { ".bilibili.com", "/", n, v });
        }
        return result;
    }

    static void RunGenerate(string raw)
    {
        try
        {
            Log("\u6b63\u5728\u89e3\u6790 Cookie...");
            var list = ParseInput(raw);
            if (list.Count == 0) { Log("\u9519\u8bef\uff1a\u672a\u8bc6\u522b\u5230\u6709\u6548 Cookie\u3002"); return; }
            Log("\u89e3\u6790\u5230 " + list.Count + " \u6761 Cookie");
            var names = new List<string>();
            foreach (var c in list) names.Add(c[2]);
            Log("  \u5b57\u6bb5: " + string.Join(", ", names.ToArray()));

            string sessdata = null, biliJct = null;
            foreach (var c in list)
            {
                if (c[2] == "SESSDATA") sessdata = c[3];
                if (c[2] == "bili_jct") biliJct = c[3];
            }
            if (sessdata == null)
            {
                Log("\u9519\u8bef\uff1a\u7f3a\u5c11 SESSDATA\u3002");
                Log("\u63d0\u793a\uff1aSESSDATA \u662f httpOnly \u7684\uff0c\u8bf7\u6539\u7528 Network(\u7f51\u7edc) \u9762\u677f\uff1a");
                Log("  F12 \u2192 Network \u2192 F5 \u5237\u65b0 \u2192 \u70b9\u4efb\u610f bilibili \u8bf7\u6c42");
                Log("  \u2192 Headers \u2192 Request Headers \u2192 \u590d\u5236 Cookie: \u6574\u884c");
                return;
            }

            Log("\u6b63\u5728\u9a8c\u8bc1\u767b\u5f55\u6001...");
            string uname = GetUserName(sessdata, biliJct);
            if (string.IsNullOrEmpty(uname)) { Log("\u9519\u8bef\uff1aCookie \u65e0\u6548\u6216\u5df2\u8fc7\u671f\u3002"); return; }
            Log("\u2705 \u9a8c\u8bc1\u6210\u529f\uff0c\u8d26\u53f7: " + uname);

            SaveToCk(uname, list);
        }
        catch (Exception ex) { Log("\u5f02\u5e38: " + ex.Message); }
        finally { SetBusy(false); }
    }

    static string GetUserName(string sessdata, string biliJct)
    {
        try
        {
            var req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("https://api.bilibili.com/x/web-interface/nav");
            req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";
            req.Referer = "https://www.bilibili.com/";
            string ckStr = "SESSDATA=" + sessdata;
            if (!string.IsNullOrEmpty(biliJct)) ckStr += "; bili_jct=" + biliJct;
            req.Headers.Add("Cookie", ckStr);
            req.Timeout = 8000;
            req.Proxy = null;
            using (var resp = (System.Net.HttpWebResponse)req.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                string str = sr.ReadToEnd();
                var dict = json.DeserializeObject(str) as Dictionary<string, object>;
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

    static void SaveToCk(string uname, List<string[]> cookies)
    {
        string ckDir = GetCkDir();
        string safeName = string.Join("_", uname.Split(Path.GetInvalidFileNameChars()));
        string path = Path.Combine(ckDir, safeName + ".txt");
        var lines = new List<string>();
        lines.Add("# Bilibili cookies extracted at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        lines.Add("# format: domain|path|name=value");

        string[] keyOrder = new string[] {
            "SESSDATA","DedeUserID","DedeUserID__ckMd5","sid",
            "buvid3","buvid4","buvid_fp","b_nut","_uuid",
            "bili_ticket","bili_ticket_expires","rpdid","b_lsid",
            "user_site","home_feed_column","browser_resolution",
            "bmg_af_switch","bmg_af_sc","bmg_src_def_domain","DATE"
        };

        var best = new Dictionary<string, string[]>();
        foreach (var c in cookies)
        {
            string nm = c[2];
            if (!best.ContainsKey(nm)) { best[nm] = c; continue; }
            if (best[nm][0] != ".bilibili.com" && c[0] == ".bilibili.com") best[nm] = c;
        }

        int written = 0;
        foreach (var k in keyOrder)
        {
            if (!best.ContainsKey(k)) continue;
            var c = best[k];
            string dom = string.IsNullOrEmpty(c[0]) ? ".bilibili.com" : c[0];
            string pth = string.IsNullOrEmpty(c[1]) ? "/" : c[1];
            lines.Add(dom + "|" + pth + "|" + k + "=" + c[3]);
            written++;
        }

        try
        {
            File.WriteAllLines(path, lines.ToArray(), new UTF8Encoding(false));
            Log("\u2705 \u5df2\u4fdd\u5b58: ck\\" + safeName + ".txt\uff08" + written + " \u6761\uff09");
            Log("\u73b0\u5728\u53ef\u6253\u5f00 \u767b\u5f55B\u7ad9.exe \u4f7f\u7528\u8be5\u8d26\u53f7\u3002");
        }
        catch (Exception ex) { Log("\u4fdd\u5b58\u5931\u8d25: " + ex.Message); }
    }
}