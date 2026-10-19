@echo off
chcp 65001 >nul
rem Лёгкий .exe (несколько МБ). На компьютере нужен установленный .NET 8 Desktop Runtime.
rem Нужен .NET SDK (он уже есть, если установлена Visual Studio с .NET).
cd /d "%~dp0"
echo Идёт сборка, подождите...
dotnet publish InvoiceActApp.csproj -p:PublishProfile=SingleFileLight
if errorlevel 1 goto fail
if not exist "%~dp0bin\publish-light\InvoiceActApp.exe" goto missing
echo.
echo Готово. Файл: %~dp0bin\publish-light\InvoiceActApp.exe
echo Для переноса на другой компьютер скопируйте InvoiceActApp.exe, а шаблоны и данные перенесите через "Настройки - Резервная копия".
start "" "%~dp0bin\publish-light"
goto end
:missing
echo.
echo Сборка прошла, но файл не найден в папке bin\publish-light.
echo Найдите InvoiceActApp.exe внутри папки bin и сообщите, где он оказался.
goto end
:fail
echo.
echo Сборка не удалась. Скопируйте текст ошибки выше и пришлите его.
:end
pause
