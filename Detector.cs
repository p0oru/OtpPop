using System;
using System.Text.RegularExpressions;

static class Detector {
    const string Cue = @"(?:otp|2fa|mfa|one[ -]?time(?: use)? (?:password|code|pin|passcode)|passcode|(?:verification|security|login|log[ -]?in|sign[ -]?in|authentication|confirmation|access|password reset|two[ -]factor|verify|email) (?:code|pin)|(?:your|the) (?:[\w.-]+ ){0,3}code)";
    const string Token = @"(?<![\w-])(?<value>\d{3}[ -]\d{3}|\d{4,8}|(?=[A-Z0-9]{5,10}\b)(?=[A-Z0-9]*\d)[A-Z0-9]{5,10})(?![\w-])";
    const string Link = @"[\s:.,#=()\-]*(?:(?i:is|was|below|here|to log in|to sign in|for your account)\b[\s:.,#=()\-]*)?";
    static readonly Regex Forward = new Regex(@"(?i:\b"+Cue+@"\b)"+Link+Token);
    static readonly Regex Reverse = new Regex(Token+@"(?i:\s+is\s+(?:your |the )?(?:[\w.-]+ ){0,3}?"+Cue+@"\b)");
    static readonly Regex Context = new Regex(@"(?i)\b"+Cue+@"\b");
    public static string Find(string subject, string body) {
        string all = Regex.Replace(subject+"\n"+body, @"https?://\S+", " ");
        all = Regex.Replace(all, @"\s+", " ");
        if (Regex.IsMatch(all, @"(?i)\b(?:discount|coupon|promo|referral|tracking|postal|zip|gift|invitation) code\b") && !Regex.IsMatch(all,@"(?i)\b(?:otp|verification|one.time|authentication|sign.in|security code)\b")) return null;
        if (Regex.IsMatch(all, @"\b\d{4,8}\s+(?:or|and)\s+\d{4,8}\b")) return null;
        Match m = Forward.Match(all);
        if (!m.Success) m = Reverse.Match(all);
        if (m.Success) return Regex.Replace(m.Groups["value"].Value, "[ -]", "");
        if (Context.IsMatch(subject)) {
            MatchCollection numbers = Regex.Matches(all, @"(?<![\w-])\d{6}(?![\w-])");
            if (numbers.Count == 1) return numbers[0].Value;
        }
        return null;
    }
}
