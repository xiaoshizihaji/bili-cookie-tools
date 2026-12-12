using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

class ToolMain
{
    static Form form;
    static ListBox lstFiles;
    static ComboBox cmbDrives;
    static Button btnEncrypt;
    static TextBox txtLog;
    static TextBox txtPwd;

    [STAThread]
    static void Main()
    {
        try { Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); } catch { }

        form = new Form();
        form.Text = "Cookie \u52a0\u5bc6\u5de5\u5177";
        form.StartPosition = FormStartPosition.CenterScreen;
        form.ClientSize = new Size(520, 500);
        form.Font = new Font("Microsoft YaHei", 9F);
        form.FormBorderStyle = FormBorderStyle.FixedSingle;
        form.MaximizeBox = false;

        var lbl1 = new Label();
        lbl1.Text = "\u6e90\u6587\u4ef6\uff08ck \u76ee\u5f55\uff09\uff1a";
        lbl1.SetBounds(15, 12, 300, 20);
        form.Controls.Add(lbl1);

        lstFiles = new ListBox();
        lstFiles.SetBounds(15, 36, 490, 130);
        lstFiles.SelectionMode = SelectionMode.MultiExtended;
        form.Controls.Add(lstFiles);

        var lbl2 = new Label();
        lbl2.Text = "\u76ee\u6807 U \u76d8\uff1a";
        lbl2.SetBounds(15, 178, 100, 20);
        form.Controls.Add(lbl2);

        cmbDrives = new ComboBox();
        cmbDrives.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbDrives.SetBounds(120, 176, 200, 26);
        form.Controls.Add(cmbDrives);

        var lblPwd = new Label();
        lblPwd.Text = "\u5bc6\u7801\uff1a";
        lblPwd.SetBounds(15, 214, 100, 20);
        form.Controls.Add(lblPwd);

        txtPwd = new TextBox();
        txtPwd.SetBounds(120, 212, 160, 26);
        txtPwd.UseSystemPasswordChar = true;
        form.Controls.Add(txtPwd);

        var lblPwdTip = new Label();
        lblPwdTip.Text = "\u5bc6\u7801\u7528\u4e8e\u89e3\u5f00 cookie";
        lblPwdTip.ForeColor = Color.Gray;
        lblPwdTip.SetBounds(288, 214, 230, 20);
        form.Controls.Add(lblPwdTip);

        btnEncrypt = new Button();
        btnEncrypt.Text = "\u52a0\u5bc6\u5e76\u590d\u5236\u5230 U \u76d8\uff08\u65b0\u683c\u5f0f BKC3\uff09";
        btnEncrypt.Font = new Font("Microsoft YaHei", 10F, FontStyle.Bold);
        btnEncrypt.SetBounds(15, 258, 490, 42);
        btnEncrypt.Click += delegate { DoEncrypt(); };
        form.Controls.Add(btnEncrypt);

        var lbl3 = new Label();
        lbl3.Text = "\u65e5\u5fd7\uff1a";
        lbl3.SetBounds(15, 308, 100, 20);
        form.Controls.Add(lbl3);

        txtLog = new TextBox();
        txtLog.Multiline = true;
        txtLog.ReadOnly = true;
        txtLog.ScrollBars = ScrollBars.Vertical;
        txtLog.SetBounds(15, 330, 490, 160);
        txtLog.Font = new Font("SimSun", 9F);
        form.Controls.Add(txtLog);

        Reload();
        Application.Run(form);
    }

    static void Log(string s)
    {
        if (txtLog.InvokeRequired) { txtLog.Invoke(new Action(delegate { Log(s); })); return; }
        txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s + "\r\n");
    }

    static string GetCkDir()
    {
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ck");
    }

    static void Reload()
    {
        lstFiles.Items.Clear();
        cmbDrives.Items.Clear();
        try
        {
            string ck = GetCkDir();
            if (Directory.Exists(ck))
            {
                string[] files = Directory.GetFiles(ck, "*.txt");
                Array.Sort(files);
                foreach (var f in files) lstFiles.Items.Add(Path.GetFileName(f));
            }
            foreach (var d in CookieVaultDrives.ListRemovable())
            {
                cmbDrives.Items.Add(d);
            }
            if (cmbDrives.Items.Count > 0) cmbDrives.SelectedIndex = 0;
            Log("\u6e90\u6587\u4ef6 " + lstFiles.Items.Count + " \u4e2a\uff0c\u53ef\u79fb\u52a8\u78c1\u76d8 " + cmbDrives.Items.Count + " \u4e2a");
        }
        catch (Exception ex) { Log("\u52a0\u8f7d\u5931\u8d25: " + ex.Message); }
    }
    static void DoEncrypt()
    {
        if (lstFiles.SelectedItems.Count == 0) { Log("\u8bf7\u5148\u9009\u62e9\u6587\u4ef6"); return; }
        if (cmbDrives.SelectedItem == null) { Log("\u672a\u68c0\u6d4b\u5230\u53ef\u79fb\u52a8\u78c1\u76d8"); return; }
        string pwd = txtPwd.Text;
        if (string.IsNullOrEmpty(pwd)) { Log("\u8bf7\u5148\u8bbe\u7f6e\u5bc6\u7801\uff08\u4e0d\u80fd\u4e3a\u7a7a\uff09"); return; }
        if (pwd.Length < 4) { Log("\u5bc6\u7801\u81f3\u5c11 4 \u4f4d"); return; }

        string drive = cmbDrives.SelectedItem.ToString();
        string ck = GetCkDir();
        string dest = Path.Combine(drive, "ck");
        try { Directory.CreateDirectory(dest); }
        catch (Exception ex) { Log("\u521b\u5efa\u76ee\u6807\u76ee\u5f55\u5931\u8d25: " + ex.Message); return; }

        int ok = 0, fail = 0;
        uint serial = 0;
        foreach (var item in lstFiles.SelectedItems)
        {
            string name = item.ToString();
            string srcPath = Path.Combine(ck, name);
            try
            {
                byte[] raw = File.ReadAllBytes(srcPath);
                if (CookieVault.IsEncrypted(raw) || CookieVaultV2.IsEncrypted(raw) || CookieVaultV3.IsEncrypted(raw)) { Log("  \u8df3\u8fc7\uff08\u5df2\u52a0\u5bc6\uff09: " + name); continue; }
                byte[] enc = CookieVaultV3.EncryptWithDriveAndPassword(raw, drive, pwd, out serial);
                if (enc == null) { Log("  \u5931\u8d25\uff1a" + name); fail++; continue; }
                File.WriteAllBytes(Path.Combine(dest, name), enc);
                Log("  \u2705 " + name + " \u2192 " + drive + "ck\\" + name);
                ok++;
            }
            catch (Exception ex) { Log("  \u5f02\u5e38\uff1a" + name + " " + ex.Message); fail++; }
        }
        Log("\u5b8c\u6210\uff1a\u6210\u529f " + ok + " \uff0c\u5931\u8d25 " + fail + "\uff0c\u7ed1\u5b9a\u5e8f\u5217\u53f7 " + serial.ToString("X8") + "\uff08\u5df2\u8bbe\u5bc6\u7801\uff09");
    }
}