@echo off
setlocal
cd /d "%~dp0"
set FW=C:\Windows\Microsoft.NET\Framework64\v4.0.30319
"%FW%\csc.exe" /nologo /target:winexe /out:"黑夜君临局内角色编辑器.exe" ^
  /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /resource:"data\game_data.json",game_data.json ^
  "src\editor.cs"
if errorlevel 1 (echo build failed & pause & exit /b 1)
echo build ok
pause
