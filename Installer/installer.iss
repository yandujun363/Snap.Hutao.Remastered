; Snap.Hutao.Remastered — Inno Setup Script
; 从 Snap.Hutao.Remastered 仓库根目录执行以下命令:
;
; 1. 构建并发布到 Installer\Publish:
;   dotnet publish "src\Snap.Hutao.Remastered\Snap.Hutao.Remastered\Snap.Hutao.Remastered.csproj" -c Release --self-contained true -p:Platform=x64 -p:WindowsAppSDKSelfContained=true
;   (然后复制 bin\x64\Release\<TargetFramework>\win-x64\publish\* 到 Installer\Publish\)
;
; 2. 编译安装程序:
;   iscc Installer\installer.iss

#define MyAppName "Snap.Hutao.Remastered"
#define MyAppShortName "Snap.Hutao.Remastered"
#ifndef MyAppVersion
  #define MyAppVersion "1.19.4.0"
#endif
#define MyAppPublisher "SnapHutaoRemasteringProject"
#define MyAppURL "https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered"
#define MyAppExeName "Snap.Hutao.Remastered.exe"
#define MyAppAssocName "Hutao Protocol"
#define MyAppAssocExt ".hutao"
#define MyAppAssocKey "hutao"

#define PublishDir "Publish"
#define OutputDir "..\publish"

[Setup]
AppId={{E8B6E2B3-D2A0-4435-A81D-2A16AAF405C8}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppShortName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
LicenseFile=..\LICENSE
OutputDir={#OutputDir}
#ifdef IncludeBundledImages
OutputBaseFilename=Snap.Hutao.Remastered-{#MyAppVersion}-Setup-cache
#else
OutputBaseFilename=Snap.Hutao.Remastered-{#MyAppVersion}-Setup
#endif
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64compatible
ChangesAssociations=yes
DisableProgramGroupPage=no
SetupIconFile=..\src\Snap.Hutao.Remastered\Snap.Hutao.Remastered\Assets\Logo.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"

[CustomMessages]
; English (default)
CreateStartMenuIcon=Create a Start Menu shortcut(&S)
; Chinese Simplified
chinesesimplified.CreateStartMenuIcon=创建开始菜单快捷方式(&S)

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce
Name: "startmenuicon"; Description: "{cm:CreateStartMenuIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "BundledImages\*"; Flags: ignoreversion recursesubdirs createallsubdirs
#ifdef IncludeBundledImages
Source: "{#PublishDir}\BundledImages\*"; DestDir: "{app}\BundledImages"; Flags: ignoreversion recursesubdirs createallsubdirs
#endif
Source: "VC_redist.x64.exe"; DestDir: "{tmp}"; Flags: ignoreversion deleteafterinstall; Check: not IsVCInstalled

#ifdef IncludeBundledImages
[InstallDelete]
; Replace the old immutable snapshot rather than keeping removed files from a previous version.
Type: filesandordirs; Name: "{app}\BundledImages"
#endif

[Icons]
Name: "{group}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: startmenuicon
Name: "{group}\{cm:UninstallProgram,{#MyAppShortName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppShortName}}"; Flags: nowait postinstall skipifsilent

[Code]
const

function IsVCInstalled: Boolean;
var
  Key: string;
  Names: TArrayOfString;
  I: Integer;
begin
  Result := False;
  Key := 'SOFTWARE\Microsoft\VisualStudio\VC\Runtimes\AMD64';
  if RegGetSubkeyNames(HKEY_LOCAL_MACHINE, Key, Names) then
  begin
    for I := 0 to GetArrayLength(Names) - 1 do
    begin
      if Names[I] >= 'v14.0' then
      begin
        Result := True;
        Exit;
      end;
    end;
  end;
end;


procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: string;
begin
  if (CurUninstallStep = usPostUninstall) and not UninstallSilent then
  begin
    if MsgBox(
      '是否同时删除用户数据和缓存？' + #13#10 +
      'Do you also want to remove user data and cache?',
      mbConfirmation, MB_YESNO) = IDYES then
    begin
      DataDir := ExpandConstant('{localappdata}\SnapHutaoRemastered');
      if DirExists(DataDir) then
      begin
        if DelTree(DataDir, True, True, True) then
        begin
          Log('Successfully deleted: ' + DataDir);
        end;
      end;
    end;
  end;
end;

function InitializeSetup: Boolean;
var
  ResultCode: Integer;
  VcRedistPath: string;
begin
  Result := True;

  if not IsVCInstalled then
  begin
    VcRedistPath := ExpandConstant('{tmp}\VC_redist.x64.exe');
    if FileExists(VcRedistPath) then
    begin
      if MsgBox(
        'Visual C++ 运行时库未安装。是否立即安装？（必须安装才能运行此程序）' + #13#10 +
        'Visual C++ Redistributable is required. Install now?',
        mbConfirmation, MB_YESNO) = IDYES then
      begin
        if not Exec(VcRedistPath, '/install /quiet /norestart', '', SW_SHOW,
          ewWaitUntilTerminated, ResultCode) then
        begin
          MsgBox('VC++ Redistributable 安装失败。请手动安装。' + #13#10 +
            'Failed to install VC++ Redistributable. Please install manually.',
            mbError, MB_OK);
        end;
      end;
    end;
  end;
end;
