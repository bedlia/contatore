; Installer Contatore: installazione per utente corrente, senza permessi di amministratore.
; Lingua: quella di Windows se italiano, altrimenti inglese (prima lingua inserita).
Unicode true
!include "MUI2.nsh"
!include "StrFunc.nsh"
${StrStr}
${UnStrStr}

!define APPNAME "Contatore"
!define VERSION "2.4.0"
!define UNINSTKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}"

Name "${APPNAME}"
OutFile "out\Contatore-Setup-${VERSION}.exe"
InstallDir "$LOCALAPPDATA\Programs\${APPNAME}"
InstallDirRegKey HKCU "Software\${APPNAME}" "InstallDir"
RequestExecutionLevel user
SetCompressor /SOLID lzma
BrandingText " "

VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=0 "ProductName" "${APPNAME}"
VIAddVersionKey /LANG=0 "FileDescription" "${APPNAME} Setup"
VIAddVersionKey /LANG=0 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=0 "ProductVersion" "${VERSION}"
VIAddVersionKey /LANG=0 "LegalCopyright" ""

!define MUI_ICON "app.ico"
!define MUI_UNICON "app.ico"
!define MUI_FINISHPAGE_RUN "$INSTDIR\Contatore.exe"
!define MUI_FINISHPAGE_RUN_TEXT "$(AvviaApp)"

!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Italian"

LangString AvviaApp ${LANG_ENGLISH} "Launch ${APPNAME}"
LangString AvviaApp ${LANG_ITALIAN} "Avvia ${APPNAME}"
LangString SezDesktop ${LANG_ENGLISH} "Desktop shortcut"
LangString SezDesktop ${LANG_ITALIAN} "Collegamento sul desktop"
LangString AppAperta ${LANG_ENGLISH} "${APPNAME} is running and will be closed to continue.$\n$\nYour counters are already saved."
LangString AppAperta ${LANG_ITALIAN} "${APPNAME} è aperto e verrà chiuso per proseguire.$\n$\nI contatori sono già salvati."

; Se l'app è aperta: avvisa e chiudila (prima in modo pulito, poi forzando)
!macro ChiudiApp PREFISSO
Function ${PREFISSO}ChiudiApp
  StrCpy $3 0
  ricontrolla:
    nsExec::ExecToStack 'tasklist /FI "IMAGENAME eq Contatore.exe" /NH'
    Pop $0
    Pop $1
    !if "${PREFISSO}" == "un."
      ${UnStrStr} $2 $1 "Contatore.exe"
    !else
      ${StrStr} $2 $1 "Contatore.exe"
    !endif
    StrCmp $2 "" fine
    IntCmp $3 0 0 forza forza
    MessageBox MB_OKCANCEL|MB_ICONINFORMATION "$(AppAperta)" IDOK chiudi
    Quit
  chiudi:
    nsExec::Exec 'taskkill /IM Contatore.exe'
    StrCpy $3 1
    Sleep 2000
    Goto ricontrolla
  forza:
    IntCmp $3 3 fine
    nsExec::Exec 'taskkill /F /IM Contatore.exe'
    IntOp $3 $3 + 1
    Sleep 1500
    Goto ricontrolla
  fine:
FunctionEnd
!macroend
!insertmacro ChiudiApp ""
!insertmacro ChiudiApp "un."

Function .onInit
  Call ChiudiApp
FunctionEnd

Function un.onInit
  Call un.ChiudiApp
FunctionEnd

Section "${APPNAME}" SecMain
  SectionIn RO
  SetOutPath "$INSTDIR"
  File "out\Contatore.exe"
  Delete "$INSTDIR\Disinstalla.exe" ; nome usato dalle versioni precedenti
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\${APPNAME}.lnk" "$INSTDIR\Contatore.exe"

  ; Voce in "App installate" di Windows
  WriteRegStr HKCU "Software\${APPNAME}" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTKEY}" "DisplayName" "${APPNAME}"
  WriteRegStr HKCU "${UNINSTKEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINSTKEY}" "DisplayIcon" "$INSTDIR\Contatore.exe"
  WriteRegStr HKCU "${UNINSTKEY}" "Publisher" "${APPNAME}"
  WriteRegStr HKCU "${UNINSTKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNINSTKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTKEY}" "NoRepair" 1
  WriteRegDWORD HKCU "${UNINSTKEY}" "EstimatedSize" 150
SectionEnd

Section "$(SezDesktop)" SecDesktop
  CreateShortcut "$DESKTOP\${APPNAME}.lnk" "$INSTDIR\Contatore.exe"
SectionEnd

Section "Uninstall"
  Delete "$INSTDIR\Contatore.exe"
  Delete "$INSTDIR\Uninstall.exe"
  Delete "$INSTDIR\Disinstalla.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\${APPNAME}.lnk"
  Delete "$DESKTOP\${APPNAME}.lnk"
  DeleteRegKey HKCU "${UNINSTKEY}"
  DeleteRegKey HKCU "Software\${APPNAME}"
  ; I dati in %APPDATA%\Contatore vengono rimossi insieme all'app
  RMDir /r "$APPDATA\${APPNAME}"
SectionEnd
