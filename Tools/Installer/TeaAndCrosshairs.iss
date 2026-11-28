; Tea & Crosshairs: the Windows installer (Inno Setup 6).
; Packs Builds/TeaAndCrosshairs into Builds/Installer/TeaAndCrosshairs-Setup.exe. Made from Unity with the menu
; SniperGame > Build > Windows Installer (after SniperGame > Build > Windows Game), or by hand:
;   Tools\InnoSetup\ISCC.exe Tools\Installer\TeaAndCrosshairs.iss
; It installs for the current user (no admin needed), adds Start-menu and optional desktop shortcuts, and a normal
; uninstaller. The player's progress lives in AppData\LocalLow and is left alone by the uninstaller.

#define AppName "Tea & Crosshairs"
#define AppVersion "1.1.0"
#define Root "..\.."
; To look at the installer's pages without building the game, point this at any small folder:
;   ISCC /DGameFolder=C:\some\folder /O<output folder> TeaAndCrosshairs.iss
#ifndef GameFolder
  #define GameFolder Root + "\Builds\TeaAndCrosshairs"
#endif

[Setup]
; Keep this id forever: it's how Windows knows a newer installer is the same game
AppId={{6E2B7C1A-5D3F-4A8E-9B1C-7F4E2A9D3C51}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppName}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#Root}\Builds\Installer
OutputBaseFilename=TeaAndCrosshairs-Setup
SetupIconFile={#Root}\Branding\TeaAndCrosshairs-LogoKit\icons\tea-and-crosshairs.ico
UninstallDisplayIcon={app}\TeaAndCrosshairs.exe
Compression=lzma2/max
SolidCompression=no
; The cozy look: cream pages like the in-game cards, the rooftop picture (art\side.html, rendered by
; make-art.ps1) on the welcome and finish pages, and the Teacup Scope in the corner of the others.
; Always light, even when Windows is in dark mode, so it matches the game
WizardStyle=modern windows11 excludelightcontrols hidebevels
WizardBackColor=#FFF6E8
WizardImageBackColor=#FFF6E8
WizardSmallImageBackColor=#FFF6E8
; The modern style skips the welcome page; we want it, it's where the picture lives
DisableWelcomePage=no
; No grey summary box on the "All set" page
DisableReadyMemo=yes
WizardImageFile=art\side-100.png,art\side-150.png,art\side-200.png,art\side-250.png
WizardSmallImageFile={#Root}\Branding\TeaAndCrosshairs-LogoKit\png\tea-and-crosshairs-symbol-color-64.png,{#Root}\Branding\TeaAndCrosshairs-LogoKit\png\tea-and-crosshairs-symbol-color-128.png
; The game is about 4 GB: a single Setup.exe can't hold more than about 2 GB, so the rest goes in Setup-1.bin
; (and -2.bin…) next to it. Share the whole Builds/Installer folder
DiskSpanning=yes
DiskSliceSize=max

[Messages]
; Gentler words than the standard "Setup Wizard" ones ([name] is the game's name)
WelcomeLabel1=Welcome to [name]
WelcomeLabel2=A quiet town, a cup of tea, and one calm shot.%n%nPut the kettle on: this only takes a few minutes.
ClickNext=Click Next when you're ready.
WizardSelectDir=A place for the game
SelectDirDesc=Where should [name] live?
SelectDirLabel3=The game will settle in here:
SelectDirBrowseLabel=Click Next to keep this spot, or Browse to pick another folder.
WizardSelectTasks=A little extra
SelectTasksDesc=Would you like a shortcut?
SelectTasksLabel2=Tick what you'd like, then click Next.
WizardReady=All set
ReadyLabel1=Everything's ready to install [name].
ReadyLabel2a=Click Install to begin, or Back to change something.
ReadyLabel2b=Click Install to begin.
InstallingLabel=Pour yourself a cup while [name] settles in...
FinishedHeadingLabel=Tea's ready.
FinishedLabelNoIcons=[name] is installed.
FinishedLabel=[name] is installed. You'll find it in the Start menu whenever you'd like a quiet break.
ClickFinish=Click Finish to close this window. Enjoy your tea!
ExitSetupMessage=Leave before the tea's ready? The game won't be installed yet, but you can run this again any time.%n%nExit Setup?

[CustomMessages]
LaunchProgram=Start playing now

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#GameFolder}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "build-result.txt,*.csv,*-log.txt,*_BurstDebugInformation_DoNotShip"

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\TeaAndCrosshairs.exe"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\TeaAndCrosshairs.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\TeaAndCrosshairs.exe"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
