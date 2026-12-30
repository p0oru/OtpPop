using System;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

class App : Form {
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OtpPop");
    static readonly string FileName = Path.Combine(Folder,"account.bin");
    readonly TextBox address = new TextBox(), password = new TextBox { UseSystemPasswordChar=true, MaxLength=32 };
    readonly Label status = new Label();
    readonly Popup popup = new Popup();
    readonly CheckBox startup = new CheckBox {Text="Start automatically when I sign in"};
    Mail mail;
    bool saved;
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args) {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        bool first;
        using (var signal = new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\OtpPop.Settings",out first)) {
            bool quiet = Array.IndexOf(args,"--startup") >= 0;
            if (!first) { if (!quiet) signal.Set(); return; }
            var app = new App();
            var listener = ThreadPool.RegisterWaitForSingleObject(signal,delegate {
                app.BeginInvoke((Action)app.Settings);
            },null,-1,false);
            if (!quiet || !app.saved) app.Settings();
            Application.Run();
            listener.Unregister(null);
        }
    }
    void Settings() { Show(); WindowState=FormWindowState.Normal; Activate(); }
    void AddControl(Control c,int x,int y,int w,int h) {
        c.SetBounds(x,y,w,h);
        Controls.Add(c);
    }
    void ButtonAt(string name,int x,int y,int w,Action action) {
        var b = new Button { Text=name };
        b.Click += delegate { action(); };
        AddControl(b,x,y,w,34);
    }
    App() {
        Text = "OtpPop";
        Font = new Font("Segoe UI",10);
        ClientSize = new Size(434,400);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AddControl(new Label { Text="Gmail address" },22,18,380,24);
        AddControl(address,22,43,390,28);
        AddControl(new Label { Text="Google app password (16 characters)" },22,84,380,24);
        AddControl(password,22,110,390,28);
        ButtonAt("Get app password",22,150,164,delegate {
            System.Diagnostics.Process.Start("https://myaccount.google.com/apppasswords");
        });
        ButtonAt("Connect",298,150,114,Connect);
        AddControl(startup,22,196,390,28);
        AddControl(status,22,232,390,47);
        AddControl(new Label { Text="Close this window to keep listening. Open OtpPop again to change settings." },22,280,390,46);
        ButtonAt("Disconnect",22,344,112,Disconnect);
        ButtonAt("Quit",188,344,104,Quit);
        ButtonAt("Hide",308,344,104,delegate { if (mail == null) Quit(); else Hide(); });
        var handle = Handle;
        status.Text = "Connect Gmail to start listening.";
        startup.Checked = true;
        if (File.Exists(FileName)) {
            try {
                var parts = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(FileName),null,DataProtectionScope.CurrentUser)).Split('\n');
                address.Text = parts[0];
                saved = true;
                startup.Checked = Registry.GetValue(@"HKEY_CURRENT_USER\"+RunKey,"OtpPop",null)!=null;
                Start(parts[0],parts[1],false);
            } catch { saved=false; status.Text="Could not open the saved account. Connect again."; }
        }
        startup.CheckedChanged += delegate { if (saved) UpdateStartup(); };
        SystemEvents.SessionSwitch += SessionChanged;
        var timer = new System.Windows.Forms.Timer {Interval=1000};
        timer.Tick += delegate {
            if (mail == null) return;
            status.Text = mail.Status;

        };
        VisibleChanged += delegate { timer.Enabled = Visible; };
        FormClosing += delegate(object s, FormClosingEventArgs e) {
            if (e.CloseReason == CloseReason.UserClosing) {
                e.Cancel = true;
                if (mail == null) Quit(); else Hide();
            }
        };
    }
    void SessionChanged(object s,SessionSwitchEventArgs e) {
        if (e.Reason==SessionSwitchReason.SessionLock || e.Reason==SessionSwitchReason.RemoteDisconnect)
            BeginInvoke((Action)delegate { popup.Dismiss(); popup.ClearCode(); });
    }
    void UpdateStartup() {
        using (var key = Registry.CurrentUser.CreateSubKey(RunKey)) {
            if (startup.Checked && saved) key.SetValue("OtpPop","\""+Application.ExecutablePath+"\" --startup");
            else key.DeleteValue("OtpPop",false);
        }
    }
    void Stop() { if (mail != null) mail.Stop.Cancel(); mail=null; popup.Dismiss(); popup.ClearCode(); }
    void Quit() { Stop(); SystemEvents.SessionSwitch -= SessionChanged; Application.ExitThread(); }
    void Disconnect() {
        Stop();
        saved=false;
        UpdateStartup();
        File.Delete(FileName);
        address.Clear();
        password.Clear();
        status.Text="Disconnected. Revoke the app password in Google too.";
    }
    void Connect() {
        string user=address.Text.Trim(), secret=password.Text.Replace(" ","");
        if (!user.EndsWith("@gmail.com",StringComparison.OrdinalIgnoreCase) || secret.Length!=16) {
            MessageBox.Show("Enter a Gmail address and a 16-character app password."); return;
        }
        password.Clear();
        Start(user,secret,true);
    }
    void Start(string user,string secret,bool save) {
        Stop();
        var worker = mail = new Mail();
        status.Text=worker.Status;
        worker.Rejected = delegate {
            BeginInvoke((Action)delegate {
                if (worker!=mail) return;
                status.Text=worker.Status;
                Stop();
                Settings();
            });
        };
        worker.Received = delegate(string code,string domain) {
            BeginInvoke((Action)delegate { if (worker==mail) popup.Notify(code,domain); });
        };
        worker.Connected = delegate {
            BeginInvoke((Action)delegate {
                if (worker!=mail || !save) return;
                try {
                    Directory.CreateDirectory(Folder);
                    File.WriteAllBytes(FileName,ProtectedData.Protect(Encoding.UTF8.GetBytes(user+"\n"+secret),null,DataProtectionScope.CurrentUser));
                    saved=true;
                    UpdateStartup();
                    save=false;
                    status.Text=worker.Status;
                } catch { Stop(); status.Text="Couldn't save settings. Check folder and startup permissions."; Settings(); }
            });
        };
        new Thread(new ThreadStart(delegate {worker.Watch(user,secret);})) {IsBackground=true}.Start();
    }
}
