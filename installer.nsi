Unicode true
!include "MUI2.nsh"
!include "x64.nsh"
!include "LogicLib.nsh"

!define APP "以太网开关"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\EthernetSwitch"
Name "${APP}"
OutFile "${APP}-安装程序.exe"
InstallDir "$PROGRAMFILES\EthernetSwitch"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
BrandingText "${APP}  1.0.0"
VIProductVersion "1.0.0.0"
VIAddVersionKey /LANG=2052 "ProductName" "${APP}"
VIAddVersionKey /LANG=2052 "FileDescription" "${APP}安装程序"
VIAddVersionKey /LANG=2052 "FileVersion" "1.0.0"
VIAddVersionKey /LANG=2052 "LegalCopyright" "EthernetSwitch"

!define MUI_ICON "src\App.ico"
!define MUI_UNICON "src\App.ico"
!define MUI_ABORTWARNING
!define MUI_COMPONENTSPAGE_SMALLDESC
!insertmacro MUI_PAGE_COMPONENTS
!define MUI_PAGE_CUSTOMFUNCTION_PRE DirectoryPre
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP}.exe"
!define MUI_FINISHPAGE_RUN_NOTCHECKED
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH
!insertmacro MUI_LANGUAGE "SimpChinese"

Function .onInit
  SetShellVarContext all
  ${If} ${RunningX64}
    SetRegView 64
    StrCpy $INSTDIR "$PROGRAMFILES64\EthernetSwitch"
  ${EndIf}
  ReadRegStr $0 HKLM "${KEY}" "InstallLocation"
  ${If} $0 != ""
    StrCpy $INSTDIR "$0"
  ${EndIf}
FunctionEnd

Function DirectoryPre
  ReadRegStr $0 HKLM "${KEY}" "InstallLocation"
  ${If} $0 != ""
    Abort
  ${EndIf}
FunctionEnd

Function un.onInit
  SetShellVarContext all
  ${If} ${RunningX64}
    SetRegView 64
  ${EndIf}
FunctionEnd

Section "以太网开关（必选）" Core
  SectionIn RO
  SetOutPath "$INSTDIR"
  File "${APP}.exe"
  WriteUninstaller "$INSTDIR\Uninstall-EthernetSwitch.exe"
  CreateShortcut "$SMPROGRAMS\${APP}.lnk" "$INSTDIR\${APP}.exe"
  WriteRegStr HKLM "${KEY}" "DisplayName" "${APP}"
  WriteRegStr HKLM "${KEY}" "DisplayVersion" "1.0.0"
  WriteRegStr HKLM "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${KEY}" "DisplayIcon" "$INSTDIR\${APP}.exe"
  WriteRegStr HKLM "${KEY}" "UninstallString" '"$INSTDIR\Uninstall-EthernetSwitch.exe"'
  WriteRegDWORD HKLM "${KEY}" "NoModify" 1
  WriteRegDWORD HKLM "${KEY}" "NoRepair" 1
SectionEnd

Section "创建桌面快捷方式" Desktop
  CreateShortcut "$DESKTOP\${APP}.lnk" "$INSTDIR\${APP}.exe"
  WriteRegDWORD HKLM "${KEY}" "DesktopShortcut" 1
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${Core} "安装主程序并在开始菜单中创建快捷方式。安装过程不会改变网络接口状态。"
  !insertmacro MUI_DESCRIPTION_TEXT ${Desktop} "在所有用户的桌面上创建快捷方式，方便快速打开以太网开关。"
!insertmacro MUI_FUNCTION_DESCRIPTION_END

Section "Uninstall"
  ClearErrors
  Delete "$INSTDIR\${APP}.exe"
  ${If} ${Errors}
    MessageBox MB_OK|MB_ICONSTOP "请关闭以太网开关后重新卸载。" /SD IDOK
    Abort
  ${EndIf}
  Delete "$SMPROGRAMS\${APP}.lnk"
  ReadRegDWORD $0 HKLM "${KEY}" "DesktopShortcut"
  ${If} $0 == 1
    Delete "$DESKTOP\${APP}.lnk"
  ${EndIf}
  DeleteRegKey HKLM "${KEY}"
  Delete "$INSTDIR\Uninstall-EthernetSwitch.exe"
  RMDir "$INSTDIR"
SectionEnd

