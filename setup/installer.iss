; Inno Setup Script for NexaMart POS
; Generated for NexaMart POS v1.4.0

[Setup]
AppName=NexaMart POS
AppVersion=1.4.0
AppPublisher=JKUAT Computing Department
AppPublisherURL=https://github.com/ogc16/nexamart-pos
DefaultDirName={pf}\NexaMart POS
UninstallDisplayName=NexaMart POS
UninstallLocation={pf}\NexaMart POS
DisableWelcomePage=no
SetupIconFile=images\app_icon.ico
AppExeName=nexamartpos.exe

[Files]
; Core application
Source: "bin\Debug\net10.0-windows\NexaMartPOS.exe"; DestDir: "{app}"
Source: "bin\Debug\net10.0-windows\*.dll"; DestDir: "{app}" ; Microsoft.Data.Sqlite, QRCoder, ZXing.Net

; Runtime data
Source: "Data\*.*"; DestDir: "{app}\Data"; Flags: ignorearchives
Source: "schema.sql"; DestDir: "{app}\Data"

[Icons]
Name: "{group}\NexaMart POS"; Filename: "{app}\NexaMartPOS.exe"
Name: "{group}\Uninstall NexaMart POS"; Filename: "{app}\Uninstall.exe"

[Tasks]
name: "desktop"; description: "Create desktop shortcut"; flags: checked
name: "quicklaunch"; description: "Create QuickLaunch shortcut"; flags: unchecked

[Tasks]    
desktop: "quicklaunch"

[Setup]    
; Ensure Data directory exists after install
; This section runs after file copy
procedure InitializeSetup;
begin
   if not DirExists('{app}\Data') then
      CreateDir('{app}\Data');
end;