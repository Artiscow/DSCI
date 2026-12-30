@echo off
rem Rebuilds CustomItems.dll into the folder above (needs the .NET SDK, and the game closed).
dotnet build "%~dp0CustomItems.csproj" -c Release -o "%TEMP%\CustomItemsBuild" --nologo && copy /y "%TEMP%\CustomItemsBuild\CustomItems.dll" "%~dp0..\"
rmdir /s /q "%~dp0obj" 2>nul
rmdir /s /q "%~dp0Restart\obj" 2>nul
pause
