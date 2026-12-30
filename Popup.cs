using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Popup : Form {
    [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr owner);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [DllImport("user32.dll")] static extern bool EmptyClipboard();
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint format, IntPtr data);
    [DllImport("user32.dll")] static extern uint RegisterClipboardFormat(string name);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint flags, UIntPtr size);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr handle);
    [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr handle);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr handle);
    [DllImport("user32.dll")] static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desk);
    static bool Available() {
        var d = OpenInputDesktop(0,false,256);
        if (d == IntPtr.Zero) return false;
        CloseDesktop(d);
        return true;
    }
    static bool Put(uint format, byte[] data) {
        IntPtr h = GlobalAlloc(0x42, (UIntPtr)data.Length);
        if (h == IntPtr.Zero) return false;
        IntPtr p = GlobalLock(h);
        if (p != IntPtr.Zero) {
            Marshal.Copy(data,0,p,data.Length);
            GlobalUnlock(h);
            if (SetClipboardData(format,h) != IntPtr.Zero) return true;
        }
        GlobalFree(h);
        return false;
    }
    uint sequence;
    readonly Timer hide = new Timer {Interval=15000}, expire = new Timer {Interval=60000};
    readonly Label sender = new Label(), digits = new Label(), hint = new Label();
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { var cp = base.CreateParams; cp.ExStyle |= 0x08000080; return cp; }
    }
    public Popup() {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(23,31,43);
        ForeColor = Color.White;
        ClientSize = new Size(324,128);
        sender.SetBounds(18,12,260,23);
        sender.AutoEllipsis = true;
        digits.SetBounds(16,34,300,52);
        hint.SetBounds(20,93,295,26);
        hint.ForeColor = Color.FromArgb(121,232,196);
        var close = new Label { Text="×", Left=292, Top=8, Width=30, Cursor=Cursors.Hand };
        close.Click += delegate { Dismiss(); };
        foreach (var label in new[]{sender,digits,hint,close}) {
            label.Font = new Font("Segoe UI", label == digits ? 30 : 14, FontStyle.Regular, GraphicsUnit.Pixel);
            Controls.Add(label);
            if (label != close) { label.Cursor = Cursors.Hand; label.Click += delegate { CopyCode(); }; }
        }
        hide.Tick += delegate { Dismiss(); };
        expire.Tick += delegate { ClearCode(); };
    }
    public void Dismiss() { hide.Stop(); Hide(); digits.Text = sender.Text = ""; }
    public void ClearCode() {
        if (sequence != 0 && !OpenClipboard(Handle)) { expire.Interval = 500; return; }
        if (sequence != 0) {
            try { if (GetClipboardSequenceNumber() == sequence) EmptyClipboard(); }
            finally { CloseClipboard(); }
        }
        sequence = 0;
        expire.Stop();
    }
    public void Notify(string code, string domain) {
        if (!Available()) return;
        sender.Text = domain;
        digits.Text = code;
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(area.Right-Width-16,area.Bottom-Height-16);
        hide.Stop();
        Show();
        CopyCode();
        hide.Start();
    }
    void CopyCode() {
        hint.Text = "Click to copy";
        if (digits.Text.Length == 0 || !Available() || !OpenClipboard(Handle)) return;
        try {
            uint marker = RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
            if (marker == 0 || !EmptyClipboard() || !Put(marker,new byte[4]) ||
                !Put(13,System.Text.Encoding.Unicode.GetBytes(digits.Text+"\0"))) return;
            sequence = GetClipboardSequenceNumber();
            expire.Stop();
            expire.Interval = 60000;
            expire.Start();
            hint.Text = "Copied   ·   Ctrl+V to paste";
        } finally { CloseClipboard(); }
    }
}
