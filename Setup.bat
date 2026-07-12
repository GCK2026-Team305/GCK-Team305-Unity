@echo off
setlocal

echo %~dp0

set "EXTERNAL_ASSETS_DIR=%~dp0Assets\ExternalAssets"
if not exist "%EXTERNAL_ASSETS_DIR%" (
    mkdir "%EXTERNAL_ASSETS_DIR%"
    if errorlevel 1 (
        echo [ERROR] Failed to create external assets directory: "%EXTERNAL_ASSETS_DIR%"
        exit /b 1
    )
)
echo External assets directory is ready: "%EXTERNAL_ASSETS_DIR%"

echo Setup Git Large File Storage...
git lfs install
git lfs pull
git lfs fetch --all
git lfs checkout
echo Fetch Success.
goto :LFS_DONE

:LFS_FAILED
echo Failed to Setup.
pause
exit /b 1

:LFS_DONE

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
    start "" "%EXE_FILE%" %*
) else (
        echo [ERROR] Executable '%EXE_FILE%' not found.
    pause
)
