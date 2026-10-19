; Установщик «Счёт и акт» (Inno Setup 6). Собирается скриптом build-installer.bat из корня проекта.
; Версию можно задать командой: ISCC.exe /DAppVersion=1.2.0 InvoiceActApp.iss

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#define AppName "Счёт и акт"
#define AppExe "InvoiceActApp.exe"

[Setup]
; AppId — постоянный идентификатор программы. НЕ МЕНЯЙТЕ его: по нему новая версия обновляет старую.
AppId={{9407AD88-42B2-4A00-999A-24EC0B9C239F}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\InvoiceActApp
DisableProgramGroupPage=yes
; Без прав администратора: по умолчанию ставится в профиль пользователя, но можно выбрать «для всех»
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
OutputDir=Output
OutputBaseFilename=InvoiceActApp-Setup-{#AppVersion}
SetupIconFile=..\Assets\app.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Если программа открыта во время обновления — закрыть её
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\bin\publish\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
; Начальные шаблоны: при первом запуске программа сама загрузит их в свою папку данных
Source: "..\Templates\*.docx"; DestDir: "{app}\Templates"; Flags: ignoreversion skipifsourcedoesntexist
Source: "..\Templates\README.txt"; DestDir: "{app}\Templates"; Flags: ignoreversion skipifsourcedoesntexist
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "Запустить «{#AppName}»"; Flags: nowait postinstall skipifsilent

[Code]
// При удалении данные программы (отправители, история, шаблоны) по умолчанию остаются:
// спрашиваем, нужно ли убрать и их. Созданные документы не затрагиваются.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if (CurUninstallStep = usPostUninstall) and not UninstallSilent then
    if MsgBox('Удалить также данные программы: отправителей, историю, шаблоны и настройки?' + #13#10 +
              'Созданные документы останутся на диске.', mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
      DelTree(ExpandConstant('{userappdata}\InvoiceActApp'), True, True, True);
end;
