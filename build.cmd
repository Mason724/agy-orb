@echo off
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /out:"%~dp0AgyOrb.exe" /lib:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Web.Extensions.dll "%~dp0AgyOrb.cs"
if %errorlevel% equ 0 (
  echo [AgyOrb] Build succeeded!
) else (
  echo [AgyOrb] Build failed!
)
