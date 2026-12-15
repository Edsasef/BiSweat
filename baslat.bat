@echo off
chcp 65001 >nul
title BiSweat - E-Ticaret Sunucusu
cd /d "%~dp0"

echo ========================================================
echo    BiSweat - Spor Sweatshirt E-Ticaret Uygulamasi
echo ========================================================
echo.
echo  Magaza Adresi : http://localhost:5088
echo  Admin Paneli  : http://localhost:5088/Admin
echo  Admin Giris   : admin@bisweat.com / BiSweat2026!
echo.
echo  Durdurmak icin bu pencerede Ctrl+C tuslarina basin.
echo ========================================================
echo.

taskkill /F /IM BiSweat.exe >nul 2>nul

set "APP_EXE=%~dp0bin\Release\net10.0\BiSweat.exe"

if not exist "%APP_EXE%" (
    where dotnet >nul 2>nul
    if errorlevel 1 (
        echo [HATA] .NET SDK bulunamadi. Lutfen .NET 10 SDK yukleyin.
        pause
        exit /b 1
    )
    echo Ilk seferlik hizli Release derlemesi yapiliyor...
    dotnet build -c Release --nologo -v quiet
    if errorlevel 1 (
        echo [HATA] Derleme basarisiz oldu.
        pause
        exit /b 1
    )
)

echo Sunucu aninda baslatiliyor...
start "" /b powershell -NoProfile -WindowStyle Hidden -Command "for($i=0;$i -lt 100;$i++){try{$c=New-Object System.Net.Sockets.TcpClient;$c.Connect('127.0.0.1',5088);$c.Close();Start-Process 'http://localhost:5088';break}catch{};Start-Sleep -Milliseconds 120}"

"%APP_EXE%" --urls http://0.0.0.0:5088

if errorlevel 1 (
    echo.
    echo [UYARI] Uygulama beklenmedik sekilde kapandi.
    pause
)
