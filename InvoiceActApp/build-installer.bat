@echo off
chcp 65001 >nul
rem === Сборка установщика: сначала .exe, затем InvoiceActApp-Setup-<версия>.exe ===
rem Нужны: .NET SDK и бесплатный Inno Setup 6 или новее (https://jrsoftware.org/isdl.php)
rem Если Inno Setup найти не удаётся, укажите путь к ISCC.exe первым параметром:
rem     build-installer.bat "D:\Tools\Inno Setup 6\ISCC.exe"
cd /d "%~dp0"

echo [1/2] Сборка программы...
dotnet publish InvoiceActApp.csproj -p:PublishProfile=SingleFile
if errorlevel 1 goto fail
if not exist "%~dp0bin\publish\InvoiceActApp.exe" goto missing

rem --- Поиск компилятора Inno Setup (версии 7 и 6, любой диск) ---
set "ISCC="
if not "%~1"=="" set "ISCC=%~1"
if defined ISCC if not exist "%ISCC%" goto badpath
if defined ISCC goto build

rem 1) Реестр: установщик Inno Setup записывает туда свою папку, на каком бы диске она ни была
for %%V in (7 6) do for %%K in ("HKLM\SOFTWARE\WOW6432Node" "HKLM\SOFTWARE" "HKCU\SOFTWARE") do for /f "tokens=2,*" %%A in ('reg query "%%~K\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup %%V_is1" /v InstallLocation 2^>nul') do if not defined ISCC if exist "%%B\ISCC.exe" set "ISCC=%%B\ISCC.exe"
if defined ISCC goto build

rem 2) Привычные папки на дисках C-H
for %%D in (C D E F G H) do for %%V in (7 6) do for %%P in ("Program Files (x86)" "Program Files" "Programs" "Tools" "Soft") do if not defined ISCC if exist "%%D:\%%~P\Inno Setup %%V\ISCC.exe" set "ISCC=%%D:\%%~P\Inno Setup %%V\ISCC.exe"
for %%D in (C D E F G H) do for %%V in (7 6) do if not defined ISCC if exist "%%D:\Inno Setup %%V\ISCC.exe" set "ISCC=%%D:\Inno Setup %%V\ISCC.exe"
for %%V in (7 6) do if not defined ISCC if exist "%LocalAppData%\Programs\Inno Setup %%V\ISCC.exe" set "ISCC=%LocalAppData%\Programs\Inno Setup %%V\ISCC.exe"
if defined ISCC goto build

rem 3) Переменная PATH
for /f "delims=" %%P in ('where ISCC.exe 2^>nul') do if not defined ISCC set "ISCC=%%P"
if defined ISCC goto build
goto noinno

:build
echo Найден компилятор: %ISCC%
echo [2/2] Сборка установщика...
"%ISCC%" "%~dp0installer\InvoiceActApp.iss"
if errorlevel 1 goto fail
echo.
echo Готово. Установщик лежит в папке installer\Output
start "" "%~dp0installer\Output"
goto end

:badpath
echo.
echo Файл не найден: %ISCC%
echo Проверьте путь к ISCC.exe.
goto end

:noinno
echo.
echo Не удалось найти Inno Setup: проверены реестр, папки на дисках C-H и переменная PATH.
echo.
echo Найдите в папке установки файл ISCC.exe и запустите скрипт так:
echo   build-installer.bat "полный\путь\к\ISCC.exe"
echo Если Inno Setup не установлен: https://jrsoftware.org/isdl.php
goto end

:missing
echo.
echo Сборка прошла, но bin\publish\InvoiceActApp.exe не найден. Найдите InvoiceActApp.exe внутри папки bin и сообщите, где он оказался.
goto end

:fail
echo.
echo Сборка не удалась. Скопируйте текст ошибки выше и пришлите его.

:end
pause
