@echo off
setlocal
if not exist "%~1" exit /b 2
set "CORE=%~f1"
cd /d "%~dp0"
set "TEST=%TEMP%\TheMisPrintTests-%RANDOM%-%RANDOM%.exe"
"%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /codepage:65001 /define:SYNTHETIC_TEST /main:Tests /r:Microsoft.CSharp.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:"%TEST%" Editor.cs Tests.cs
if errorlevel 1 exit /b 1
"%TEST%" "%CORE%"
set "RESULT=%ERRORLEVEL%"
del "%TEST%"
exit /b %RESULT%
