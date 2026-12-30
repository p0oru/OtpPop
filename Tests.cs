using System;
using MailKit.Net.Imap;
using MailKit.Security;
using System.Windows.Forms;
class Tests {
    static void Check(string subject,string body,string expected) {
        if (Detector.Find(subject,body)!=expected) throw new Exception("Failed: "+subject+" / "+body);
    }
    [STAThread]
    static void Main(string[] args) {
        Check("Your verification code is 042531","","042531");
        Check("Code","123456 is your login code","123456");
        Check("Your GitHub code: 134-345","","134345");
        Check("","OTP: 3456","3456");
        Check("","Your passcode is A2B4C6","A2B4C6");
        Check("","Your security code:"+Mail.Html("<b>087932</b>"),"087932");
        Check("","Order 123456",null);
        Check("Your discount code is 123456","",null);
        Check("","OTP: https://example.com/123456",null);
        Check("Your verification code","123456 or 234567",null);
        Check("","Password reset code: 43210987","43210987");
        Check("Your verification code","Use 123456 to continue","123456");
        Console.WriteLine("12 detector tests passed");
        using (var popup = new Popup()) {
            var h = popup.Handle;
            if (popup.ShowInTaskbar || popup.Visible) throw new Exception("Unexpected window");
            Console.WriteLine("Popup initialized");
        }
        if (Array.IndexOf(args,"--network")>=0) {
            using (var c = new ImapClient()) {
                c.Connect("imap.gmail.com",993,SecureSocketOptions.SslOnConnect);
                Console.WriteLine("TLS connection: "+c.IsSecure);
                c.Disconnect(true);
            }
        }
    }
}
