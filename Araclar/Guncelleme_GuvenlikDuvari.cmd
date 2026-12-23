@echo off
:: Agdan guncelleme icin Windows guvenlik duvari izinleri.
:: HMI bilgisayarinda ve laptopta BIR KEZ calistirin (yonetici ister).
::   UDP 47811: surum duyurulari (HMI dinler)
::   TCP 47812: dosya sunucusu (laptop dinler)
net session >nul 2>&1
if %errorLevel% neq 0 (
    echo Yonetici yetkisi aliniyor...
    powershell -Command "Start-Process '%~f0' -Verb runAs"
    exit /b
)

netsh advfirewall firewall delete rule name="IzostatikTabak Guncelleme UDP" >nul 2>&1
netsh advfirewall firewall delete rule name="IzostatikTabak Guncelleme TCP" >nul 2>&1
netsh advfirewall firewall add rule name="IzostatikTabak Guncelleme UDP" dir=in action=allow protocol=UDP localport=47811 profile=any
netsh advfirewall firewall add rule name="IzostatikTabak Guncelleme TCP" dir=in action=allow protocol=TCP localport=47812 profile=any

echo.
echo Guvenlik duvari izinleri eklendi.
pause
