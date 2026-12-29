@echo off
setlocal EnableExtensions
set "DIR=%~dp0"
set "CORE_DLL=%DIR%Microsoft.Web.WebView2.Core.dll"
set "WF_DLL=%DIR%Microsoft.Web.WebView2.WinForms.dll"
set "LOADER_DLL=%DIR%WebView2Loader.dll"

if not exist "%CORE_DLL%" goto :fetch_wv2
if not exist "%WF_DLL%" goto :fetch_wv2
if not exist "%LOADER_DLL%" goto :fetch_wv2
goto :compile

:fetch_wv2
echo [AgyOrb] WebView2 DLLs not found. Downloading official NuGet package...
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference = 'Stop'; " ^
  "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " ^
  "$dir = '%DIR%'.TrimEnd('\'); " ^
  "$tmpDir = Join-Path $dir 'webview2'; " ^
  "$pkgZip = Join-Path $tmpDir 'webview2.zip'; " ^
  "if (-not (Test-Path $tmpDir)) { New-Item -ItemType Directory -Path $tmpDir -Force | Out-Null }; " ^
  "Invoke-WebRequest -Uri 'https://www.nuget.org/api/v2/package/Microsoft.Web.WebView2' -OutFile $pkgZip -UseBasicParsing -TimeoutSec 60; " ^
  "Expand-Archive -Path $pkgZip -DestinationPath (Join-Path $tmpDir 'pkg') -Force; " ^
  "Copy-Item (Join-Path $tmpDir 'pkg\lib\net462\Microsoft.Web.WebView2.Core.dll') $dir -Force; " ^
  "Copy-Item (Join-Path $tmpDir 'pkg\lib\net462\Microsoft.Web.WebView2.WinForms.dll') $dir -Force; " ^
  "Copy-Item (Join-Path $tmpDir 'pkg\runtimes\win-x64\native\WebView2Loader.dll') $dir -Force; " ^
  "Remove-Item $tmpDir -Recurse -Force -ErrorAction SilentlyContinue"
if %errorlevel% neq 0 (
  echo [AgyOrb] Failed to download Microsoft.Web.WebView2!
  exit /b 1
)

:compile
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /platform:x64 /out:"%DIR%AgyOrb.exe" /lib:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:"%CORE_DLL%" /r:"%WF_DLL%" "%DIR%AgyOrb.cs" "%DIR%ChatWebViewForm.cs"
if %errorlevel% equ 0 (
  echo [AgyOrb] Build succeeded!
) else (
  echo [AgyOrb] Build failed!
  exit /b 1
)
