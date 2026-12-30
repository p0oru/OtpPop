# OtpPop

OtpPop watches one personal Gmail inbox on Windows. When a new message looks like a login code, a small popup shows the code and sender domain for 15 seconds. Press Ctrl+V to paste or click the popup to copy again. The popup leaves keyboard focus in your current app.

## Setup

1. Build the app using the commands below. Keep OtpPop.exe and the DLLs together in a permanent folder.
2. Turn on [2-Step Verification](https://myaccount.google.com/signinoptions/two-step-verification) for the Gmail account you want to watch.
3. Open [Google App Passwords](https://myaccount.google.com/apppasswords), check the selected account, enter OtpPop and click Create. If the option is missing, see [Google's eligibility notes](https://support.google.com/accounts/answer/185833?hl=en).
4. Open OtpPop.exe. Enter the Gmail address and the 16-character app password. Keep your regular Google password private. Click Connect.
5. Wait for "Listening for new Gmail messages", then close the settings window. Request a fresh code from a site you use. Check the domain and code before pasting.

Startup is enabled by default after a successful connection. While listening, the app has no tray or taskbar icon. Open OtpPop.exe again for settings. Quit stops it until the next launch. Disconnect removes the local credential and startup entry. Revoke the app password on Google's App Passwords page as well. To uninstall, quit and delete the app folder and any shortcut you created.

## What the app can see

A Google app password gives broad mailbox access. OtpPop uses MailKit over TLS to open the inbox read-only and waits for IMAP IDLE notifications. It checks new message headers and, when necessary, reads text or HTML parts up to 256 KiB. It does not save messages or codes to disk. Windows DPAPI encrypts the account and app password for the current user in %LOCALAPPDATA%\OtpPop\account.bin. Other software running as that user may be able to decrypt it.

Detection uses common English phrases and numeric codes or codes with uppercase letters and digits. Some formats will be missed. Anyone who can send you email can trigger a false match. The displayed sender domain is unverified. Automatic copying replaces the current clipboard. Other apps can read it. OtpPop requests exclusion from Windows clipboard history and sync, and clears the code after 60 seconds if the clipboard has not changed.

It skips existing mail at launch, mail outside the inbox and messages older than two minutes. Codes received while the PC is locked may be skipped.

## Build and test

Run in PowerShell on 64-bit Windows with .NET Framework 4.8. The build downloads the signed NuGet CLI and restores MailKit and its dependencies.

```powershell
.\build.ps1
.\test.ps1
.\bin\OtpPop.exe
```

Run `.\test.ps1 --network` to also test the TLS connection to Gmail without signing in.
