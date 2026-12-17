@echo off
setlocal EnableExtensions
chcp 65001 >nul

rem ============================================================
rem MI50 Fan Control - One-click build script
rem Build order:
rem   1) Download and hash-verify official PawnIO Setup 2.2.0
rem   2) Restore NuGet packages
rem   3) Publish main WPF application
rem   4) Publish uninstaller
rem   5) Merge app + uninstaller into app_payload.zip
rem   6) Publish the installer as a single EXE with PawnIO embedded
rem
rem Run this file from any working directory. It always uses
rem the folder containing build.bat as the project root.
rem ============================================================

pushd "%~dp0"
set "ROOT=%CD%"
set "CONFIG=Release"
set "RID=win-x64"
set "ARTIFACTS=%ROOT%\artifacts"
set "APP_OUT=%ARTIFACTS%\app"
set "UNINSTALL_OUT=%ARTIFACTS%\uninstall"
set "SETUP_OUT=%ARTIFACTS%\setup"
set "PAYLOAD=%ROOT%\src\MI50FanControl.Installer\app_payload.zip"
set "PAWNIO_SETUP=%ROOT%\src\MI50FanControl.Installer\PawnIO_setup.exe"
set "PAWNIO_DOWNLOAD_SCRIPT=%ROOT%\scripts\Download-PawnIO.ps1"

 echo.
echo ============================================================
echo       MI50 FAN CONTROL - BUILD RELEASE
 echo ============================================================
echo Project: %ROOT%
echo Runtime: %RID%
echo.

rem Check required project files.
if not exist "%ROOT%\MI50FanControl.sln" (
    echo [ERROR] Cannot find MI50FanControl.sln.
    goto :fail
)
if not exist "%ROOT%\src\MI50FanControl\MI50FanControl.csproj" (
    echo [ERROR] Main application project is missing.
    goto :fail
)
if not exist "%ROOT%\src\MI50FanControl.Uninstall\MI50FanControl.Uninstall.csproj" (
    echo [ERROR] Uninstaller project is missing.
    goto :fail
)
if not exist "%ROOT%\src\MI50FanControl.Installer\MI50FanControl.Installer.csproj" (
    echo [ERROR] Installer project is missing.
    goto :fail
)
if not exist "%PAWNIO_DOWNLOAD_SCRIPT%" (
    echo [ERROR] PawnIO download/verification script is missing.
    goto :fail
)

rem Check .NET SDK.
where dotnet >nul 2>&1
if errorlevel 1 (
    echo [ERROR] dotnet was not found. Install the .NET 8 SDK first.
    goto :fail
)

dotnet --list-sdks | findstr /R "^8\." >nul
if errorlevel 1 (
    echo [ERROR] .NET 8 SDK was not found.
    echo Install .NET 8 SDK, then run build.bat again.
    goto :fail
)

rem Check PowerShell because it is used to create the embedded ZIP payload.
where powershell.exe >nul 2>&1
if errorlevel 1 (
    echo [ERROR] Windows PowerShell was not found.
    goto :fail
)

rem Download the official PawnIO 2.2.0 setup and verify its SHA-256.
echo [1/7] Preparing PawnIO driver installer...
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%PAWNIO_DOWNLOAD_SCRIPT%" -Destination "%PAWNIO_SETUP%"
if errorlevel 1 goto :fail_pawnio
if not exist "%PAWNIO_SETUP%" (
    echo [ERROR] PawnIO_setup.exe was not downloaded.
    goto :fail_pawnio
)

rem Remove only generated output from a previous build.
if exist "%ARTIFACTS%" (
    echo [2/7] Cleaning previous build output...
    rmdir /s /q "%ARTIFACTS%"
    if exist "%ARTIFACTS%" (
        echo [ERROR] Cannot clean artifacts folder. Close files using it and retry.
        goto :fail
    )
)
mkdir "%APP_OUT%" 2>nul
mkdir "%UNINSTALL_OUT%" 2>nul
mkdir "%SETUP_OUT%" 2>nul

rem Restore all projects for x64 Windows.
echo [3/7] Restoring NuGet packages...
dotnet restore "%ROOT%\MI50FanControl.sln" -r %RID%
if errorlevel 1 goto :fail_restore

rem Publish the main WPF application.
echo.
echo [4/7] Publishing MI50FanControl...
dotnet publish "%ROOT%\src\MI50FanControl\MI50FanControl.csproj" ^
    -c %CONFIG% ^
    -r %RID% ^
    --no-restore ^
    --self-contained false ^
    -o "%APP_OUT%"
if errorlevel 1 goto :fail_app
if not exist "%APP_OUT%\MI50FanControl.exe" (
    echo [ERROR] Main application EXE was not produced.
    goto :fail_app
)

rem Publish the uninstaller, then merge it into the application payload.
echo.
echo [5/7] Publishing Uninstaller...
dotnet publish "%ROOT%\src\MI50FanControl.Uninstall\MI50FanControl.Uninstall.csproj" ^
    -c %CONFIG% ^
    -r %RID% ^
    --no-restore ^
    --self-contained false ^
    -o "%UNINSTALL_OUT%"
if errorlevel 1 goto :fail_uninstall
if not exist "%UNINSTALL_OUT%\Uninstall.exe" (
    echo [ERROR] Uninstall.exe was not produced.
    goto :fail_uninstall
)
if not exist "%UNINSTALL_OUT%\Uninstall.dll" (
    echo [ERROR] Uninstall.dll is missing. The uninstaller apphost needs its managed assembly.
    goto :fail_uninstall
)
if not exist "%UNINSTALL_OUT%\Uninstall.deps.json" (
    echo [ERROR] Uninstall.deps.json is missing.
    goto :fail_uninstall
)
if not exist "%UNINSTALL_OUT%\Uninstall.runtimeconfig.json" (
    echo [ERROR] Uninstall.runtimeconfig.json is missing.
    goto :fail_uninstall
)

rem Robocopy uses exit codes 0-7 for success/non-fatal differences.
robocopy "%UNINSTALL_OUT%" "%APP_OUT%" /E /R:2 /W:1 /NFL /NDL /NJH /NJS /NP >nul
if errorlevel 8 (
    echo [ERROR] Failed to merge the uninstaller into the app payload.
    goto :fail_payload
)
if not exist "%APP_OUT%\Uninstall.dll" (
    echo [ERROR] Uninstall.dll was not copied into the app payload.
    goto :fail_payload
)
if not exist "%APP_OUT%\Uninstall.deps.json" (
    echo [ERROR] Uninstall.deps.json was not copied into the app payload.
    goto :fail_payload
)
if not exist "%APP_OUT%\Uninstall.runtimeconfig.json" (
    echo [ERROR] Uninstall.runtimeconfig.json was not copied into the app payload.
    goto :fail_payload
)

rem Recreate the ZIP that is embedded by the installer project.
echo.
echo [6/7] Creating embedded app_payload.zip...
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -Command "Compress-Archive -Path '.\artifacts\app\*' -DestinationPath '.\src\MI50FanControl.Installer\app_payload.zip' -CompressionLevel Optimal -Force"
if errorlevel 1 goto :fail_payload
if not exist "%PAYLOAD%" (
    echo [ERROR] app_payload.zip was not created.
    goto :fail_payload
)

rem Publish the installer as a single framework-dependent EXE.
rem Do NOT enable EnableCompressionInSingleFile here: .NET SDK requires
rem self-contained publishing for bundle compression, while this installer
rem intentionally remains framework-dependent and checks for .NET 8 Runtime.
rem Native libraries, if any, are extracted at launch.
echo.
echo [7/7] Publishing MI50FanControl_Setup.exe...
dotnet publish "%ROOT%\src\MI50FanControl.Installer\MI50FanControl.Installer.csproj" ^
    -c %CONFIG% ^
    -r %RID% ^
    --no-restore ^
    --self-contained false ^
    -p:PublishSingleFile=true ^
    -p:IncludeNativeLibrariesForSelfExtract=true ^
    -o "%SETUP_OUT%"
if errorlevel 1 goto :fail_setup
if not exist "%SETUP_OUT%\MI50FanControl_Setup.exe" (
    echo [ERROR] Installer EXE was not produced.
    goto :fail_setup
)

copy /y "%SETUP_OUT%\MI50FanControl_Setup.exe" "%ARTIFACTS%\MI50FanControl_Setup.exe" >nul
if errorlevel 1 goto :fail_setup

echo.
echo ============================================================
echo BUILD SUCCESSFUL
echo ============================================================
echo Installer : %ARTIFACTS%\MI50FanControl_Setup.exe
echo App       : %APP_OUT%\MI50FanControl.exe
echo Payload   : %PAYLOAD%
echo PawnIO    : embedded official v2.2.0 installer (SHA-256 verified)
echo.
echo NOTE: The installer remains framework-dependent and requires
 echo       .NET 8 Desktop Runtime (x64) on the target computer.
echo.
popd
pause
exit /b 0

:fail_pawnio
echo [ERROR] PawnIO setup download or SHA-256 verification failed.
goto :fail
:fail_restore
echo [ERROR] NuGet restore failed.
goto :fail
:fail_app
echo [ERROR] Main application publish failed.
goto :fail
:fail_uninstall
echo [ERROR] Uninstaller publish failed.
goto :fail
:fail_payload
echo [ERROR] Payload creation failed.
goto :fail
:fail_setup
echo [ERROR] Installer publish failed.
goto :fail
:fail
echo.
echo BUILD FAILED. Read the error messages above.
echo No new installer should be distributed from this build.
popd
pause
exit /b 1