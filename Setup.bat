@echo off
setlocal

net session >nul 2>&1
if %errorlevel% neq 0 (
    powershell start-process wt.exe -ArgumentList 'cmd.exe /c \"%~f0\"' -verb runas
    exit /b
)
cd /d %~dp0

echo Setup Git Large File Storage...
git lfs install
git lfs pull
if errorlevel 1 goto :LFS_FAILED
git lfs fetch --all
if errorlevel 1 goto :LFS_FAILED
git lfs checkout
if errorlevel 1 goto :LFS_FAILED
echo Fetch Success.
goto :LFS_DONE

:LFS_FAILED
echo Failed to Setup.
pause
exit /b 1

:LFS_DONE

del /f/a/q "%~dp0Assets\\3D Game Kit - Character Pack.meta"
del /f/a/q "%~dp0Assets\\3D Game Kit - Props Pack.meta"
del /f/a/q "%~dp0Assets\\AddOns.meta"
del /f/a/q "%~dp0Assets\\MotorcyclePack_.meta"
del /f/a/q "%~dp0Assets\\StarterAssets.meta"
del /f/a/q "%~dp0Assets\\UnityTechnologies.meta"
rd /s/q "%~dp0Assets\\3D Game Kit - Character Pack"
rd /s/q "%~dp0Assets\\3D Game Kit - Props Pack"
rd /s/q "%~dp0Assets\\AddOns"
rd /s/q "%~dp0Assets\\MotorcyclePack_"
rd /s/q "%~dp0Assets\\StarterAssets"
rd /s/q "%~dp0Assets\\UnityTechnologies"


set "CERT_NAME=NHAT13BWakabayashi"
set "CERT_FILE=%~dp0GCK2026T305ST.cer"
set "EXE_FILE=%~dp0SetupTool.exe"

for /f "tokens=3" %%a in ('reg query "HKCU\Control Panel\Desktop" /v PreferredUILanguages 2^>nul') do set "LANG_CODE=%%a"
if "%LANG_CODE%"=="" (
    for /f "tokens=3" %%a in ('reg query "HKLM\SYSTEM\CurrentControlSet\Control\Nls\Language" /v InstallLanguage 2^>nul') do set "LANG_CODE=%%a"
)
echo %LANG_CODE% | findstr /I "ja-JP 0411" >nul
if %errorlevel% equ 0 (
    set "IS_JA=0"
    chcp 932 >nul
) else (
    set "IS_JA=0"
    chcp 65001 >nul
)

    echo  Configuring the setup tool to run...

    echo [Search] Verifying security certificate(%CERT_NAME%)...
certutil -verifystore Root "%CERT_NAME%" >nul 2>&1
if %errorlevel% equ 0 (
        echo [Verified] Certificate is already installed.
    goto :LAUNCH_EXE
)

net session >nul 2>&1
if %errorlevel% neq 0 (
    echo ------------------------------------------------------------
        echo [WARNING] Administrator privileges are required for the initial setup.
        echo Please right-click this batch file and select "Run as administrator".
    echo ------------------------------------------------------------
    pause
    exit /b
)

if not exist "%CERT_FILE%" (
        echo [ERROR] Certificate file not found.
    pause
    exit /b
)

certutil -addstore -f "Root" "%CERT_FILE%" >nul
certutil -addstore -f "TrustedPublisher" "%CERT_FILE%" >nul

:LAUNCH_EXE
if exist "%EXE_FILE%" (
    cd /d "%~dp0"
    wt cmd.exe /c "cd /d %~dp0 && %EXE_FILE%"
    
) else (
        echo [ERROR] Executable '%EXE_FILE%' not found.
    pause
)

timeout /t 5 /nobreak > nul
exit
