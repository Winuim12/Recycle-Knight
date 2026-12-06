@echo off
setlocal
rem Build Recycle Knight cho Windows ma khong mo giao dien Unity.
rem Dung phien ban Unity khai bao trong ProjectSettings\ProjectVersion.txt.
rem Neu Unity cai o cho khac, dat bien moi truong UNITY_EXE den Unity.exe.

for %%I in ("%~dp0..\..") do set "PROJECT=%%~fI"
set "UNITY_VERSION="
for /f "usebackq tokens=1,2" %%A in ("%PROJECT%\ProjectSettings\ProjectVersion.txt") do (
    if "%%A"=="m_EditorVersion:" set "UNITY_VERSION=%%B"
)
if not defined UNITY_VERSION (
    echo Khong doc duoc phien ban Unity trong "%PROJECT%\ProjectSettings\ProjectVersion.txt".
    pause
    exit /b 1
)
if not defined UNITY_EXE set "UNITY_EXE=%ProgramFiles%\Unity\Hub\Editor\%UNITY_VERSION%\Editor\Unity.exe"

set "OUTPUT=%PROJECT%\Builds\Windows\RecycleKnight.exe"
set "LOG=%PROJECT%\Builds\build.log"

if not exist "%UNITY_EXE%" goto :nounity
if not exist "%PROJECT%\Builds" mkdir "%PROJECT%\Builds"

echo Dang build Recycle Knight...
echo Lan dau co the mat kha lau vi Unity phai import toan bo asset. Dung dong cua so nay.
echo Theo doi tien trinh trong file: %LOG%
echo.

"%UNITY_EXE%" -batchmode -quit -projectPath "%PROJECT%" -buildTarget Win64 -executeMethod RecycleKnight.BuildTools.WindowsReleaseBuilder.Build -buildOutput "%OUTPUT%" -logFile "%LOG%"
set "CODE=%ERRORLEVEL%"

echo.
if "%CODE%"=="0" goto :ok
echo BUILD THAT BAI - ma loi %CODE%.
echo - Neu project dang mo trong Unity, hay dong Unity roi chay lai.
echo - Mo file log de xem loi: %LOG%
pause
exit /b %CODE%

:ok
echo BUILD XONG: %OUTPUT%
echo Khi gui game cho nguoi khac, hay gui CA thu muc Builds\Windows, khong chi file .exe.
explorer "%PROJECT%\Builds\Windows"
pause
exit /b 0

:nounity
echo Khong tim thay Unity tai:
echo   %UNITY_EXE%
echo Hay cai Unity %UNITY_VERSION% qua Unity Hub, hoac dat bien moi truong UNITY_EXE.
pause
exit /b 1
