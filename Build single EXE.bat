@echo off
setlocal
cd /d "%~dp0"
echo ==========================================
echo          LISA AI - SINGLE EXE BUILD
echo ==========================================
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET 8 SDK was not found.
  echo Install the .NET 8 SDK, then run this file again.
  echo https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)
dotnet --version
echo.
echo Publishing Lisa as a self-contained Windows x64 single-file app...
dotnet publish LisaAI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
if errorlevel 1 (
  echo.
  echo BUILD FAILED. Read the error above.
  pause
  exit /b 1
)
echo.
echo BUILD COMPLETE.
echo Your app is: %cd%\publish\LisaAI.exe
pause
