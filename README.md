# ATSKeygen

A Windows desktop license key generator for creating, managing, verifying, and distributing cryptographically signed license tokens for software products.

Built with WPF (.NET 10), WPF-UI, Entity Framework Core + SQLite, and ECDSA P-256 cryptography.

## Features

- **License Generation** — ECDSA P-256 signed license tokens bound to a hardware ID (HWID)
- **Product & Client Management** — Full CRUD for products and clients
- **License Lifecycle** — Generate, verify, renew, export, email, search, and bulk export to CSV
- **Dashboard** — Stats overview with recent and expiring licenses
- **Email Delivery** — Send license keys directly to clients via SMTP
- **Database Backup/Restore** — Full SQLite backup and restore
- **PIN Lock** — Optional startup PIN protection (SHA256-hashed, 5-attempt limit)
- **Obfuscation** — Obfuscar runs on Release builds to protect intellectual property
- **Installer** — Inno Setup-based installer (64-bit, per-user, no admin required)

## Architecture

```
ATSKeygen/              WPF application (net10.0-windows)
ATSLicenseClient/       Standalone verification SDK for buyers (net10.0, cross-platform)
Installer/              Inno Setup packaging
```

## Getting Started

### Prerequisites

- .NET 10 SDK
- Windows 10 / 11
- Visual Studio 2022+ (recommended)

### Build

```powershell
# Debug
dotnet build ATSKeygen\ATSKeygen.csproj

# Release with obfuscation
dotnet build ATSKeygen\ATSKeygen.csproj -c Release

# Self-contained single-file publish
dotnet publish ATSKeygen\ATSKeygen.csproj -c Release --self-contained true -P:PublishSingleFile=true

# Full installer
.\build-installer.ps1
```

## How License Keys Work

1. Create a **Client** and a **Product** in the app.
2. Generate a license: select client + product, set expiry, max users, and the buyer's HWID.
3. The app creates a JSON payload, signs it with an ECDSA P-256 private key, and encodes it as `base64url(payload).base64url(signature)`.
4. Send the license token to the buyer (email or `.lic` file).
5. The buyer uses **ATSLicenseClient** in their .NET app to verify the token against the public key, check expiry, and optionally match HWID.

## Tech Stack

| Component | Technology |
|---|---|
| UI Framework | WPF with WPF-UI (Fluent Design) |
| MVVM | CommunityToolkit.Mvvm |
| DI/Hosting | Microsoft.Extensions.Hosting |
| Database | SQLite via EF Core 10 |
| Cryptography | ECDsa P-256 (NIST), HMACSHA256 |
| Obfuscation | Obfuscar |
| Installer | Inno Setup 6 |

## Project Structure

```
ATSKeygen/
├── Data/              EF Core DbContext
├── Models/            Client, Product, License entities
├── Services/          License generation, verification, email, PIN, SMTP config
├── ViewModels/        MVVM view models
├── Views/             XAML pages and windows
├── Resources/         Localization stubs
├── ATSLicenseClient/  Verification SDK (standalone, zero dependencies)
└── Installer/         Inno Setup script
```

## License

This project is licensed under the GNU General Public License v3.0. See [LICENSE](LICENSE).
