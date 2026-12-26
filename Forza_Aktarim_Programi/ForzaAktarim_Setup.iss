; =====================================================================
; Forza Aktarım Programı - Inno Setup 6 Kurulum Scripti
; =====================================================================

#define MyAppName "Forza Aktarım Programı"
#define MyAppVersion "2.8.14"
#define MyAppPublisher "Vega Yazılım / Forza"
#define MyAppExeName "ForzaAktarimProgrami.exe"
#define MyAppIcon "forza_solmenu_ust_icon.d80cc44d.ico"

[Setup]
; Benzersiz GUID - güncellemelerde aynı klasörü tanır
AppId={{9C57B439-0DF3-4F8A-B8B7-B171A5E12E99}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} V.{#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName=C:\ForzaAktarimProgrami
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
OutputDir=Kurulum_Output
OutputBaseFilename=ForzaAktarim_Kurulum
SetupIconFile={#MyAppIcon}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName} (Kaldır)
CloseApplications=yes
RestartApplications=no
DisableWelcomePage=no

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce

[Files]
; Ana uygulama ve yapılandırma
Source: "ForzaAktarim\bin\Release\ForzaAktarimProgrami.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "ForzaAktarimService\bin\Release\ForzaAktarimService.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "ForzaAktarim\bin\Release\ForzaAktarimProgrami.exe.config"; DestDir: "{app}"; Flags: onlyifdoesntexist
Source: "ForzaVegaSql.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "ForzaAktarim\bin\Release\Newtonsoft.Json.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyAppIcon}"; DestDir: "{app}"; Flags: ignoreversion
Source: "BAYI_KULLANIM_KILAVUZU_VE_SURUM_NOTLARI.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppIcon}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppIcon}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Mevcut SQL bağlantı dosyaları silinmez, korunur
Type: dirifempty; Name: "{app}"

[Code]
var
  SqlPage: TWizardPage;
  ChkKeepExisting: TNewCheckBox;
  LblExistingInfo: TLabel;
  LblServer: TLabel;
  TxtServer: TNewEdit;
  LblDb: TLabel;
  TxtDb: TNewEdit;
  LblAuth: TLabel;
  CmbAuth: TNewComboBox;
  LblUser: TLabel;
  TxtUser: TNewEdit;
  LblPass: TLabel;
  TxtPass: TNewEdit;
  ExistingUdlFound: Boolean;

procedure SetSqlInputsEnabled(Enabled: Boolean);
begin
  TxtServer.Enabled := Enabled;
  TxtDb.Enabled := Enabled;
  CmbAuth.Enabled := Enabled;
  if Enabled then
  begin
    TxtServer.Color := clWindow;
    TxtDb.Color := clWindow;
    if CmbAuth.ItemIndex = 1 then
    begin
      TxtUser.Enabled := False;
      TxtPass.Enabled := False;
      TxtUser.Color := clBtnFace;
      TxtPass.Color := clBtnFace;
    end
    else
    begin
      TxtUser.Enabled := True;
      TxtPass.Enabled := True;
      TxtUser.Color := clWindow;
      TxtPass.Color := clWindow;
    end;
  end
  else
  begin
    TxtServer.Color := clBtnFace;
    TxtDb.Color := clBtnFace;
    TxtUser.Enabled := False;
    TxtPass.Enabled := False;
    TxtUser.Color := clBtnFace;
    TxtPass.Color := clBtnFace;
  end;
end;

procedure AuthComboChange(Sender: TObject);
begin
  if not TxtServer.Enabled then Exit;
  if CmbAuth.ItemIndex = 1 then
  begin
    TxtUser.Enabled := False;
    TxtPass.Enabled := False;
    TxtUser.Color := clBtnFace;
    TxtPass.Color := clBtnFace;
  end
  else
  begin
    TxtUser.Enabled := True;
    TxtPass.Enabled := True;
    TxtUser.Color := clWindow;
    TxtPass.Color := clWindow;
  end;
end;

procedure ChkKeepExistingChange(Sender: TObject);
begin
  if ChkKeepExisting.Checked then
  begin
    SetSqlInputsEnabled(False);
    LblExistingInfo.Caption := '✓ Kurulu SQL bağlantı dosyası (ForzaVega.udl) tespit edildi. Eski ayarlarınız aynen korunacaktır.';
  end
  else
  begin
    SetSqlInputsEnabled(True);
    LblExistingInfo.Caption := '⚠ Dikkat: Yeni bağlantı bilgileri girilirse eski ayarlarınız değiştirilecektir!';
  end;
end;

function ExtractUdlValue(const UdlContent, Key: String): String;
var
  P, EndP: Integer;
  SubStr: String;
begin
  Result := '';
  P := Pos(Uppercase(Key) + '=', Uppercase(UdlContent));
  if P > 0 then
  begin
    P := P + Length(Key) + 1;
    SubStr := Copy(UdlContent, P, Length(UdlContent) - P + 1);
    EndP := Pos(';', SubStr);
    if EndP = 0 then
      EndP := Pos(#13, SubStr);
    if EndP = 0 then
      EndP := Pos(#10, SubStr);
    if EndP > 0 then
      Result := Trim(Copy(SubStr, 1, EndP - 1))
    else
      Result := Trim(SubStr);
  end;
end;

procedure InitializeWizard;
begin
  // SQL Server Bağlantı Ayarları Sayfası
  SqlPage := CreateCustomPage(wpSelectDir,
    'SQL Server Bağlantı Ayarları',
    'Veritabanı bağlantı bilgilerini giriniz veya mevcut kurulu ayarlarınızı koruyunuz.');

  // Mevcut Ayarları Koru CheckBox
  ChkKeepExisting := TNewCheckBox.Create(SqlPage);
  ChkKeepExisting.Parent := SqlPage.Surface;
  ChkKeepExisting.Left := 0;
  ChkKeepExisting.Top := 2;
  ChkKeepExisting.Width := 400;
  ChkKeepExisting.Height := 20;
  ChkKeepExisting.Caption := 'Mevcut SQL Bağlantı Ayarlarını Koru (Önerilen - Eski şifre ve ayarlar silinmez)';
  ChkKeepExisting.Checked := True;
  ChkKeepExisting.OnClick := @ChkKeepExistingChange;

  LblExistingInfo := TLabel.Create(SqlPage);
  LblExistingInfo.Parent := SqlPage.Surface;
  LblExistingInfo.Left := 18;
  LblExistingInfo.Top := 24;
  LblExistingInfo.Width := 380;
  LblExistingInfo.Caption := 'Kurulu SQL bağlantı dosyası tespit edildi. Eski ayarlarınız silinmeyecektir.';

  LblServer := TLabel.Create(SqlPage);
  LblServer.Parent := SqlPage.Surface;
  LblServer.Left := 0;
  LblServer.Top := 46;
  LblServer.Caption := 'SQL Server Sunucu Adı (Örn: . veya localhost):';

  TxtServer := TNewEdit.Create(SqlPage);
  TxtServer.Parent := SqlPage.Surface;
  TxtServer.Left := 0;
  TxtServer.Top := 62;
  TxtServer.Width := 380;
  TxtServer.Text := '.';

  LblDb := TLabel.Create(SqlPage);
  LblDb.Parent := SqlPage.Surface;
  LblDb.Left := 0;
  LblDb.Top := 88;
  LblDb.Caption := 'Vega Veritabanı Adı:';

  TxtDb := TNewEdit.Create(SqlPage);
  TxtDb.Parent := SqlPage.Surface;
  TxtDb.Left := 0;
  TxtDb.Top := 104;
  TxtDb.Width := 380;
  TxtDb.Text := 'VEGADB';

  LblAuth := TLabel.Create(SqlPage);
  LblAuth.Parent := SqlPage.Surface;
  LblAuth.Left := 0;
  LblAuth.Top := 130;
  LblAuth.Caption := 'Kimlik Doğrulama Türü:';

  CmbAuth := TNewComboBox.Create(SqlPage);
  CmbAuth.Parent := SqlPage.Surface;
  CmbAuth.Style := csDropDownList;
  CmbAuth.Left := 0;
  CmbAuth.Top := 146;
  CmbAuth.Width := 380;
  CmbAuth.Items.Add('SQL Server Kimlik Doğrulaması (SQL Server Authentication)');
  CmbAuth.Items.Add('Windows Kimlik Doğrulaması (Windows Authentication)');
  CmbAuth.ItemIndex := 0;
  CmbAuth.OnChange := @AuthComboChange;

  LblUser := TLabel.Create(SqlPage);
  LblUser.Parent := SqlPage.Surface;
  LblUser.Left := 0;
  LblUser.Top := 174;
  LblUser.Caption := 'Kullanıcı Adı:';

  TxtUser := TNewEdit.Create(SqlPage);
  TxtUser.Parent := SqlPage.Surface;
  TxtUser.Left := 0;
  TxtUser.Top := 190;
  TxtUser.Width := 185;
  TxtUser.Text := 'sa';

  LblPass := TLabel.Create(SqlPage);
  LblPass.Parent := SqlPage.Surface;
  LblPass.Left := 195;
  LblPass.Top := 174;
  LblPass.Caption := 'Şifre:';

  TxtPass := TNewEdit.Create(SqlPage);
  TxtPass.PasswordChar := '*';
  TxtPass.Parent := SqlPage.Surface;
  TxtPass.Left := 195;
  TxtPass.Top := 190;
  TxtPass.Width := 185;
  TxtPass.Text := '';
end;

// Unicode (UTF-16LE with BOM) dosya oluşturma fonksiyonu (UDL uyumluluğu için)
function StringToUtf16Le(const S: String): AnsiString;
var
  i, code: Integer;
  b1, b2: Byte;
begin
  Result := #$FF#$FE; // UTF-16LE Byte Order Mark
  for i := 1 to Length(S) do
  begin
    code := Ord(S[i]);
    b1 := code mod 256;
    b2 := code div 256;
    Result := Result + Chr(b1) + Chr(b2);
  end;
end;

function BuildUdlContent(const Server, Db, User, Pass: String; WindowsAuth: Boolean): String;
var
  S: String;
begin
  S := '[oledb]' + #13#10 +
       '; Everything after this line is an OLE DB initstring' + #13#10 +
       'Provider=SQLOLEDB.1;';

  if WindowsAuth then
  begin
    S := S + 'Integrated Security=SSPI;';
  end
  else
  begin
    S := S + 'Password=' + Pass + ';Persist Security Info=True;User ID=' + User + ';';
  end;

  S := S + 'Initial Catalog=' + Db + ';Data Source=' + Server + #13#10;
  Result := S;
end;

procedure CurPageChanged(CurPageID: Integer);
var
  TargetDir, UdlPath, ContentStr, Val: String;
  AnsiContent: AnsiString;
begin
  if CurPageID = SqlPage.ID then
  begin
    TargetDir := WizardDirValue;
    if TargetDir = '' then TargetDir := ExpandConstant('{app}');
    if TargetDir = '' then TargetDir := 'C:\ForzaAktarimProgrami';

    UdlPath := AddBackslash(TargetDir) + 'ForzaVega.udl';
    if not FileExists(UdlPath) then
      UdlPath := AddBackslash(TargetDir) + 'ForzaSqlConnect.udl';
    if not FileExists(UdlPath) then
      UdlPath := 'C:\ForzaAktarimProgrami\ForzaVega.udl';
    if not FileExists(UdlPath) then
      UdlPath := 'C:\ForzaAktarimProgrami\ForzaSqlConnect.udl';

    ExistingUdlFound := FileExists(UdlPath);
    if ExistingUdlFound then
    begin
      ChkKeepExisting.Visible := True;
      ChkKeepExisting.Checked := True;
      LblExistingInfo.Visible := True;
      LblExistingInfo.Caption := '✓ Kurulu SQL bağlantı dosyası (ForzaVega.udl) tespit edildi. Eski ayarlarınız aynen korunacaktır.';

      if LoadStringFromFile(UdlPath, AnsiContent) then
      begin
        ContentStr := String(AnsiContent);
        Val := ExtractUdlValue(ContentStr, 'Data Source');
        if Val <> '' then TxtServer.Text := Val;
        Val := ExtractUdlValue(ContentStr, 'Initial Catalog');
        if Val <> '' then TxtDb.Text := Val;
        Val := ExtractUdlValue(ContentStr, 'User ID');
        if Val <> '' then TxtUser.Text := Val;
        Val := ExtractUdlValue(ContentStr, 'Password');
        if Val <> '' then TxtPass.Text := Val;
        if Pos('INTEGRATED SECURITY=SSPI', Uppercase(ContentStr)) > 0 then
          CmbAuth.ItemIndex := 1
        else
          CmbAuth.ItemIndex := 0;
      end;

      SetSqlInputsEnabled(False);
    end
    else
    begin
      ChkKeepExisting.Visible := False;
      ChkKeepExisting.Checked := False;
      LblExistingInfo.Visible := False;
      SetSqlInputsEnabled(True);
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  AppDir, Server, Db, User, Pass, UdlText: String;
  AnsiUdl: AnsiString;
  IsWinAuth: Boolean;
begin
  if CurStep = ssPostInstall then
  begin
    AppDir := ExpandConstant('{app}');

    // Eğer 'Mevcut SQL Bağlantı Ayarlarını Koru' seçiliyse ve eski UDL dosyası varsa DOKUNMA!
    if ChkKeepExisting.Checked and 
       (FileExists(AddBackslash(AppDir) + 'ForzaVega.udl') or 
        FileExists(AddBackslash(AppDir) + 'ForzaSqlConnect.udl') or
        FileExists(AddBackslash(AppDir) + 'Program.udl')) then
    begin
      Log('Mevcut SQL bağlantı ayarları korundu. UDL dosyalarına dokunulmadı.');
    end
    else
    begin
      Server := Trim(TxtServer.Text);
      if Server = '' then Server := '.';
      Db := Trim(TxtDb.Text);
      if Db = '' then Db := 'VEGADB';
      User := Trim(TxtUser.Text);
      if User = '' then User := 'sa';
      Pass := TxtPass.Text;
      IsWinAuth := (CmbAuth.ItemIndex = 1);

      UdlText := BuildUdlContent(Server, Db, User, Pass, IsWinAuth);
      AnsiUdl := StringToUtf16Le(UdlText);

      // ForzaVega.udl (ForzaVegaSql.dll için zorunlu), ForzaSqlConnect.udl ve Program.udl dosyalarını oluştur
      SaveStringToFile(AddBackslash(AppDir) + 'ForzaVega.udl', AnsiUdl, False);
      SaveStringToFile(AddBackslash(AppDir) + 'ForzaSqlConnect.udl', AnsiUdl, False);
      SaveStringToFile(AddBackslash(AppDir) + 'Program.udl', AnsiUdl, False);
    end;
  end;
end;
