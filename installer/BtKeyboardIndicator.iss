#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\artifacts\publish"
#endif

[Setup]
; 固定GUID: 更新時に同一アプリとして上書きインストールさせるため
AppId={{6F1C7A52-3B8E-4D1A-9C47-5E2B0A8D7F13}
AppName=BtKeyboardIndicator
AppVersion={#AppVersion}
AppPublisher=BtKeyboardIndicator
; 管理者権限なしでユーザー領域へ入れるため
PrivilegesRequired=lowest
DefaultDirName={autopf}\BtKeyboardIndicator
DefaultGroupName=BtKeyboardIndicator
DisableProgramGroupPage=yes
OutputDir=..\artifacts
OutputBaseFilename=BtKeyboardIndicator-Setup-{#AppVersion}
SetupIconFile=..\src\BtKeyboardIndicator\Assets\app.ico
UninstallDisplayIcon={app}\BtKeyboardIndicator.exe
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
; 実行中のexeを置換できるよう、アプリを閉じてから更新する
CloseApplications=yes

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Tasks]
Name: "desktopicon"; Description: "デスクトップにアイコンを作成する"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\BtKeyboardIndicator"; Filename: "{app}\BtKeyboardIndicator.exe"
Name: "{autodesktop}\BtKeyboardIndicator"; Filename: "{app}\BtKeyboardIndicator.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\BtKeyboardIndicator.exe"; Description: "BtKeyboardIndicator を起動する"; Flags: nowait postinstall skipifsilent

[Code]
// フレームワーク依存で配布するため、.NET 10 Desktop Runtime が無いと起動できない
function HasDesktopRuntime10: Boolean;
var
  FindRec: TFindRec;
  Base: String;
begin
  Result := False;
  Base := ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\');
  if FindFirst(Base + '10.*', FindRec) then
  begin
    Result := True;
    FindClose(FindRec);
  end;
end;

function InitializeSetup: Boolean;
begin
  Result := True;
  if not HasDesktopRuntime10 then
    Result := MsgBox('.NET 10 Desktop Runtime が見つかりません。' + #13#10 +
      '先に https://dotnet.microsoft.com/download/dotnet/10.0 からインストールしてください。' + #13#10#13#10 +
      'このまま続行しますか?', mbConfirmation, MB_YESNO) = IDYES;
end;
