@echo off
setlocal
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo The .NET 10 SDK was not found.
    echo Install the .NET 10 SDK, then run this file again.
    pause
    exit /b 1
)

echo Publishing a self-contained Windows x64 build to publish\ ...
dotnet publish "src\Tetris.Wpf\Tetris.Wpf.csproj" -c Release -r win-x64 --self-contained true -o publish
if errorlevel 1 (
    echo Publish failed. Check the messages above.
    pause
    exit /b 1
)

echo Done. Run publish\Tetris.Wpf.exe or double-click the launch script.
pause
