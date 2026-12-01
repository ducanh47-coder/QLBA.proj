@echo off
chcp 65001 >nul
cd /d "%~dp0"
title QLBA - Kiem tra source

where dotnet >nul 2>nul
if errorlevel 1 goto no_dotnet

echo.
echo [1/3] Dang chuan bi thu vien...
dotnet restore "QLBA.slnx"
if errorlevel 1 goto failed

echo.
echo [2/3] Dang chay cac bai kiem tra...
dotnet test "QLBA.Tests\QLBA.Tests.csproj" -c Release --nologo --no-restore
if errorlevel 1 goto failed

echo.
echo [3/3] Dang build Release...
dotnet build "QLBA.slnx" -c Release --nologo --no-restore
if errorlevel 1 goto failed

echo.
echo ============================================================
echo KIEM TRA THANH CONG: Cac bai kiem tra va build da hoan tat.
echo ============================================================
if /I not "%~1"=="--no-pause" pause
exit /b 0

:no_dotnet
echo.
echo THAT BAI: May chua cai .NET 10 SDK.
echo Hay chup man hinh nay va gui cho nhom truong.
if /I not "%~1"=="--no-pause" pause
exit /b 1

:failed
echo.
echo THAT BAI: Source dang co loi.
echo Hay chup toan bo cua so nay va gui cho nhom truong.
if /I not "%~1"=="--no-pause" pause
exit /b 1
