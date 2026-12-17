@echo off
setlocal EnableExtensions
chcp 65001 >nul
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

echo Checking project and .NET 8 SDK...
where dotnet >nul 2>&1 || goto :fail
dotnet --list-sdks | findstr /R "^8\." >nul || goto :fail
where powershell.exe >nul 2>&1 || goto :fail

echo Downloading and verifying PawnIO...
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%PAWNIO_DOWNLOAD_SCRIPT%" -Destination "%PAWNIO_SETUP%"
if errorlevel 1 goto :fail

if exist "%ARTIFACTS%" rmdir /s /q "%ARTIFACTS%"
mkdir "%APP_OUT%" "%UNINSTALL_OUT%" "%SETUP_OUT%" 2>nul

echo Restoring solution...
dotnet restore "%ROOT%\MI50FanControl.sln" -r %RID%
if errorlevel 1 goto :fail

echo Publishing app...
dotnet publish "%ROOT%\src\MI50FanControl\MI50FanControl.csproj" -c %CONFIG% -r %RID% --no-restore --self-contained false -o "%APP_OUT%"
if errorlevel 1 goto :fail

echo Publishing uninstaller...
dotnet publish "%ROOT%\src\MI50FanControl.Uninstall\MI50FanControl.Uninstall.csproj" -c %CONFIG% -r %RID% --no-restore --self-contained false -o "%UNINSTALL_OUT%"
if errorlevel 1 goto :fail

robocopy "%UNINSTALL_OUT%" "%APP_OUT%" /E /R:2 /W:1 /NFL /NDL /NJH /NJS /NP >nul
if errorlevel 8 goto :fail
powershell.exe -NoLogo -NoProfile -Command "Compress-Archive -Path '.\artifacts\app\*' -DestinationPath '.\src\MI50FanControl.Installer\app_payload.zip' -CompressionLevel Optimal -Force"
if errorlevel 1 goto :fail

echo Publishing installer...
dotnet publish "%ROOT%\src\MI50FanControl.Installer\MI50FanControl.Installer.csproj" -c %CONFIG% -r %RID% --no-restore --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "%SETUP_OUT%"
if errorlevel 1 goto :fail

copy /y "%SETUP_OUT%\MI50FanControl_Setup.exe" "%ARTIFACTS%\MI50FanControl_Setup.exe" >nul
if errorlevel 1 goto :fail
echo BUILD SUCCESSFUL: %ARTIFACTS%\MI50FanControl_Setup.exe
popd
pause
exit /b 0

:fail
echo BUILD FAILED. Check the command output above.
popd
pause
exit /b 1
