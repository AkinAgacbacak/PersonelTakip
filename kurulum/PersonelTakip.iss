; Personel Takip - Inno Setup 6 kurulum betiği
;
; 1) Yayın klasörünü hazırlayın (depo kökünde):
;    dotnet publish PersonelTakip/PersonelTakip.UI -c Release -r win-x64 --self-contained true -p:DebugType=none -p:SatelliteResourceLanguages=tr -o kurulum/yayin
; 2) Betiği derleyin:
;    ISCC.exe kurulum/PersonelTakip.iss
; Kurulum dosyası kurulum/cikti klasöründe oluşur.
#ifndef Yayin
  #define Yayin "yayin"
#endif
#define Ad "Personel Takip"
#define Exe "PersonelTakip.UI.exe"

[Setup]
AppId={{C41E8A57-93D2-4B60-8F1C-5E7A2D9B0C36}
AppName={#Ad}
AppVersion=1.0
AppVerName={#Ad} 1.0
DefaultDirName={autopf}\{#Ad}
DisableProgramGroupPage=yes
DisableWelcomePage=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
OutputDir=cikti
OutputBaseFilename=PersonelTakipKurulum
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#Exe}

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "masaustu"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#Yayin}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#Ad}"; Filename: "{app}\{#Exe}"
Name: "{autodesktop}\{#Ad}"; Filename: "{app}\{#Exe}"; Tasks: masaustu

[Run]
Filename: "{app}\{#Exe}"; Description: "{cm:LaunchProgram,{#Ad}}"; Flags: nowait postinstall skipifsilent

; Kaldırma yalnızca program dosyalarını siler; LocalDB'deki PersonelTakip veritabanı korunur.

[Code]
function LocalDbVar: Boolean;
var
  Surumler: TArrayOfString;
begin
  Result := RegGetSubkeyNames(HKLM64, 'SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions', Surumler)
    and (GetArrayLength(Surumler) > 0);
end;

function InitializeSetup: Boolean;
var
  Kod: Integer;
begin
  Result := True;
  if not LocalDbVar then
    if SuppressibleMsgBox('Bu bilgisayarda SQL Server LocalDB bulunamadı. Uygulama LocalDB olmadan açılmaz.' + #13#10#13#10 +
      'Microsoft''un indirme sayfası şimdi açılsın mı? Kurulum her iki durumda da devam eder.',
      mbConfirmation, MB_YESNO, IDNO) = IDYES then
      ShellExec('open', 'https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb', '', '', SW_SHOWNORMAL, ewNoWait, Kod);
end;
