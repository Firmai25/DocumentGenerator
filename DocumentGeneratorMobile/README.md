# Document Generator Mobile

Это базовый Android-приложение на .NET MAUI для генерации счёта и акта.

## Что сделано
- проект MAUI для Android на .NET 8
- форма с полями: номер документа, отправитель, адрес, данные заявки, даты, цена
- сохранение черновика в Preferences
- генерация `.docx` через Open XML SDK
- открытие папки с документом

## Запуск
1. Установите .NET 8 SDK.
2. Установите workload MAUI:
   ```bash
   dotnet workload install maui
   ```
3. Запустите проект:
   ```bash
   dotnet build DocumentGeneratorMobile/DocumentGeneratorMobile.csproj -f net8.0-android
   ```
4. Подключите Android-устройство или эмулятор и запустите проект из Visual Studio или через `dotnet run`.

## Дальше можно добавить
- экран настроек
- список отправителей
- создание акта отдельно и вместе с счётом
- экспорт в PDF
- работа с шаблонами Word
- синхронизация с сервером
