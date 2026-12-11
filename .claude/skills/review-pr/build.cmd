@echo off
rem Builds a review copy (a worktree) and runs its self-test, like app\build.cmd steps 1 to 3, all in the copy's own app\build:
rem the self-test finds models\iso at ..\models from its exe. Never stops G-Lite, never installs.
rem Usage: build.cmd <worktree folder>
setlocal
cd /d "%~1\app" || (echo No app folder in %~1 & exit /b 1)
if not exist build mkdir build
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set RES=
for %%f in (models\*.json) do call set "RES=%%RES%% /resource:%%f,%%~nxf"
set REFS=%RES% /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.ServiceProcess.dll
echo [1/3] Compiling the self-test
"%CSC%" /nologo /optimize /target:exe /nowarn:649 /main:SelfTest /out:build\selftest.exe %REFS% SelfTest.cs Traces.cs @sources.rsp || (echo FAILED: the self-test didn't compile & exit /b 1)
echo [2/3] Running the self-test
build\selftest.exe build\GLite.ico || (echo FAILED: the self-test & exit /b 1)
echo [3/3] Compiling G-Lite
"%CSC%" /nologo /optimize /target:winexe /nowarn:649 /win32icon:build\GLite.ico /out:build\GLite.exe %REFS% @sources.rsp || (echo FAILED: G-Lite didn't compile & exit /b 1)
for %%f in (build\GLite.exe) do echo OK: %%~zf bytes
