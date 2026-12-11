@echo off
setlocal
cd /d "%~dp0"
set STARTED=%TIME%
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set OUT=%LOCALAPPDATA%\GLite
if not exist build mkdir build
if not exist "%OUT%" mkdir "%OUT%"
set RES=
for %%f in (models\*.json) do call set "RES=%%RES%% /resource:%%f,%%~nxf"
set REFS=%RES% /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.ServiceProcess.dll
rem The icon is written by the self-test (build.cmd); without one yet, the exe gets none.
set ICON=
if exist build\GLite.ico (set ICON=/win32icon:build\GLite.ico) else (echo No build\GLite.ico yet: run build.cmd once for the icon)
rem Compiled in build\new first: G-Lite may be running from build\GLite.exe, and it's only stopped once this worked.
rem Same name as the result, since csc writes it as the exe's Original filename.
if not exist build\new mkdir build\new
echo [1/3] Compiling G-Lite (build\new\GLite.exe)
"%CSC%" /nologo /optimize /target:winexe /nowarn:649 %ICON% /out:build\new\GLite.exe %REFS% @sources.rsp || (echo Build failed: G-Lite didn't compile & exit /b 1)
tasklist /fi "imagename eq GLite.exe" 2>nul | find /i "GLite.exe" >nul
if errorlevel 1 (
    echo [2/3] G-Lite isn't running
) else (
    echo [2/3] Stopping the running G-Lite
    taskkill /im GLite.exe /f >nul 2>&1
    ping -n 2 127.0.0.1 >nul
)
echo [3/3] Installing as build\GLite.exe and in %OUT%
move /y build\new\GLite.exe build\GLite.exe >nul || (echo Build failed: couldn't replace build\GLite.exe & exit /b 1)
copy /y build\GLite.exe "%OUT%\" >nul || (echo Build failed: couldn't copy GLite.exe & exit /b 1)
for %%f in ("%OUT%\GLite.exe") do echo Done: %%~ff, %%~zf bytes (started %STARTED%, finished %TIME%). G-Lite isn't restarted.
