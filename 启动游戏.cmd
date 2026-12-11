@echo off
setlocal
cd /d "%~dp0"

if exist "publish\Tetris.Wpf.exe" (
    start "" "publish\Tetris.Wpf.exe"
    exit /b 0
)
if exist "src\Tetris.Wpf\bin\Release\net10.0-windows\win-x64\Tetris.Wpf.exe" (
    start "" "src\Tetris.Wpf\bin\Release\net10.0-windows\win-x64\Tetris.Wpf.exe"
    exit /b 0
)
if exist "src\Tetris.Wpf\bin\Release\net10.0-windows\Tetris.Wpf.exe" (
    start "" "src\Tetris.Wpf\bin\Release\net10.0-windows\Tetris.Wpf.exe"
    exit /b 0
)
if exist "src\Tetris.Wpf\bin\Debug\net10.0-windows\Tetris.Wpf.exe" (
    start "" "src\Tetris.Wpf\bin\Debug\net10.0-windows\Tetris.Wpf.exe"
    exit /b 0
)

where dotnet >nul 2>nul
if errorlevel 1 (
    echo No built game found, and the .NET 10 SDK is not installed.
    echo Install the .NET 10 SDK, or copy a published build into the publish folder.
    pause
    exit /b 1
)

echo No built game found. Building and starting with dotnet run...
dotnet run --project "src\Tetris.Wpf\Tetris.Wpf.csproj" -c Release
