# ATSLicenseClient — Integration Guide

## What is this?

`ATSLicenseClient` is the verification SDK that your buyers drop into their own .NET
applications. It is a standalone class library with **zero external dependencies** — only
the .NET runtime is required.

---

## What you send each buyer

1. **`ATSLicenseClient.dll`** (built from this project) — drop into their app.
2. **`license_signing.key`** (your key file, found at `%USERPROFILE%\.atsolutions\license_signing.key` on your ATSKeygen machine) — **keep this secret and send it securely**.
3. The **license token** you generated for them in ATSKeygen.

> ⚠️ **Never share your `license_signing.key` publicly.** Anyone who has it can forge licenses.
> Send it to buyers over an encrypted channel (email with PGP, private download link, etc.).

---

## Buyer integration (C# / .NET)

### 1. Add the DLL reference

Copy `ATSLicenseClient.dll` into the buyer's project and add a reference, **or** share this
project as source and let them build it themselves.

### 2. Load the signing key

```csharp
// Option A — load from a file bundled with the app (keep it out of source control):
byte[] signingKey = File.ReadAllBytes("license_signing.key");

// Option B — embed as a resource and load at runtime (slightly harder to extract):
byte[] signingKey = Properties.Resources.license_signing_key;
```

### 3. Verify the license at startup

```csharp
using ATSLicenseClient;

var verifier = new LicenseVerifier(signingKey);   // create once, reuse

string licenseToken = LoadLicenseFromDisk();       // however the buyer stores it

LicenseResult result = verifier.Verify(licenseToken);

if (!result.Valid)
{
    MessageBox.Show($"License error: {result.Reason}");
    Environment.Exit(1);
}

if (result.Grace)
    ShowWarning($"Your license has expired. {result.DaysLeft} grace day(s) remaining.");
```

### 4. Show the buyer their HWID (so you can generate a locked license for them)

```csharp
string hwid = LicenseVerifier.GetHardwareId();
MessageBox.Show($"Your Hardware ID: {hwid}");
// Buyer sends this to you → you paste it into ATSKeygen → generate their license
```

---

## Payload fields available after successful verification

```csharp
if (result.Valid && result.Payload is not null)
{
    string product  = result.Payload["product"].GetString()!;   // e.g. "MYAPP"
    string expiry   = result.Payload["exp"].GetString()!;       // e.g. "2026-01-01"
    int    maxUsers = result.Payload["users"].GetInt32();        // e.g. 5
    string hwid     = result.Payload["hwid"].GetString()!;      // machine fingerprint
}
```

---

## HWID-free licenses

If you generate a license with the HWID field left blank (`""`), the verifier skips
the hardware check — useful for floating/site licenses.

---

## Target frameworks

`ATSLicenseClient` targets `net10.0` (cross-platform). It works on Windows, Linux, and macOS.
If your buyers are on older runtimes, change `<TargetFramework>` in the `.csproj` to
`net8.0` or `net6.0` — no code changes are needed.
