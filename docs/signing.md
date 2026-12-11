# Code signing

`GLite.exe` is signed in `release.yml` by `.github/sign.ps1`, with Certum's Open Source Code Signing in the cloud certificate (CN `Open Source Developer Henry Seng`, RSA 3072, valid until 2027-12-11). The script is adapted from [learn-more/certum-signing](https://github.com/learn-more/certum-signing) (MIT).

The key stays in Certum's cloud. SimplySign Desktop shows it to Windows as a smart card once logged in, and `signtool` uses it by thumbprint. The script installs SimplySign Desktop (version and SHA-256 pinned), logs in with `SimplySignDesktop.exe /autologin <account> <code>` (undocumented, found in the binary by learn-more), the code computed from the TOTP seed, waits for the certificate in `CurrentUser\My`, then signs with a timestamp from `http://time.certum.pl`, embeds the Certum Code Signing 2021 CA (hash pinned), and verifies. `checksums.txt` is written after, from the signed file.

## Setup on GitHub

Settings, Environments, New environment `signing`:

- Deployment branches and tags: Selected, add the tag rule `v*`. Only release tags then get the secrets; pull requests and forks never do.
- Secret `CERTUM_USERNAME`: the SimplySign account (the e-mail).
- Secret `CERTUM_OTP_URI`: the whole `otpauth://totp/...?secret=...` link behind the SimplySign activation QR code. Read it with a QR reader that shows the text instead of opening it. If the phone app already used the QR code, generate a new one in the Certum account (this makes the old one stop working) and scan that one into the phone app too.
- Variable `CERTUM_CERTIFICATE_SHA1`: the certificate's thumbprint (public). With SimplySign Desktop logged in: `Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Format-List Subject, Thumbprint, NotAfter`.

The seed is a full second factor: with it and the account, anyone can sign as G-Lite. If it leaks, generate a new QR code in the Certum account and update the secret.

## When something changes

- Renewal (yearly): the thumbprint changes; update `CERTUM_CERTIFICATE_SHA1`.
- Certum moves the installer or changes it: update the version and hash at the top of the script, after checking the new MSI is signed by Asseco Data Systems.
- A SimplySign update that drops `/autologin` shows only as a release that fails to sign ("The certificate never appeared").
