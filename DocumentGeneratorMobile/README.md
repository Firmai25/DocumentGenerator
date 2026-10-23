# Document Generator Mobile

Простой и корректный MAUI-проект для Android на .NET 8.

## Что есть
- форма документа
- создание счёта, акта или двух документов сразу
- локальное хранение черновика и истории в JSON
- сохранение настроек компании и папки выгрузки
- использование шаблонов DOCX

## Как запустить
1. Установите .NET 8 SDK.
2. Установите MAUI workload:
   ```bash
   dotnet workload install maui
   ```
3. В папке проекта выполните:
   ```bash
   dotnet restore
   dotnet build -f net8.0-android
   ```
4. Подключите Android-эмулятор или устройство и запустите проект из Visual Studio.

## Где сохраняются файлы
- Локальные данные: `%LOCALAPPDATA%\DocumentGeneratorMobile`
- Документы: `Documents\DocumentGenerator` по умолчанию
