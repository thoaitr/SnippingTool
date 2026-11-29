; Bộ cài của Snipping Tool (Inno Setup 6.7 trở lên).
; Không chạy trực tiếp file này. Hãy chạy ..\build-installer.ps1.

#if Ver < EncodeVer(6, 7, 0)
  #error Can Inno Setup 6.7 tro len
#endif
#ifndef AppDir
  #error Hay chay build-installer.ps1 thay vi mo truc tiep file nay
#endif

#define AppName "Snipping Tool"
#define AppExe "SnippingToolApp.exe"
; Tên của mục tự mở cùng Windows.
#define RunValue "SnippingToolApp"

; Mã này giúp Windows biết các bản cài là cùng một app. KHÔNG BAO GIỜ đổi mã này,
; nếu không bản mới sẽ thành một app khác thay vì cập nhật bản cũ.
#define AppGuid "149A3D87-4046-4A34-B8D2-98D9D784AC29"

; Hai tên này phải giống hệt trong AppInfo.cs.
#define RunningMutex "Local\SnippingToolApp.Running.7C1B6E52"
#define ExitEvent "Local\SnippingToolApp.Exit.7C1B6E52"

; Lấy số phiên bản từ chính file .exe, để tên file cài luôn khớp với app bên trong.
#define Major
#define Minor
#define Revision
#define Build
#expr GetVersionComponents(AddBackslash(AppDir) + AppExe, Major, Minor, Revision, Build)
#if Major < 1
  #error Khong doc duoc phien ban cua app
#endif
; Độ dài tối đa của thư mục cài đặt, để đường dẫn tới mọi file đều ngắn hơn 260 ký tự.
#define MaxDirLength 258 - Int(LongestFile)
#define AppVersion "v" + (Major < 10 ? "0" : "") + Str(Major)

[Setup]
AppId={{{#AppGuid}}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
VersionInfoVersion={#Major}.0.0.0
VersionInfoDescription=Bộ cài {#AppName}
VersionInfoProductName={#AppName}
OutputDir={#OutputDir}
OutputBaseFilename=SnippingTool_{#AppVersion}

; Chỉ cài cho tài khoản đang dùng, nên không cần quyền quản trị.
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
UsePreviousAppDir=ShouldUseSavedDir
DefaultGroupName={#AppName}
DisableWelcomePage=no
DisableProgramGroupPage=yes
AlwaysShowDirOnReadyPage=yes
AllowUNCPath=no
AllowNetworkDrive=no

MinVersion=10.0.17763
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; App được báo tự đóng ở phần [Code]. Đây là cách dự phòng của Windows.
CloseApplications=yes
RestartApplications=no
SetupMutex=SnippingToolSetup.{#AppGuid}

Compression=lzma2/ultra64
SolidCompression=yes
LZMAUseSeparateProcess=yes

WizardStyle=modern dynamic
SetupIconFile=..\Assets\SnippingTool.ico
WizardSmallImageFile=wizard-small.png
WizardSmallImageFileDynamicDark=wizard-small.png
WizardImageFile=wizard.png
WizardImageFileDynamicDark=wizard.png
WizardImageBackColor=#17181C
WizardImageBackColorDynamicDark=#17181C
; Có thêm số phiên bản để không nhầm với Snipping Tool của Windows trong Settings > Apps.
UninstallDisplayName={#AppName} {#AppVersion}
UninstallDisplayIcon={app}\{#AppExe}

[Languages]
Name: "vi"; MessagesFile: "compiler:Default.isl,Vietnamese.isl"

[Messages]
FinishedLabel=[name] đã được cài lên máy của bạn.%n%nBấm Ctrl+Alt+S để chụp. App chạy nền và có biểu tượng ở khay hệ thống, cạnh đồng hồ.%n%nMuốn gỡ app, bạn bấm chuột phải vào biểu tượng đó rồi chọn Gỡ cài đặt.

[Tasks]
Name: "autostart"; Description: "Tự mở {#AppName} khi đăng nhập Windows"

[Files]
Source: "{#AppDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\Gỡ cài đặt {#AppName}"; Filename: "{uninstallexe}"; WorkingDir: "{%TEMP}"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#RunValue}"; ValueData: """{app}\{#AppExe}"" --autostart"; Flags: uninsdeletevalue; Tasks: autostart
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "{#RunValue}"; Flags: deletevalue; Tasks: not autostart

[Run]
Filename: "{app}\{#AppExe}"; Description: "Mở {#AppName} ngay"; Flags: nowait postinstall skipifsilent
Filename: "https://aka.ms/vc14/vc_redist.x64.exe"; Description: "Tải Visual C++ Runtime của Microsoft (máy đang thiếu, cần để lấy chữ từ ảnh)"; Flags: shellexec nowait postinstall skipifsilent; Check: not HasCppRuntime
Filename: "{app}\{#AppExe}"; Flags: nowait; Check: ShouldReopenAfterSilentSetup

; Chỉ xóa các thư mục con do app tạo. Không xóa cả thư mục cài đặt, vì trong đó
; có thể có file riêng của người dùng.
[UninstallDelete]
Type: filesandordirs; Name: "{app}\dotnet"
Type: filesandordirs; Name: "{app}\tessdata"
Type: filesandordirs; Name: "{app}\x64"
Type: dirifempty; Name: "{app}"

[Code]
const
  EVENT_MODIFY_STATE = $0002;
  GENERIC_READ_WRITE = $C0000000;
  OPEN_EXISTING = 3;
  INVALID_FILE_ATTRIBUTES = $FFFFFFFF;
  ERROR_ACCESS_DENIED = 5;
  ERROR_SHARING_VIOLATION = 32;
  ERROR_LOCK_VIOLATION = 33;
  ERROR_UNTRUSTED_MOUNT_POINT = 448;
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{{#AppGuid}}_is1';
  WindowsKey = 'Software\Microsoft\Windows\CurrentVersion\';
  TrayKey = 'Control Panel\NotifyIconSettings';

var
  InstalledVersion: String; { Ví dụ 'v01'. Rỗng nếu máy chưa cài app. }
  SavedDir: String; { Nơi cài lần trước, theo registry. Rỗng nếu chưa cài lần nào. }
  IgnoreSavedDir: Boolean;
  AppWasRunning: Boolean;

function OpenEvent(Access: LongWord; Inherit: BOOL; Name: String): THandle;
  external 'OpenEventW@kernel32.dll stdcall';
function SetEvent(Handle: THandle): BOOL;
  external 'SetEvent@kernel32.dll stdcall';
function CloseHandle(Handle: THandle): BOOL;
  external 'CloseHandle@kernel32.dll stdcall';
function CreateFile(FileName: String; Access, Share, Security, Creation, Flags: LongWord; Template: THandle): THandle;
  external 'CreateFileW@kernel32.dll stdcall';
function GetFileAttributes(FileName: String): LongWord;
  external 'GetFileAttributesW@kernel32.dll stdcall';

{ ---------------------------------------------------------------- Đóng app }

function IsAppRunning: Boolean;
begin
  Result := CheckForMutexes('{#RunningMutex}');
end;

{ Mã lỗi của Windows khi mở file để ghi. Bằng 0 nếu mở được hoặc không có file.
  File .exe đang chạy sẽ trả về lỗi 32. }
function GetWriteError(const FileName: String): LongInt;
var
  Handle: THandle;
begin
  Result := 0;
  if not FileExists(FileName) then
    Exit;
  Handle := CreateFile(FileName, GENERIC_READ_WRITE, 0, 0, OPEN_EXISTING, 0, 0);
  if Handle = THandle(-1) then
    Result := DLLGetLastError
  else
    CloseHandle(Handle);
end;

{ Windows chặn bộ cài đi qua liên kết thư mục (junction) do tài khoản thường tạo ra. }
function IsBlockedByWindows(const FileName: String): Boolean;
begin
  Result := False;
  if GetFileAttributes(FileName) = INVALID_FILE_ATTRIBUTES then
    Result := DLLGetLastError = ERROR_UNTRUSTED_MOUNT_POINT;
end;

function BlockedMessage(const Dir: String): String;
begin
  Result := 'Windows không cho mở thư mục sau, vì thư mục này đã được chuyển sang nơi khác bằng liên kết (junction):' + #13#10 +
    Dir + #13#10#13#10 +
    'Hãy xóa liên kết và chuyển thư mục về chỗ cũ, hoặc tạo lại liên kết bằng quyền quản trị. Sau đó chạy lại chương trình này.';
end;

procedure AskAppToClose;
var
  Handle: THandle;
begin
  Handle := OpenEvent(EVENT_MODIFY_STATE, False, '{#ExitEvent}');
  if Handle <> 0 then
  begin
    SetEvent(Handle);
    CloseHandle(Handle);
  end;
end;

{ Báo app tự đóng rồi đợi tối đa 10 giây, cho tới khi Windows trả lại các file của app.
  Báo lại nhiều lần, vì app có thể vừa mở và chưa kịp nhận tín hiệu đầu tiên.
  Trả về chuỗi rỗng nếu đã đóng được app, hoặc lý do nếu chưa đóng được. }
function CloseRunningApp(const Dir: String): String;
var
  ExePath: String;
  Error: LongInt;
  I: Integer;
begin
  Result := '';
  ExePath := AddBackslash(Dir) + '{#AppExe}';
  for I := 1 to 100 do
  begin
    Error := GetWriteError(ExePath);
    if not IsAppRunning and (Error = 0) then
      Exit;
    AskAppToClose;
    Sleep(100);
  end;

  Log('Chua dong duoc app. Ma loi khi mo file: ' + IntToStr(Error));
  if IsAppRunning then
    Result := 'Chưa đóng được {#AppName}. Hãy bấm chuột phải vào biểu tượng của app ở khay hệ thống, rồi chọn Thoát.'
  else if (Error = ERROR_SHARING_VIOLATION) or (Error = ERROR_LOCK_VIOLATION) then
    Result := 'Có chương trình khác đang dùng file sau:' + #13#10 + ExePath + #13#10#13#10 +
      'Hãy đóng chương trình đó. {#AppName} cũng có thể đang mở ở một tài khoản Windows khác.'
  else if Error = ERROR_ACCESS_DENIED then
    Result := 'Không có quyền thay đổi file sau:' + #13#10 + ExePath + #13#10#13#10 +
      'Nếu file đang đặt là Chỉ đọc (Read-only), hãy bỏ chọn mục đó. Nếu app nằm trong Program Files, ' +
      'hãy chạy chương trình này bằng quyền quản trị.'
  else
    Result := 'Không mở được file sau (lỗi ' + IntToStr(Error) + '):' + #13#10 + ExePath;
end;

{ --------------------------------------------------------------- Cài đặt }

{ Đổi 'v01' thành 1. }
function ReleaseOf(const Version: String): Integer;
begin
  Result := StrToIntDef(Copy(Version, 2, Length(Version) - 1), 0);
end;

function HasCppRuntime: Boolean;
begin
  Result := FileExists(ExpandConstant('{sys}\vcruntime140.dll')) and
    FileExists(ExpandConstant('{sys}\vcruntime140_1.dll')) and
    FileExists(ExpandConstant('{sys}\msvcp140.dll'));
end;

function ShouldReopenAfterSilentSetup: Boolean;
begin
  Result := WizardSilent and AppWasRunning;
end;

function IsEmptyDir(const Dir: String): Boolean;
var
  FindRec: TFindRec;
begin
  Result := True;
  if FindFirst(AddBackslash(Dir) + '*', FindRec) then
  try
    repeat
      if (FindRec.Name <> '.') and (FindRec.Name <> '..') then
        Result := False;
    until not Result or not FindNext(FindRec);
  finally
    FindClose(FindRec);
  end;
end;

{ Windows không mở được file nếu cả đường dẫn dài từ 260 ký tự trở lên. }
function IsPathTooLong(const Dir: String): Boolean;
begin
  Result := Length(RemoveBackslash(Dir)) > {#MaxDirLength};
end;

function IsSameDir(const A, B: String): Boolean;
begin
  Result := AnsiLowercase(RemoveBackslash(A)) = AnsiLowercase(RemoveBackslash(B));
end;

{ Thư mục có thông tin gỡ cài đặt của bộ cài hay không.
  Khi OnlyFinished = True, bỏ qua file 0 byte của một lần cài bị ngắt giữa chừng. }
function HasUninstallData(const Dir: String; OnlyFinished: Boolean): Boolean;
var
  FindRec: TFindRec;
begin
  Result := False;
  if FindFirst(AddBackslash(Dir) + 'unins???.dat', FindRec) then
  try
    repeat
      if not OnlyFinished or (FindRec.SizeLow > 0) or (FindRec.SizeHigh > 0) then
        Result := True;
    until Result or not FindNext(FindRec);
  finally
    FindClose(FindRec);
  end;
end;

function ShouldUseSavedDir: Boolean;
begin
  Result := not IgnoreSavedDir;
end;

{ Kiểm tra thư mục cài lần trước. Trả về False nếu phải dừng cài đặt. }
function CheckSavedDir: Boolean;
var
  Text: String;
begin
  Result := True;
  if not RegQueryStringValue(HKCU, UninstallKey, 'Inno Setup: App Path', SavedDir) then
    SavedDir := '';
  if SavedDir = '' then
    Exit;

  if IsBlockedByWindows(AddBackslash(SavedDir) + '{#AppExe}') then
  begin
    Log('Windows chan lien ket thu muc: ' + SavedDir);
    if not WizardSilent then
      MsgBox(BlockedMessage(SavedDir), mbError, MB_OK);
    Result := False;
    Exit;
  end;

  { Ổ đĩa bị rút ra hoặc bị khóa. Không tự cài sang chỗ khác, vì bản cũ có thể vẫn còn trên ổ đó. }
  if (ExpandConstant('{param:DIR|}') = '') and not DirExists(AddBackslash(ExtractFileDrive(SavedDir))) then
  begin
    Log('Khong mo duoc o dia cua ban da cai: ' + SavedDir);
    Text := '{#AppName} đã được cài ở thư mục sau, nhưng hiện không mở được ổ đĩa này:' + #13#10 + SavedDir + #13#10#13#10 +
      'Nếu ổ đĩa chỉ bị rút ra hoặc bị khóa, hãy bấm Không, mở lại ổ đĩa rồi chạy lại bộ cài.' + #13#10#13#10 +
      'Bạn có muốn cài vào thư mục khác không? Nếu bản cũ vẫn còn trên ổ đĩa đó, bạn sẽ phải tự xóa.';
    Result := False;
    if not WizardSilent then
      Result := MsgBox(Text, mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
    IgnoreSavedDir := Result;
    if IgnoreSavedDir then
      SavedDir := '';
  end;
end;

function InitializeSetup: Boolean;
var
  Text: String;
begin
  Result := CheckSavedDir;
  if not Result then
    Exit;

  if (SavedDir <> '') and FileExists(AddBackslash(SavedDir) + '{#AppExe}') then
    RegQueryStringValue(HKCU, UninstallKey, 'DisplayVersion', InstalledVersion);

  { Không cài bản cũ đè lên bản mới hơn. }
  if ReleaseOf(InstalledVersion) > {#Major} then
  begin
    Text := 'Máy bạn đang có {#AppName} ' + InstalledVersion + ', mới hơn bản {#AppVersion} này, nên không cần cài nữa.' + #13#10#13#10 +
      'Nếu vẫn muốn dùng bản {#AppVersion}, bạn hãy gỡ bản đang có trước.';
    Log(Text);
    if not WizardSilent then
      MsgBox(Text, mbInformation, MB_OK);
    Result := False;
  end;
end;

procedure InitializeWizard;
begin
  if InstalledVersion = '' then
    Exit;

  if ReleaseOf(InstalledVersion) = {#Major} then
  begin
    WizardForm.WelcomeLabel1.Caption := 'Cài lại {#AppName}';
    WizardForm.WelcomeLabel2.Caption := 'Máy bạn đã có bản {#AppVersion}. Bộ cài sẽ cài lại đúng bản này.';
  end
  else
  begin
    WizardForm.WelcomeLabel1.Caption := 'Cập nhật {#AppName}';
    WizardForm.WelcomeLabel2.Caption := 'Bộ cài sẽ cập nhật từ bản ' + InstalledVersion + ' lên {#AppVersion}. Bạn không cần gỡ bản cũ.';
  end;
  WizardForm.WelcomeLabel2.Caption := WizardForm.WelcomeLabel2.Caption + #13#10#13#10 + SetupMessage(msgClickNext);
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpReady) and (InstalledVersion <> '') and (ReleaseOf(InstalledVersion) < {#Major}) then
  begin
    WizardForm.PageNameLabel.Caption := 'Sẵn sàng cập nhật';
    WizardForm.PageDescriptionLabel.Caption := 'Bộ cài đã sẵn sàng cập nhật {#AppName} lên {#AppVersion}.';
    WizardForm.ReadyLabel.Caption := 'Bấm Cập nhật để bắt đầu, hoặc bấm Quay lại nếu muốn xem hay đổi tùy chọn.';
    WizardForm.NextButton.Caption := '&Cập nhật';
  end;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  Dir: String;
begin
  Result := True;

  { Chỉ cài vào thư mục trống hoặc thư mục đã cài app, để lúc gỡ không lẫn với file khác. }
  if CurPageID = wpSelectDir then
  begin
    Dir := WizardDirValue;
    if IsPathTooLong(Dir) then
    begin
      Log('Duong dan qua dai: ' + Dir);
      if not WizardSilent then
        MsgBox('Đường dẫn này quá dài:' + #13#10 + Dir + #13#10#13#10 +
          'Hãy chọn thư mục có đường dẫn không quá {#MaxDirLength} ký tự.', mbError, MB_OK);
      Result := False;
    end
    else if DirExists(Dir) and not IsEmptyDir(Dir) and not ((SavedDir <> '') and IsSameDir(Dir, SavedDir)) then
    begin
      if not FileExists(AddBackslash(Dir) + '{#AppExe}') or not HasUninstallData(Dir, False) then
      begin
        Log('Thu muc da co file khac: ' + Dir);
        if not WizardSilent then
          MsgBox('Thư mục này đã có file khác:' + #13#10 + Dir + #13#10#13#10 +
            'Hãy chọn một thư mục trống, để sau này gỡ app không ảnh hưởng tới các file đó.', mbError, MB_OK);
        Result := False;
      end
      else if HasUninstallData(Dir, True) then
      begin
        { App có ở đây nhưng không phải do tài khoản này cài, hoặc Windows đã được cài lại. }
        Log('Thu muc co ban cai khong thuoc tai khoan nay: ' + Dir);
        Result := False;
        if not WizardSilent then
          Result := MsgBox('Thư mục này đã có {#AppName}, nhưng không phải do tài khoản Windows này cài:' + #13#10 + Dir + #13#10#13#10 +
            'Nếu app là của người khác dùng chung máy, việc cài hoặc gỡ app ở đây sẽ ảnh hưởng tới họ. ' +
            'Bạn vẫn muốn cài vào thư mục này chứ?', mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
      end;
    end;
  end;

  if (CurPageID = wpReady) and IsAppRunning and not WizardSilent then
    Result := MsgBox('{#AppName} đang chạy. Bộ cài sẽ đóng app để tiếp tục.' + #13#10#13#10 +
      'Các ảnh đang ghim hoặc đang chỉnh sửa mà chưa lưu sẽ mất. Bạn có muốn tiếp tục không?',
      mbConfirmation, MB_YESNO) = IDYES;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';

  { Cài sang thư mục khác sẽ bỏ sót bản cũ trên máy, nên phải gỡ bản cũ trước. }
  if (SavedDir <> '') and DirExists(SavedDir) and not IsSameDir(SavedDir, ExpandConstant('{app}')) then
  begin
    Result := '{#AppName} đang được cài ở:' + #13#10 + SavedDir + #13#10#13#10 +
      'Nếu muốn chuyển sang thư mục khác, bạn hãy gỡ bản này trước rồi cài lại.';
    Exit;
  end;

  if IsPathTooLong(ExpandConstant('{app}')) then
  begin
    Result := 'Đường dẫn cài đặt quá dài:' + #13#10 + ExpandConstant('{app}') + #13#10#13#10 +
      'Bạn hãy gỡ bản đang có rồi cài lại vào thư mục có đường dẫn không quá {#MaxDirLength} ký tự.';
    Exit;
  end;

  AppWasRunning := IsAppRunning;
  Result := CloseRunningApp(ExpandConstant('{app}'));
  if Result <> '' then
    Result := Result + #13#10#13#10 + 'Sau đó, hãy chạy lại bộ cài.';
end;

{ Xóa file 0 byte mà một lần cài bị ngắt giữa chừng để lại, nếu không lúc gỡ sẽ còn sót file này. }
procedure DeleteEmptyUninstallData(const Dir: String);
var
  FindRec: TFindRec;
begin
  if FindFirst(AddBackslash(Dir) + 'unins???.dat', FindRec) then
  try
    repeat
      if (FindRec.SizeLow = 0) and (FindRec.SizeHigh = 0) then
        DeleteFile(AddBackslash(Dir) + FindRec.Name);
    until not FindNext(FindRec);
  finally
    FindClose(FindRec);
  end;
end;

{ Xóa các bản .NET cũ mà bản cài trước để lại. }
procedure DeleteOtherVersions(const Dir: String);
var
  FindRec: TFindRec;
begin
  if FindFirst(AddBackslash(Dir) + '*', FindRec) then
  try
    repeat
      if ((FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0) and (FindRec.Name <> '.') and
        (FindRec.Name <> '..') and (FindRec.Name <> '{#RuntimeVersion}') then
        DelTree(AddBackslash(Dir) + FindRec.Name, True, True, True);
    until not FindNext(FindRec);
  finally
    FindClose(FindRec);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then
    DeleteEmptyUninstallData(ExpandConstant('{app}'));

  if CurStep = ssPostInstall then
  begin
    DeleteOtherVersions(ExpandConstant('{app}\dotnet\host\fxr'));
    DeleteOtherVersions(ExpandConstant('{app}\dotnet\shared\Microsoft.NETCore.App'));
    DeleteOtherVersions(ExpandConstant('{app}\dotnet\shared\Microsoft.WindowsDesktop.App'));
  end;
end;

{ ----------------------------------------------------------- Gỡ cài đặt }

{ Xóa khóa Key trong Root, rồi xóa tiếp các khóa cha nếu chúng đã trống. }
procedure DeleteKeyAndEmptyParents(const Root: String; Key: String);
var
  I: Integer;
begin
  RegDeleteKeyIncludingSubkeys(HKCU, Root + '\' + Key);
  repeat
    I := Length(Key);
    while (I > 0) and (Key[I] <> '\') do
      I := I - 1;
    Key := Copy(Key, 1, I - 1);
  until (Key = '') or not RegDeleteKeyIfEmpty(HKCU, Root + '\' + Key);
end;

function ReplacePrefix(const Path, Prefix, NewPrefix: String): String;
begin
  Result := Path;
  if AnsiLowercase(Copy(Path, 1, Length(Prefix))) = AnsiLowercase(Prefix) then
    Result := NewPrefix + Copy(Path, Length(Prefix) + 1, Length(Path));
end;

{ Với app nằm trong Program Files, Windows thường ghi mã thư mục thay cho đường dẫn đầy đủ. }
function ToWindowsPath(const Path: String): String;
begin
  Result := ReplacePrefix(Path, AddBackslash(ExpandConstant('{commonpf64}')), '{6D809377-6AF0-444B-8957-A3773F02200E}\');
  if Result = Path then
    Result := ReplacePrefix(Path, AddBackslash(ExpandConstant('{commonpf32}')), '{7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E}\');
end;

procedure DeleteStartMenuRecord(const FileName: String);
begin
  DeleteKeyAndEmptyParents(WindowsKey + 'Start\TileProperties', 'W~' + FileName);
  if ToWindowsPath(FileName) <> FileName then
    DeleteKeyAndEmptyParents(WindowsKey + 'Start\TileProperties', 'W~' + ToWindowsPath(FileName));
end;

{ Xóa những gì Windows tự lưu về app. Chỉ xóa mục có đúng tên hoặc đúng đường dẫn của app.
  Không đụng tới dữ liệu Windows dùng chung cho nhiều app, như CloudStore và UFH của Start menu. }
procedure DeleteWindowsRecords(const ExePath: String);
var
  Ids: TArrayOfString;
  Path, Aumid: String;
  I: Integer;
begin
  RegDeleteValue(HKCU, WindowsKey + 'Explorer\StartupApproved\Run', '{#RunValue}');
  RegDeleteValue(HKCU, WindowsKey + 'RunNotification', 'StartupTNoti{#RunValue}');
  DeleteStartMenuRecord(ExePath);
  DeleteStartMenuRecord(ExpandConstant('{uninstallexe}'));

  if not RegGetSubkeyNames(HKCU, TrayKey, Ids) then
    Exit;
  for I := 0 to GetArrayLength(Ids) - 1 do
    if RegQueryStringValue(HKCU, TrayKey + '\' + Ids[I], 'ExecutablePath', Path) and
      ((AnsiLowercase(Path) = AnsiLowercase(ExePath)) or
       (AnsiLowercase(Path) = AnsiLowercase(ToWindowsPath(ExePath)))) then
    begin
      Aumid := 'NotifyIconGeneratedAumid_' + Ids[I];
      RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Classes\AppUserModelId\' + Aumid);
      RegDeleteKeyIncludingSubkeys(HKCU, WindowsKey + 'Notifications\Settings\' + Aumid);
      RegDeleteKeyIncludingSubkeys(HKCU, TrayKey + '\' + Ids[I]);
    end;
end;

{ Dừng trước khi gỡ nếu Windows chặn thư mục của app, để không gỡ dở dang. }
function InitializeUninstall: Boolean;
begin
  Result := not IsBlockedByWindows(ExpandConstant('{app}\{#AppExe}'));
  if not Result then
  begin
    Log('Windows chan lien ket thu muc: ' + ExpandConstant('{app}'));
    if not UninstallSilent then
      MsgBox(BlockedMessage(ExpandConstant('{app}')), mbError, MB_OK);
  end;
end;

procedure CloseAppOrAbort;
var
  Problem: String;
begin
  repeat
    Problem := CloseRunningApp(ExpandConstant('{app}'));
    if Problem = '' then
      Exit;
    if UninstallSilent then
      Abort;
    if MsgBox(Problem + #13#10#13#10 + 'Sau đó, hãy bấm Thử lại.', mbError, MB_RETRYCANCEL) <> IDRETRY then
      Abort;
  until False;
end;

procedure ReportRemainingFolder;
var
  Dir: String;
begin
  Dir := ExpandConstant('{app}');
  if DirExists(Dir) then
    RemoveDir(Dir); { Chỉ xóa được khi thư mục đã trống. }
  if not DirExists(Dir) or UninstallSilent then
    Exit;

  if IsEmptyDir(Dir) then
    MsgBox('Đã gỡ {#AppName}, nhưng chưa xóa được thư mục trống sau, vì có thể chương trình khác đang dùng. ' +
      'Bạn có thể tự xóa thư mục này sau:' + #13#10#13#10 + Dir, mbInformation, MB_OK)
  else
    MsgBox('Đã gỡ {#AppName}, nhưng giữ lại thư mục sau, vì trong đó vẫn còn file hoặc thư mục con:' + #13#10#13#10 +
      Dir, mbInformation, MB_OK);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  case CurUninstallStep of
    { Bước này chạy sau khi người dùng đồng ý gỡ và trước khi xóa bất cứ thứ gì. }
    usAppMutexCheck:
      CloseAppOrAbort;

    usPostUninstall:
      begin
        DeleteWindowsRecords(ExpandConstant('{app}\{#AppExe}'));
        ReportRemainingFolder;
      end;
  end;
end;

{ Tên thư mục tạm của bộ gỡ luôn có dạng is-XXXXXXXXXX-uninstall.tmp. }
function IsUninstallTempName(const Name: String): Boolean;
var
  I: Integer;
begin
  Result := (Length(Name) > 17) and (Copy(Name, 1, 3) = 'is-') and
    (Copy(Name, Length(Name) - 13, 14) = '-uninstall.tmp');
  for I := 4 to Length(Name) - 14 do
    if Pos(Name[I], 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789') = 0 then
      Result := False;
end;

{ Windows không cho bộ gỡ tự xóa chính nó, nên nó để lại một thư mục khoảng 5 MB trong Temp.
  Vì vậy, lúc kết thúc, bộ gỡ nhờ cmd.exe của Windows xóa thư mục đó ngay sau khi nó thoát.
  Chỉ truyền tên thư mục đã kiểm tra ở trên và chạy ngay trong Temp, nên không thể xóa nhầm chỗ khác. }
procedure DeinitializeUninstall;
var
  Dir, Name: String;
  ResultCode: Integer;
begin
  Dir := ExtractFileDir(ParamStr(0));
  Name := ExtractFileName(Dir);
  if not IsUninstallTempName(Name) or (CompareText(ExtractFileName(ParamStr(0)), '_unins.tmp') <> 0) then
  begin
    Log('Khong phai thu muc tam cua bo go: ' + ParamStr(0));
    Exit;
  end;

  { Thử mỗi giây một lần, tối đa 60 lần. Luôn xóa _unins.tmp trước, rồi mới xóa thư mục.
    Nhờ vậy, nếu không xóa được thì file đánh dấu của Inno Setup vẫn còn, và một lần gỡ sau
    có thể dọn tiếp. Phải có ngoặc quanh từng lệnh if, nếu không cmd.exe sẽ bỏ qua lệnh đợi. }
  Exec(ExpandConstant('{sys}\cmd.exe'),
    '/D /C for /L %i in (1,1,60) do @(del /f /q ' + Name + '\_unins.tmp 2>nul & ' +
    '(if not exist ' + Name + '\_unins.tmp rd /s /q ' + Name + ' 2>nul) & ' +
    '(if not exist ' + Name + ' exit) & ' +
    ExpandConstant('{sys}\ping.exe') + ' -n 2 127.0.0.1 >nul)',
    ExtractFileDir(Dir), SW_HIDE, ewNoWait, ResultCode);
end;
