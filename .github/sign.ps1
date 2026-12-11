# Signs files with the Certum cloud certificate: installs SimplySign Desktop, logs in with a TOTP code
# generated from the enrolment's otpauth:// URI, waits for the certificate, then signs, timestamps and verifies.
# See docs/signing.md.
#
# Adapted from learn-more/certum-signing (https://github.com/learn-more/certum-signing, v1.0.1):
# Its TOTP generator follows blinkdisk's connect-simplysign.ps1 and
# https://www.devas.life/how-to-automate-signing-your-windows-app-with-certum/.
#
# Copyright (c) 2026 Mark Jansen
#
# Permission is hereby granted, free of charge, to any person obtaining a copy
# of this software and associated documentation files (the "Software"), to deal
# in the Software without restriction, including without limitation the rights
# to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
# copies of the Software, and to permit persons to whom the Software is
# furnished to do so, subject to the following conditions:
#
# The above copyright notice and this permission notice shall be included in all
# copies or substantial portions of the Software.
#
# THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
# IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
# FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
# AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
# LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
# OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
# SOFTWARE.

param([Parameter(Mandatory)][string[]]$Path)

$ErrorActionPreference = 'Stop'
# The signtool retry reads $LASTEXITCODE: a failing native command must not throw.
$PSNativeCommandUseErrorActionPreference = $false
$ProgressPreference = 'SilentlyContinue'   # the progress bar slows the 260 MB download

$otpUri = "$env:CERTUM_OTP_URI".Trim()
$account = "$env:CERTUM_USERNAME".Trim()
$thumbprint = ("$env:CERTUM_CERTIFICATE_SHA1" -replace '[^0-9A-Fa-f]', '').ToUpperInvariant()
if (-not $otpUri -or -not $account -or -not $thumbprint)
{
    throw 'Set the secrets CERTUM_OTP_URI and CERTUM_USERNAME and the variable CERTUM_CERTIFICATE_SHA1 in the signing environment (docs/signing.md).'
}
# /autologin takes the account as one unquoted argument.
if ($account -match '\s') { throw 'CERTUM_USERNAME contains whitespace.' }

$work = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { $env:TEMP }

# --- Install SimplySign Desktop, pinned by version and hash -------------------------------------------------

$installerVersion = '9.4.3.90'
$installerHash = 'CE2B38EF0124A574BC08E5558726099CAAC79A7C58B8D3D712F629371FE1BCB7'
$simplySign = Join-Path $env:ProgramFiles 'Certum\SimplySign Desktop\SimplySignDesktop.exe'
if (-not (Test-Path $simplySign))
{
    $installer = Join-Path $work 'SimplySignDesktop.msi'
    Write-Host "Downloading SimplySign Desktop $installerVersion"
    Invoke-WebRequest -UseBasicParsing -TimeoutSec 600 -OutFile $installer `
        -Uri "https://files.certum.eu/software/SimplySignDesktop/Windows/$installerVersion/SimplySignDesktop-$installerVersion-64-bit-en.msi"
    $actualHash = (Get-FileHash $installer -Algorithm SHA256).Hash
    if ($actualHash -ne $installerHash) { throw "SimplySign Desktop installer hash is $actualHash, expected $installerHash." }

    $installLog = Join-Path $work 'simplysign-install.log'
    $msi = Start-Process msiexec.exe -Wait -PassThru -ArgumentList @('/i', "`"$installer`"", '/quiet', '/norestart', '/l*v', "`"$installLog`"", 'ALLUSERS=1', 'REBOOT=ReallySuppress')
    # 3010: success, reboot suggested; the driver works without one.
    if ($msi.ExitCode -ne 0 -and $msi.ExitCode -ne 3010)
    {
        if (Test-Path $installLog) { Get-Content $installLog -Tail 40 | Write-Host }
        throw "SimplySign Desktop install failed (msiexec $($msi.ExitCode))."
    }
    if (-not (Test-Path $simplySign)) { throw "SimplySign Desktop is not at $simplySign after installing." }
}

# Keep the certificate in the store and the PIN in the CSP for the session, or signtool prompts; remember nothing.
$registryPath = 'HKCU:\Software\Certum\SimplySign'
if (-not (Test-Path $registryPath)) { New-Item -Path $registryPath -Force | Out-Null }
$settings = [ordered]@{ UnregisterCertificatesOnDisconnect = 0; RememberPINinCSP = 1; ForgetPINinCSPonDisconnect = 1; RememberLastUserName = 0; Autostart = 0; LangID = 9 }
foreach ($name in $settings.Keys) { Set-ItemProperty -Path $registryPath -Name $name -Value $settings[$name] -Type DWord }

# --- TOTP code ------------------------------------------------------------------------------------------------

Add-Type -Language CSharp -TypeDefinition @'
using System;
using System.Security.Cryptography;

public static class Totp
{
    static byte[] Base32Decode(string text)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        text = text.TrimEnd('=').ToUpperInvariant();
        byte[] bytes = new byte[text.Length * 5 / 8];
        int buffer = 0, bits = 0, index = 0;
        foreach (char character in text)
        {
            int value = alphabet.IndexOf(character);
            if (value < 0) throw new ArgumentException("The secret is not Base32.");
            buffer = (buffer << 5) | value;
            bits += 5;
            if (bits >= 8)
            {
                bytes[index++] = (byte)(buffer >> (bits - 8));
                bits -= 8;
            }
        }
        return bytes;
    }

    public static string At(string secret, int digits, int period, string algorithm, long unixSeconds)
    {
        byte[] key = Base32Decode(secret);
        byte[] counter = BitConverter.GetBytes(unixSeconds / period);
        if (BitConverter.IsLittleEndian) Array.Reverse(counter);
        HMAC hmac;
        switch (algorithm)
        {
            case "SHA1": hmac = new HMACSHA1(key); break;
            case "SHA256": hmac = new HMACSHA256(key); break;
            case "SHA512": hmac = new HMACSHA512(key); break;
            default: throw new ArgumentException("Unsupported TOTP algorithm " + algorithm);
        }
        byte[] hash;
        using (hmac) hash = hmac.ComputeHash(counter);
        int offset = hash[hash.Length - 1] & 0x0F;
        int binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (binary % (int)Math.Pow(10, digits)).ToString(new string('0', digits));
    }
}
'@

# RFC 6238 appendix B: a wrong generator would only show as a refused login.
$rfcSeed = 'GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQGEZA'   # '12345678901234567890123456789012' in Base32
if ([Totp]::At($rfcSeed, 8, 30, 'SHA256', 1111111109) -ne '68084774') { throw 'The TOTP generator fails RFC 6238.' }

# Certum enrols with SHA-256, so the parameters come from the URI rather than authenticator defaults.
$query = @{}
foreach ($part in ([Uri]$otpUri).Query.TrimStart('?') -split '&')
{
    $pair = $part -split '=', 2
    if ($pair.Count -eq 2) { $query[$pair[0].ToLowerInvariant()] = [Uri]::UnescapeDataString($pair[1]) }
}
if (-not $query['secret']) { throw 'CERTUM_OTP_URI has no secret=: it should be the whole otpauth:// URI.' }
$digits = if ($query['digits']) { [int]$query['digits'] } else { 6 }
$period = if ($query['period']) { [int]$query['period'] } else { 30 }
$algorithm = if ($query['algorithm']) { $query['algorithm'].ToUpperInvariant() } else { 'SHA256' }

# A code about to roll over may be checked against the next step.
$remaining = $period - [DateTimeOffset]::UtcNow.ToUnixTimeSeconds() % $period
if ($remaining -lt 5) { Start-Sleep -Seconds ($remaining + 1) }
$code = [Totp]::At($query['secret'].Trim(), $digits, $period, $algorithm, [DateTimeOffset]::UtcNow.ToUnixTimeSeconds())

# --- Log in and wait for the certificate ------------------------------------------------------------------------

Get-Process SimplySignDesktop -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 2   # a new instance meeting the dying one can exit
# /autologin is undocumented: found in the binary by learn-more/certum-signing. Typing into the login window
# failed on GitHub's runners.
Write-Host 'Logging in to SimplySign'
$session = Start-Process -FilePath $simplySign -ArgumentList '/autologin', $account, $code -PassThru

# X509Store, not the Cert: drive, which caches within a process.
function Find-Certificate
{
    $store = New-Object System.Security.Cryptography.X509Certificates.X509Store('My', 'CurrentUser')
    try
    {
        $store.Open('ReadOnly')
        return @($store.Certificates | Where-Object { $_.Thumbprint -eq $thumbprint })
    }
    finally { $store.Close() }
}

$deadline = (Get-Date).AddSeconds(90)
while (-not (Find-Certificate))
{
    if ((Get-Date) -gt $deadline)
    {
        # Thumbprints are public: they tell a refused login (none) from a wrong thumbprint (another one listed).
        foreach ($location in 'CurrentUser', 'LocalMachine')
        {
            $store = New-Object System.Security.Cryptography.X509Certificates.X509Store('My', $location)
            $store.Open('ReadOnly')
            $store.Certificates | ForEach-Object { Write-Host "$location\My: $($_.Thumbprint) $($_.Subject)" }
            $store.Close()
        }
        throw 'The certificate never appeared: the login was refused (account, OTP URI, clock) or CERTUM_CERTIFICATE_SHA1 names another certificate.'
    }
    if ($session.HasExited) { throw 'SimplySign Desktop exited during login: usually a refused account name or code.' }
    Start-Sleep -Seconds 3
}
Write-Host "Certificate $thumbprint is available"

# --- Sign -------------------------------------------------------------------------------------------------------

$signTool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" |
    Sort-Object { $sdkVersion = $null; if ([version]::TryParse($_.Directory.Parent.Name, [ref]$sdkVersion)) { $sdkVersion } else { [version]'0.0' } } |
    Select-Object -Last 1
if (-not $signTool) { throw 'signtool.exe not found.' }

# Certum Code Signing 2021 CA, the issuer of Open Source certificates, embedded in the signature for the chain.
$intermediate = Join-Path $work 'ccsca2021.cer'
Invoke-WebRequest -UseBasicParsing -TimeoutSec 120 -Uri 'https://repository.certum.pl/ccsca2021.cer' -OutFile $intermediate
if ((Get-FileHash $intermediate -Algorithm SHA256).Hash -ne '5AC82CBE9F28351E85D5262293BCFC8BACABEAD1294F248C1DF17F81CE5AC3CE')
{
    throw 'The Certum intermediate certificate changed.'
}

foreach ($file in $Path)
{
    # Timestamp servers rate-limit, and the key can lag the certificate: the first try may find no certificate.
    for ($attempt = 1; ; $attempt++)
    {
        & $signTool.FullName sign /sha1 $thumbprint /fd sha256 /td sha256 /tr http://time.certum.pl /ac $intermediate /d G-Lite /du https://g-lite.org $file
        if ($LASTEXITCODE -eq 0) { break }
        if ($attempt -eq 3) { throw "signtool failed on $file." }
        Start-Sleep -Seconds 15
    }
    & $signTool.FullName verify /pa $file
    if ($LASTEXITCODE -ne 0) { throw "The signature on $file does not verify." }
}

Get-Process SimplySignDesktop -ErrorAction SilentlyContinue | Stop-Process -Force
