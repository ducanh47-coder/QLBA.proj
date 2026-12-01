@echo off
setlocal DisableDelayedExpansion
chcp 65001 >nul
cd /d "%~dp0"
title QLBA - Chay ung dung

where dotnet >nul 2>nul
if errorlevel 1 goto no_dotnet

echo.
echo Day la lan chay dau tien tren may moi, hay nhap mat khau khoi tao
echo do quan tri vien gui rieng. Neu may da co database, co the de trong.
set /p QLBA_INITIAL_PASSWORD=Nhap mat khoi tao: 

echo.
echo Dang chay phan mem. Khong dong cua so nay khi dang su dung.
echo Dung phan mem: nhan Ctrl + C trong cua so nay.
echo.
dotnet run --project "QLBA.web" --launch-profile https
if errorlevel 1 goto failed
if /I not "%~1"=="--no-pause" pause
exit /b 0

:no_dotnet
echo.
echo Khong tim thay dotnet. May chua cai .NET 10 SDK.
if /I not "%~1"=="--no-pause" pause
exit /b 1

:failed
echo.
echo Phan mem chua chay duoc. Hay chup toan bo cua so nay gui nhom truong.
if /I not "%~1"=="--no-pause" pause
exit /b 1
