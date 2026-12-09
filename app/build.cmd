@echo off
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist build mkdir build
set RES=
for %%f in (models\*.json) do call set "RES=%%RES%% /resource:%%f,%%~nxf"
set REFS=%RES% /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.ServiceProcess.dll
rem The full build, before a push or a release: the self-test, then build-fast.cmd. While developing, build-fast.cmd alone.
echo Compiling the self-test (build\selftest.exe)
"%CSC%" /nologo /optimize /target:exe /nowarn:649 /main:SelfTest /out:build\selftest.exe %REFS% SelfTest.cs Traces.cs @sources.rsp || (echo Build failed: the self-test didn't compile & exit /b 1)
echo Running the self-test: checks and traces, and writing build\GLite.ico
build\selftest.exe build\GLite.ico || (echo Build failed: the self-test failed & exit /b 1)
call "%~dp0build-fast.cmd"
