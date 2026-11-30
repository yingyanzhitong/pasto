Unicode true
RequestExecutionLevel user
SetCompressor lzma
!include "MUI2.nsh"
!include "x64.nsh"
!include "WinVer.nsh"
!include "FileFunc.nsh"

!define PRODUCT_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Pasto.Windows"
Name "Pasto ${VERSION}"
OutFile "${OUTPUT}"
InstallDir "$LOCALAPPDATA\Programs\Pasto"
BrandingText "Pasto"
VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=2052 "ProductName" "Pasto"
VIAddVersionKey /LANG=2052 "FileDescription" "Pasto Windows 安装程序"
VIAddVersionKey /LANG=2052 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=2052 "LegalCopyright" "Pasto contributors"
Icon "${APP_ICON}"
UninstallIcon "${APP_ICON}"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_TEXT "Pasto 已安装。启动后，复制内容并按 Shift+Alt+V 打开剪贴板历史。"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!define MUI_UNCONFIRMPAGE_TEXT_TOP "卸载 Pasto 程序和快捷方式。剪贴板历史会保留在本机，重新安装后可继续使用。"
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "SimpChinese"

Var SetupMutex

; A shared handle guard also covers tray-only apps and isolated data directories.
!macro GuardRunningApp
    System::Call 'kernel32::CreateMutexW(p 0, i 0, w "Local\Pasto.Windows.Installing") p .r0 ?e'
    Pop $1
    StrCpy $SetupMutex $0
    ${If} $SetupMutex = 0
    ${OrIf} $1 = 183
        MessageBox MB_OK|MB_ICONEXCLAMATION "另一个 Pasto 安装或卸载程序正在运行。" /SD IDOK
        SetErrorLevel 1
        Quit
    ${EndIf}
    retry:
    System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\Pasto.Windows.Running") p .r0'
    ${If} $0 <> 0
        System::Call 'kernel32::CloseHandle(p r0)'
        MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "请从系统托盘退出 Pasto，并断开 AI 客户端的 Pasto MCP 连接后重试。" /SD IDCANCEL IDRETRY retry
        SetErrorLevel 1
        Quit
    ${EndIf}
!macroend

Function .onInit
    ${IfNot} ${RunningX64}
        MessageBox MB_OK|MB_ICONSTOP "此安装包需要 Windows 10 22H2 或 Windows 11 x64。" /SD IDOK
        SetErrorLevel 1
        Quit
    ${EndIf}
    SetRegView 64
    ${IfNot} ${AtLeastWin10}
        Goto unsupported
    ${EndIf}
    ReadRegStr $0 HKLM "SOFTWARE\Microsoft\Windows NT\CurrentVersion" "CurrentBuildNumber"
    IntCmp $0 19045 supported unsupported supported
    unsupported:
        MessageBox MB_OK|MB_ICONSTOP "需要 Windows 10 22H2（19045）或更新版本。" /SD IDOK
        SetErrorLevel 1
        Quit
    supported:
    SetShellVarContext current
    ReadRegStr $0 HKCU "${PRODUCT_KEY}" "InstallLocation"
    ${If} $0 != ""
        StrCpy $INSTDIR $0
    ${EndIf}
    !insertmacro GuardRunningApp
FunctionEnd

Function un.onInit
    SetRegView 64
    SetShellVarContext current
    !insertmacro GuardRunningApp
FunctionEnd

Section "Pasto" SEC_MAIN
    SetOutPath "$INSTDIR"
    SetOverwrite on
    ClearErrors
    File /r "${PAYLOAD}/*"
    IfErrors 0 +3
        MessageBox MB_OK|MB_ICONSTOP "安装文件写入失败，请检查磁盘空间与目录权限后重试。" /SD IDOK
        Abort
    WriteUninstaller "$INSTDIR\Uninstall.exe"
    CreateDirectory "$SMPROGRAMS\Pasto"
    CreateShortcut "$SMPROGRAMS\Pasto\Pasto.lnk" "$INSTDIR\Pasto.exe"
    CreateShortcut "$SMPROGRAMS\Pasto\卸载 Pasto.lnk" "$INSTDIR\Uninstall.exe"
    CreateShortcut "$DESKTOP\Pasto.lnk" "$INSTDIR\Pasto.exe"
    WriteRegStr HKCU "${PRODUCT_KEY}" "DisplayName" "Pasto"
    WriteRegStr HKCU "${PRODUCT_KEY}" "DisplayVersion" "${VERSION}"
    WriteRegStr HKCU "${PRODUCT_KEY}" "Publisher" "Pasto contributors"
    WriteRegStr HKCU "${PRODUCT_KEY}" "DisplayIcon" "$INSTDIR\Pasto.exe"
    WriteRegStr HKCU "${PRODUCT_KEY}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKCU "${PRODUCT_KEY}" "UninstallString" '$\"$INSTDIR\Uninstall.exe$\"'
    WriteRegStr HKCU "${PRODUCT_KEY}" "QuietUninstallString" '$\"$INSTDIR\Uninstall.exe$\" /S'
    WriteRegDWORD HKCU "${PRODUCT_KEY}" "NoModify" 1
    WriteRegDWORD HKCU "${PRODUCT_KEY}" "NoRepair" 1
    ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
    WriteRegDWORD HKCU "${PRODUCT_KEY}" "EstimatedSize" $0
SectionEnd

Section "Uninstall"
    ReadRegStr $0 HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "Pasto.Windows"
    ${If} $0 == '$\"$INSTDIR\Pasto.exe$\"'
        DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "Pasto.Windows"
    ${EndIf}
    ; Delete only packaged files, never a recursive user-selected directory.
    !include "${UNINSTALL_FILES}"
    Delete "$INSTDIR\Uninstall.exe"
    RMDir "$INSTDIR"
    Delete "$SMPROGRAMS\Pasto\Pasto.lnk"
    Delete "$SMPROGRAMS\Pasto\卸载 Pasto.lnk"
    RMDir "$SMPROGRAMS\Pasto"
    Delete "$DESKTOP\Pasto.lnk"
    DeleteRegKey HKCU "${PRODUCT_KEY}"
    ; %LOCALAPPDATA%\Pasto\Windows is intentionally kept.
SectionEnd
