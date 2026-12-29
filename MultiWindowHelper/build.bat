@echo off
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe /out:MultiWindow.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll "%~dp0MultiWindow.cs"
pause
