using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ATSKeygen.Services
{
    public class LicenseVerificationResult
    {
        public bool Valid { get; init; }
        public bool Grace { get; init; }
        public int DaysLeft { get; init; }
        public string Reason { get; init; } = string.Empty;
        public Dictionary<string, JsonElement>? Info { get; init; }
    }

    public class LicenseKeyService
    {
        private const string EnvSecret = "ATS_LICENSE_SECRET_B64";
        private const string EnvSecretFile = "ATS_LICENSE_SECRET_FILE";
        private const int MinSecretBytes = 32;
        private const string EcPrivKeyFileName = "license_signing_ec.pem";
        private const string EcPubKeyFileName  = "license_public_ec.pem";

        // Legacy hardcoded secret from the original app.py — kept for backward-compat verification only.
        private static readonly byte[] LegacySecretKey = "UltraSecretKey456!"u8.ToArray();

        private readonly byte[] _secretKey;
        private readonly ECDsa _ecKey;

        public LicenseKeyService()
        {
            _secretKey = LoadOrCreateSecretKey();
            _ecKey = LoadOrCreateEcKey();
        }

        /// <summary>Test/ephemeral constructor — generates a transient ECDSA key pair (not persisted).</summary>
        public LicenseKeyService(byte[] secretKey)
        {
            _secretKey = secretKey;
            _ecKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        }

        // ── Secret Key Loading ───────────────────────────────────────────────────

        private static byte[] DecodeEnvSecret(string value)
        {
            var padded = value + new string('=', (4 - value.Length % 4) % 4);
            return Convert.FromBase64String(padded.Replace('-', '+').Replace('_', '/'));
        }

        private static string DefaultSecretFilePath() =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".atsolutions", "license_signing.key");

        private static void SetFilePermissions(string path)
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                try { File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite); }
                catch { /* best effort */ }
            }
        }

        private static byte[] LoadOrCreateSecretKey()
        {
            var envValue = (Environment.GetEnvironmentVariable(EnvSecret) ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(envValue))
            {
                var key = DecodeEnvSecret(envValue);
                if (key.Length < MinSecretBytes)
                    throw new InvalidOperationException(
                        $"{EnvSecret} must decode to at least {MinSecretBytes} bytes.");
                return key;
            }

            var secretFilePath = (Environment.GetEnvironmentVariable(EnvSecretFile) ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(secretFilePath))
                secretFilePath = DefaultSecretFilePath();

            Directory.CreateDirectory(Path.GetDirectoryName(secretFilePath)!);

            if (File.Exists(secretFilePath))
            {
                var key = File.ReadAllBytes(secretFilePath);
                if (key.Length < MinSecretBytes)
                    throw new InvalidOperationException(
                        $"Signing key file '{secretFilePath}' is too short; expected at least {MinSecretBytes} bytes.");
                SetFilePermissions(secretFilePath);
                return key;
            }

            var newKey = RandomNumberGenerator.GetBytes(MinSecretBytes);
            File.WriteAllBytes(secretFilePath, newKey);
            SetFilePermissions(secretFilePath);
            return newKey;
        }

        private static ECDsa LoadOrCreateEcKey()
        {
            var folder = Path.GetDirectoryName(DefaultSecretFilePath())!;
            Directory.CreateDirectory(folder);

            var privatePath = Path.Combine(folder, EcPrivKeyFileName);
            var publicPath  = Path.Combine(folder, EcPubKeyFileName);

            ECDsa ec;
            if (File.Exists(privatePath))
            {
                ec = ECDsa.Create();
                ec.ImportFromPem(File.ReadAllText(privatePath));
            }
            else
            {
                ec = ECDsa.Create(ECCurve.NamedCurves.nistP256);
                File.WriteAllText(privatePath, ec.ExportECPrivateKeyPem());
                SetFilePermissions(privatePath);
            }

            // Keep public key file in sync
            File.WriteAllText(publicPath, ec.ExportSubjectPublicKeyInfoPem());
            return ec;
        }

        /// <summary>Returns the PEM-encoded public key to distribute to clients.</summary>
        public string GetPublicKeyPem() => _ecKey.ExportSubjectPublicKeyInfoPem();

        /// <summary>Returns the path of the public key file written to disk.</summary>
        public static string GetPublicKeyFilePath()
        {
            var folder = Path.GetDirectoryName(DefaultSecretFilePath())!;
            return Path.Combine(folder, EcPubKeyFileName);
        }

        // ── Hardware ID

        /// <summary>
        /// Generates a consistent 16-char hardware fingerprint based on OS + CPU + MAC address.
        /// Mirrors the Python <c>get_hardware_id()</c> function in keygen_lock.py.
        /// </summary>
        public static string GetHardwareId()
        {
            try
            {
                long mac = GetMacNode();
                string os = GetOsPlatformName();
                string cpu = (Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(cpu))
                    cpu = RuntimeInformation.ProcessArchitecture.ToString();

                string raw = $"{os}-{cpu}-{mac}";
                byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
                return Convert.ToHexString(hash)[..16];
            }
            catch
            {
                return "UNKNOWN-HWID";
            }
        }

        private static long GetMacNode()
        {
            // Only consider physical adapters (Ethernet / Wi-Fi) that are currently Up,
            // sorted by name so the result is deterministic across calls.
            // This avoids picking a Hyper-V / Docker / VPN virtual adapter whose
            // enumeration order is non-deterministic on Windows.
            var physicalTypes = new[]
            {
                NetworkInterfaceType.Ethernet,
                NetworkInterfaceType.GigabitEthernet,
                NetworkInterfaceType.Wireless80211
            };

            var candidate = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up
                         && physicalTypes.Contains(n.NetworkInterfaceType))
                .OrderBy(n => n.Name)
                .FirstOrDefault(n =>
                {
                    var b = n.GetPhysicalAddress().GetAddressBytes();
                    return b.Length > 0 && b.Any(x => x != 0);
                });

            if (candidate is null)
                return 0;

            long node = 0;
            foreach (var b in candidate.GetPhysicalAddress().GetAddressBytes())
                node = (node << 8) | b;
            return node;
        }

        private static string GetOsPlatformName()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return "Windows";
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) return "Linux";
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) return "Darwin";
            return "Unknown";
        }

        // ── Signing ──────────────────────────────────────────────────────────────

        private byte[] Sign(byte[] data)
        {
            using var hmac = new HMACSHA256(_secretKey);
            return hmac.ComputeHash(data);
        }

        private static string Base64UrlEncode(byte[] data) =>
            Convert.ToBase64String(data).Replace('+', '-').Replace('/', '_').TrimEnd('=');

        private static byte[] Base64UrlDecode(string value)
        {
            var padded = value + new string('=', (4 - value.Length % 4) % 4);
            return Convert.FromBase64String(padded.Replace('-', '+').Replace('_', '/'));
        }

        // ── License Generation ───────────────────────────────────────────────────

        /// <summary>
        /// Generates a signed license token.
        /// Token format: base64url(payload_json).base64url(hmac_sha256_signature)
        /// </summary>
        /// <param name="product">Product name — will be uppercased.</param>
        /// <param name="expiryDate">Expiry in <c>yyyy-MM-dd</c> format.</param>
        /// <param name="maxUsers">Maximum concurrent users allowed.</param>
        /// <param name="hwid">Hardware ID to lock the license to.</param>
        public string GenerateLicense(string product, string expiryDate, int maxUsers, string hwid)
        {
            var payloadObj = new
            {
                product = product.ToUpperInvariant(),
                exp = expiryDate,
                users = maxUsers,
                hwid
            };

            byte[] payloadBytes = JsonSerializer.SerializeToUtf8Bytes(payloadObj);
            // ECDSA P-256 — IEEE P1363 format (64 bytes). Buyers need only the public key to verify.
            byte[] signature = _ecKey.SignData(payloadBytes, HashAlgorithmName.SHA256);

            return Base64UrlEncode(payloadBytes) + "." + Base64UrlEncode(signature);
        }

        // ── Peek Payload ─────────────────────────────────────────────────────────

        /// <summary>Decodes and returns the raw payload without verifying the signature.</summary>
        public Dictionary<string, JsonElement>? PeekPayload(string token)
        {
            try
            {
                byte[] payloadBytes;

                if (token.Contains('.'))
                {
                    // New format: base64url(payload).base64url(sig)
                    payloadBytes = Base64UrlDecode(token[..token.LastIndexOf('.')]);
                }
                else
                {
                    // Legacy format: base64url(payload_bytes + 0x2E + sig_bytes)
                    var raw = Base64UrlDecode(token);
                    int dotPos = Array.LastIndexOf(raw, (byte)'.');
                    payloadBytes = dotPos >= 0 ? raw[..dotPos] : raw;
                }

                return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(payloadBytes);
            }
            catch
            {
                return null;
            }
        }

        // ── License Verification ─────────────────────────────────────────────────

        /// <summary>
        /// Verifies authenticity, expiry, hardware match, and grace period.
        /// Supports both the current token format and the legacy 8-byte truncated signature format.
        /// </summary>
        /// <param name="token">The license token string.</param>
        /// <param name="graceDays">Number of days to allow after expiry.</param>
        public LicenseVerificationResult VerifyLicense(string token, int graceDays = 7)
        {
            try
            {
                byte[] payloadBytes, signature;

                if (token.Contains('.'))
                {
                    // New format: base64url(payload).base64url(sig)
                    int lastDot = token.LastIndexOf('.');
                    payloadBytes = Base64UrlDecode(token[..lastDot]);
                    signature = Base64UrlDecode(token[(lastDot + 1)..]);
                }
                else
                {
                    // Legacy format: base64url(payload_bytes + 0x2E + sig_bytes)
                    var raw = Base64UrlDecode(token);
                    int dotPos = Array.LastIndexOf(raw, (byte)'.');
                    payloadBytes = raw[..dotPos];
                    signature = raw[(dotPos + 1)..];
                }

                bool signatureOk;

                if (signature.Length == 64)
                {
                    // ECDSA P-256 IEEE P1363 (new format — 64 bytes)
                    signatureOk = _ecKey.VerifyData(payloadBytes, signature, HashAlgorithmName.SHA256);
                }
                else if (signature.Length == 32)
                {
                    // HMAC-SHA256 transitional format (32 bytes)
                    byte[] expectedSig = Sign(payloadBytes);
                    signatureOk = CryptographicOperations.FixedTimeEquals(signature, expectedSig);
                }
                else if (signature.Length == 8)
                {
                    // Legacy 8-byte truncated HMAC
                    byte[] expectedSig = Sign(payloadBytes);
                    using var legacyHmac = new HMACSHA256(LegacySecretKey);
                    byte[] legacySig = legacyHmac.ComputeHash(payloadBytes)[..8];
                    signatureOk = CryptographicOperations.FixedTimeEquals(signature, expectedSig[..8])
                               || CryptographicOperations.FixedTimeEquals(signature, legacySig);
                }
                else
                {
                    signatureOk = false;
                }

                if (!signatureOk)
                    return new LicenseVerificationResult { Valid = false, Reason = "Invalid signature" };

                var payload = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(payloadBytes)!;

                // 1. Parse expiry — supports "yyyy-MM-dd HH:mm" and legacy "yyyy-MM-dd"
                string expStr = payload["exp"].GetString()!;
                DateOnly expDate;

                if (DateTime.TryParseExact(expStr, "yyyy-MM-dd HH:mm",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt1))
                    expDate = DateOnly.FromDateTime(dt1);
                else if (DateTime.TryParseExact(expStr, "yyyy-MM-dd",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt2))
                    expDate = DateOnly.FromDateTime(dt2);
                else
                    return new LicenseVerificationResult
                    { Valid = false, Reason = "Invalid expiry date format in key" };

                DateOnly today = DateOnly.FromDateTime(DateTime.Now);
                int daysLeft = expDate.DayNumber - today.DayNumber;

                // 2. Grace period handling
                if (daysLeft < 0)
                {
                    int graceRemaining = graceDays + daysLeft;
                    if (graceRemaining >= 0)
                        return new LicenseVerificationResult
                        {
                            Valid = true,
                            Grace = true,
                            DaysLeft = graceRemaining,
                            Reason = "License expired but within grace period",
                            Info = payload
                        };

                    return new LicenseVerificationResult
                    { Valid = false, Grace = false, Reason = "License and grace period expired" };
                }

                // 3. Hardware match
                string currentHwid = GetHardwareId();
                string tokenHwid = payload["hwid"].GetString()!;

                if (currentHwid != tokenHwid)
                    return new LicenseVerificationResult
                    { Valid = false, Reason = $"Hardware mismatch (expected {tokenHwid})" };

                // 4. Valid
                return new LicenseVerificationResult
                {
                    Valid = true,
                    Grace = false,
                    DaysLeft = daysLeft,
                    Reason = "License valid",
                    Info = payload
                };
            }
            catch (Exception ex)
            {
                return new LicenseVerificationResult
                { Valid = false, Reason = $"Corrupted key ({ex.Message})" };
            }
        }
    }

}
