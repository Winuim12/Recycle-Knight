@echo off
setlocal
rem Build Recycle Knight cho Windows ma khong mo giao dien Unity.
rem Can: Unity 6000.4.7f1 da cai qua Unity Hub va da dang nhap (license Personal la du).
rem Neu Unity cai o cho khac, sua dong UNITY_EXE ben duoi cho dung duong dan Unity.exe.

if not defined UNITY_EXE set "UNITY_EXE=G:\unityeditor\6000.4.7f1\Editor\Unity.exe"
rem Du phong: thu muc cai mac dinh cua Unity Hub.
if not exist "%UNITY_EXE%" set "UNITY_EXE=C:\Program Files\Unity\Hub\Editor\6000.4.7f1\Editor\Unity.exe"

set "PROJECT=%~dp0"
set "PROJECT=%PROJECT:~0,-1%"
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
echo Hay cai Unity 6000.4.7f1 qua Unity Hub, hoac sua dong UNITY_EXE trong build.bat.
pause
exit /b 1
