using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Text.RegularExpressions;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Security;

class Mail {
    public volatile string Status = "Connecting...";
    public Action<string,string> Received;
    public Action Connected, Rejected;
    public CancellationTokenSource Stop = new CancellationTokenSource();
    uint next, validity;
    public void Watch(string address, string password) {
        var token = Stop.Token;
        int delay = 2;
        while (!token.IsCancellationRequested) {
            try {
                using (var client = new ImapClient()) {
                    client.Timeout = 30000;
                    client.Connect("imap.gmail.com", 993, SecureSocketOptions.SslOnConnect, token);
                    client.AuthenticationMechanisms.Remove("XOAUTH2");
                    client.Authenticate(address, password, token);
                    var box = client.Inbox;
                    box.Open(FolderAccess.ReadOnly, token);
                    if (next == 0 || validity != box.UidValidity) {
                        validity = box.UidValidity;
                        next = box.UidNext.Value.Id;
                    }
                    delay = 2;
                    Status = "Listening for new Gmail messages";
                    Connected();
                    bool changed = true;
                    CancellationTokenSource idle = null;
                    box.CountChanged += delegate { changed = true; if (idle != null) idle.Cancel(); };
                    while (!token.IsCancellationRequested) {
                        if (changed) {
                            changed = false;
                            Check(box, token);
                            continue;
                        }
                        using (var done = CancellationTokenSource.CreateLinkedTokenSource(token)) {
                            done.CancelAfter(TimeSpan.FromMinutes(9));
                            idle = done;
                            try { client.Idle(done.Token); }
                            finally { idle = null; }
                        }
                        changed = true;
                    }
                }
            } catch (MailKit.Security.AuthenticationException) {
                Status = "Gmail rejected the login. Check your app password.";
                Rejected();
                return;
            } catch (Exception ex) {
                if (token.IsCancellationRequested) return;
                Status = "Retrying in " + delay + "s (" + ex.GetType().Name + ")";
                token.WaitHandle.WaitOne(delay * 1000);
                delay = Math.Min(delay * 2, 120);
            }
        }
    }

    void Check(IMailFolder box, CancellationToken token) {
        var range = new UniqueIdRange(new UniqueId(next), UniqueId.MaxValue);
        var items = box.Fetch(range, MessageSummaryItems.UniqueId | MessageSummaryItems.InternalDate |
            MessageSummaryItems.Envelope | MessageSummaryItems.BodyStructure, token);
        foreach (var item in items.OrderBy(x => x.UniqueId.Id)) {
            if (!item.UniqueId.IsValid || item.UniqueId.Id < next) continue;
            if (item.InternalDate >= DateTimeOffset.UtcNow.AddMinutes(-2) && item.Envelope != null) {
                string subject = item.Envelope.Subject ?? "";
                string code = Detector.Find(subject, "");
                var part = item.TextBody ?? item.HtmlBody;
                if (code == null && part != null && part.Octets <= 262144) {
                    using (var entity = box.GetBodyPart(item.UniqueId, part, token)) {
                        var text = entity as MimeKit.TextPart;
                        if (text != null) {
                            string body = text.Text;
                            if (text.IsHtml) body = Html(body);
                            code = Detector.Find(subject, body.Substring(0, Math.Min(4000, body.Length)));
                        }
                    }
                }
                if (code != null) {
                    var from = item.Envelope.From.Mailboxes.FirstOrDefault();
                    Received(code, from == null ? "Gmail" : from.Domain);
                }
            }
            next = item.UniqueId.Id + 1;
        }
    }
    public static string Html(string html) {
        html = Regex.Replace(html, @"(?is)<(style|script)\b[^>]*>.*?</\1>", " ");
        return WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]*>", " ")).Replace('\u200b',' ');
    }
}
