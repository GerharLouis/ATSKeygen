using System.Globalization;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ATSLicenseClient;

/// <summary>
/// Result returned by <see cref="LicenseVerifier.Verify"/>.
/// </summary>
public sealed class LicenseResult
{
    /// <summary>True when the license is authentic, not expired (or within grace), and bound to this machine.</summary>
    public bool Valid { get; init; }

    /// <summary>True when the license is expired but still within the grace period.</summary>
    public bool Grace { get; init; }

    /// <summary>Days remaining until expiry (negative means already expired).</summary>
    public int DaysLeft { get; init; }

    /// <summary>Human-readable explanation of the result.</summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>Decoded payload fields (product, exp, users, hwid) — populated on success.</summary>
    public IReadOnlyDictionary<string, JsonElement>? Payload { get; init; }
}

/// <summary>
/// Verifies ATSKeygen-issued license tokens using the distributor's <b>public key only</b>.
/// The private signing key never leaves the ATSKeygen machine.
/// <para>
/// Usage:
/// <code>
/// // 1. Load the public key once at startup (ship license_public_ec.pem with your app):
/// var verifier = LicenseVerifier.FromKeyFile("license_public_ec.pem");
///
/// // 2. Verify a customer's key:
/// var result = verifier.Verify(licenseToken);
/// if (!result.Valid) throw new UnauthorizedAccessException(result.Reason);
/// </code>
/// </para>
/// </summary>
public sealed class LicenseVerifier : IDisposable
{
    private readonly ECDsa _ecKey;

    /// <summary>
    /// Initialises the verifier from a PEM-encoded ECDSA public key
    /// (<c>license_public_ec.pem</c> exported from ATSKeygen Settings).
    /// </summary>
    public LicenseVerifier(string publicKeyPem)
    {
        if (string.IsNullOrWhiteSpace(publicKeyPem))
            throw new ArgumentException("Public key PEM cannot be empty.", nameof(publicKeyPem));

        _ecKey = ECDsa.Create();
        _ecKey.ImportFromPem(publicKeyPem);
    }

    /// <summary>Creates a <see cref="LicenseVerifier"/> by reading a PEM file from disk.</summary>
    public static LicenseVerifier FromKeyFile(string path) =>
        new(File.ReadAllText(path));

    // ── Public API ───────────────────────────────────────────────────────────────

    /// <summary>Verifies the license token against this machine's hardware, expiry, and signature.</summary>
    /// <param name="token">The license token string issued by ATSKeygen.</param>
    /// <param name="graceDays">Days to allow after expiry before rejecting (default 7).</param>
    public LicenseResult Verify(string token, int graceDays = 7)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(token))
                return Fail("License key is empty.");

            // ── Parse token ───────────────────────────────────────────────────
            byte[] payloadBytes, signature;

            if (token.Contains('.'))
            {
                int lastDot = token.LastIndexOf('.');
                payloadBytes = Base64UrlDecode(token[..lastDot]);
                signature    = Base64UrlDecode(token[(lastDot + 1)..]);
            }
            else
            {
                var raw    = Base64UrlDecode(token);
                int dotPos = Array.LastIndexOf(raw, (byte)'.');
                if (dotPos < 0) return Fail("Malformed license key.");
                payloadBytes = raw[..dotPos];
                signature    = raw[(dotPos + 1)..];
            }

            // ── Verify ECDSA signature (P-256, IEEE P1363, 64 bytes) ──────────
            if (signature.Length != 64)
                return Fail("Invalid license key format.");

            if (!_ecKey.VerifyData(payloadBytes, signature, HashAlgorithmName.SHA256))
                return Fail("Invalid signature — key may have been tampered with.");

            // ── Decode payload ────────────────────────────────────────────────
            var payload = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(payloadBytes)!;

            // ── Check expiry ──────────────────────────────────────────────────
            string expStr = payload["exp"].GetString()!;
            DateOnly expDate;

            if (DateTime.TryParseExact(expStr, "yyyy-MM-dd HH:mm",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt1))
                expDate = DateOnly.FromDateTime(dt1);
            else if (DateTime.TryParseExact(expStr, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt2))
                expDate = DateOnly.FromDateTime(dt2);
            else
                return Fail("Invalid expiry date in license key.");

            DateOnly today    = DateOnly.FromDateTime(DateTime.Now);
            int      daysLeft = expDate.DayNumber - today.DayNumber;

            if (daysLeft < 0)
            {
                int graceLeft = graceDays + daysLeft;
                if (graceLeft >= 0)
                    return new LicenseResult
                    {
                        Valid    = true,
                        Grace    = true,
                        DaysLeft = graceLeft,
                        Reason   = $"License expired — {graceLeft} grace day(s) remaining.",
                        Payload  = payload
                    };

                return Fail("License has expired.");
            }

            // ── Check HWID ────────────────────────────────────────────────────
            string tokenHwid   = payload["hwid"].GetString()!;
            string currentHwid = GetHardwareId();

            // Empty HWID in the token means the license is not hardware-locked
            if (!string.IsNullOrWhiteSpace(tokenHwid) && tokenHwid != currentHwid)
                return Fail("License is not valid on this machine (HWID mismatch).");

            // ── All checks passed ─────────────────────────────────────────────
            return new LicenseResult
            {
                Valid    = true,
                Grace    = false,
                DaysLeft = daysLeft,
                Reason   = $"License valid — {daysLeft} day(s) remaining.",
                Payload  = payload
            };
        }
        catch (Exception ex)
        {
            return Fail($"Could not read license key: {ex.Message}");
        }
    }

    // ── Hardware ID ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the hardware fingerprint of the current machine.
    /// This matches the HWID shown in ATSKeygen's Licenses page.
    /// </summary>
    public static string GetHardwareId()
    {
        try
        {
            long   mac = GetMacNode();
            string os  = GetOsPlatform();
            string cpu = (Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(cpu))
                cpu = RuntimeInformation.ProcessArchitecture.ToString();

            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{os}-{cpu}-{mac}"));
            return Convert.ToHexString(hash)[..16];
        }
        catch
        {
            return "UNKNOWN-HWID";
        }
    }

    public void Dispose() => _ecKey.Dispose();

    // ── Helpers ──────────────────────────────────────────────────────────────────

    private static LicenseResult Fail(string reason) =>
        new() { Valid = false, Reason = reason };

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value + new string('=', (4 - value.Length % 4) % 4);
        return Convert.FromBase64String(padded.Replace('-', '+').Replace('_', '/'));
    }

    private static long GetMacNode()
    {
        var physicalTypes = new[]
        {
            NetworkInterfaceType.Ethernet,
            NetworkInterfaceType.GigabitEthernet,
            NetworkInterfaceType.Wireless80211
        };

        var adapter = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up
                     && physicalTypes.Contains(n.NetworkInterfaceType))
            .OrderBy(n => n.Name)
            .FirstOrDefault(n =>
            {
                var b = n.GetPhysicalAddress().GetAddressBytes();
                return b.Length > 0 && b.Any(x => x != 0);
            });

        if (adapter is null) return 0;

        long node = 0;
        foreach (var b in adapter.GetPhysicalAddress().GetAddressBytes())
            node = (node << 8) | b;
        return node;
    }

    private static string GetOsPlatform()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return "Windows";
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))   return "Linux";
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))     return "Darwin";
        return "Unknown";
    }
}
