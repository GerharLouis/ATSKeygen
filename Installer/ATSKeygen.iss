; ============================================================
;  ATSKeygen — Inno Setup Installer Script
;  Requires Inno Setup 6.x  https://jrsoftware.org/isinfo.php
;
;  Build the installer:
;    1. Run build-installer.ps1  (recommended), OR
;    2. Open this file in Inno Setup Compiler and click Build
; ============================================================

#define AppName        "ATSKeygen"
#define AppVersion     "3.4.2"
#define AppPublisher   "ATS Solutions"
#define AppExeName     "ATSKeygen.exe"
#define PublishDir     "..\ATSKeygen\bin\publish\"

[Setup]
; Unique ID for this application — do NOT reuse this GUID for other apps
AppId={{B9E14C2A-7F03-4D1B-A582-3C6E0D9F1B47}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
VersionInfoVersion={#AppVersion}
VersionInfoCompany={#AppPublisher}
VersionInfoDescription={#AppName} License Key Generator

; Install to user's local programs folder — no admin rights required
DefaultDirName={localappdata}\Programs\{#AppPublisher}\{#AppName}
DefaultGroupName={#AppPublisher}
DisableProgramGroupPage=yes

; Installer output
OutputDir=Output
OutputBaseFilename=ATSKeygen-{#AppVersion}-Setup

; Visuals
SetupIconFile=..\ATSKeygen\wpfui-icon.ico
WizardStyle=modern
WizardSizePercent=120

; Compression
Compression=lzma2/ultra64
SolidCompression=yes
LZMANumBlockThreads=4

; 64-bit Windows only, no admin needed
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog

; Uninstaller
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExeName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; \
  Description: "Create a &desktop shortcut"; \
  GroupDescription: "Additional shortcuts:"; \
  Flags: unchecked

[Files]
; Main application executable (self-contained single file)
Source: "{#PublishDir}{#AppExeName}"; \
  DestDir: "{app}"; \
  Flags: ignoreversion

[Icons]
; Start Menu
Name: "{group}\{#AppName}";                          Filename: "{app}\{#AppExeName}"
Name: "{group}\Uninstall {#AppName}";                Filename: "{uninstallexe}"
; Desktop (optional — user chooses during install)
Name: "{autodesktop}\{#AppName}";                    Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
; Offer to launch the app after install
Filename: "{app}\{#AppExeName}"; \
  Description: "Launch {#AppName} now"; \
  Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Remove the database and PIN file created at runtime
Type: files; Name: "{app}\licenses.db"
Type: files; Name: "{app}\pin.dat"
