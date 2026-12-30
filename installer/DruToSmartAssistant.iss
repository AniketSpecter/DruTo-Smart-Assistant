; Inno Setup Script for DruTo Smart Assistant
; Builds a clean Windows 11 installer with UAC-free Task Scheduler boot option

#define MyAppName "DruTo Smart Assistant"
#ifndef MyAppVersion
#define MyAppVersion "3.1.0"
#endif
#define MyAppPublisher "Aniket"
#define MyAppURL "https://github.com/AniketSpecter/DruTo-Smart-Assistant"
#define MyAppExeName "DruToSmartAssistant.exe"

[Setup]
AppId={{B7A4F1D2-9C3E-4E81-A5B2-3D09DRUTO300}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
LicenseFile=..\LICENSE
OutputDir=..\release
OutputBaseFilename=DruToSmartAssistant_Setup_v{#MyAppVersion}
SetupIconFile=..\Assets\Brand\druto_logo.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=force
UsedUserAreasWarning=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "autostart_admin"; Description: "Run silently at Windows boot with Full Gaming/RGB Sensors (Zero UAC Prompt — Recommended)"; GroupDescription: "Windows Startup Options:"
Name: "autostart_std"; Description: "Run silently at Windows boot (Standard User — Registry Run)"; GroupDescription: "Windows Startup Options:"; Flags: unchecked

[Files]
Source: "..\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\n8n\rgb_agent_workflow.json"; DestDir: "{app}\n8n"; Flags: ignoreversion
Source: "..\scripts\start_openrgb_server.ps1"; DestDir: "{app}\scripts"; Flags: ignoreversion
Source: "..\CHANGELOG.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "DruToSmartAssistant"; ValueData: """{app}\{#MyAppExeName}"" --minimized"; Flags: uninsdeletevalue; Tasks: autostart_std

[Run]
; Register UAC-free Elevated Logon Task when autostart_admin is checked
Filename: "schtasks.exe"; Parameters: "/Create /F /RL HIGHEST /SC ONLOGON /TN ""DruToSmartAssistant_AutoStart"" /TR ""\""{app}\{#MyAppExeName}\"" --minimized"""; Flags: runhidden; Tasks: autostart_admin
; Launch DruTo Smart Assistant after install completes
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "taskkill.exe"; Parameters: "/F /IM {#MyAppExeName}"; Flags: runhidden; RunOnceId: "KillDruTo"
Filename: "schtasks.exe"; Parameters: "/Delete /F /TN ""DruToSmartAssistant_AutoStart"""; Flags: runhidden; RunOnceId: "DelDruToTask"
