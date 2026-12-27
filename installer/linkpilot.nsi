; LinkPilot Windows installer (per-user, no admin rights needed)
Unicode true
SetCompressor /SOLID lzma
!include "MUI2.nsh"

!define APP      "LinkPilot"
!ifndef VERSION
  !define VERSION "1.1"  ; the GitHub workflow passes /DVERSION=x.y.z
!endif
!define EXE      "LinkPilot.exe"
!define UNKEY    "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP}"

Name "${APP}"
OutFile "..\dist\LinkPilot-Setup-${VERSION}.exe"
InstallDir "$LOCALAPPDATA\Programs\${APP}"
InstallDirRegKey HKCU "${UNKEY}" "InstallLocation"
RequestExecutionLevel user
BrandingText "${APP} ${VERSION}"

!ifndef VIVERSION
  !define VIVERSION "${VERSION}.0.0"  ; four parts, as Windows wants them (the workflow passes it)
!endif
VIProductVersion "${VIVERSION}"
VIAddVersionKey "ProductName" "${APP}"
VIAddVersionKey "FileDescription" "${APP} Setup"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "Copyright (c) 2026 Md Mostakim Alam"
VIAddVersionKey "CompanyName" "Md Mostakim Alam"

!define MUI_ICON   "..\LinkPilot.ico"
!define MUI_UNICON "..\LinkPilot.ico"
!define MUI_ABORTWARNING
; the last page offers to register LinkPilot and open Windows' default-apps settings
!define MUI_FINISHPAGE_RUN "$INSTDIR\${EXE}"
!define MUI_FINISHPAGE_RUN_PARAMETERS "--register"
!define MUI_FINISHPAGE_RUN_TEXT "Set LinkPilot as the default browser now"
!define MUI_FINISHPAGE_SHOWREADME ""
!define MUI_FINISHPAGE_SHOWREADME_TEXT "Create a desktop shortcut"
!define MUI_FINISHPAGE_SHOWREADME_FUNCTION DesktopShortcut
!define MUI_FINISHPAGE_SHOWREADME_NOTCHECKED   ; runs in the background: a desktop shortcut is rarely needed

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Section "Install"
  SetOutPath "$INSTDIR"
  File "..\dist\app\${EXE}"
  WriteUninstaller "$INSTDIR\Uninstall ${APP}.exe"

  ; LinkPilot runs only when a link is clicked; this shortcut sets it as the default browser again
  CreateShortCut "$SMPROGRAMS\${APP} - set as default browser.lnk" "$INSTDIR\${EXE}" "--register" "$INSTDIR\${EXE}" 0

  WriteRegStr HKCU "${UNKEY}" "DisplayName" "${APP}"
  WriteRegStr HKCU "${UNKEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNKEY}" "Publisher" "Md Mostakim Alam"
  WriteRegStr HKCU "${UNKEY}" "DisplayIcon" "$INSTDIR\${EXE}"
  WriteRegStr HKCU "${UNKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNKEY}" "UninstallString" '"$INSTDIR\Uninstall ${APP}.exe"'
  WriteRegDWORD HKCU "${UNKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNKEY}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  ; remove the browser registration (LinkPilot then asks you to pick a new default browser)
  ExecWait '"$INSTDIR\${EXE}" --unregister'
  Delete "$SMPROGRAMS\${APP} - set as default browser.lnk"
  Delete "$DESKTOP\${APP} - set as default browser.lnk"
  RMDir /r "$INSTDIR"
  DeleteRegKey HKCU "${UNKEY}"
SectionEnd

; ticked on the last page
Function DesktopShortcut
  CreateShortCut "$DESKTOP\${APP} - set as default browser.lnk" "$INSTDIR\${EXE}" "--register" "$INSTDIR\${EXE}" 0
FunctionEnd
