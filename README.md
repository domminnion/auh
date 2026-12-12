# Amnesia User Helper

**Раздельное туннелирование Amnezia VPN для Windows.**

[Скачать AUH.exe для Windows x64](https://fagomson.info/ru/projects/amnesia-user-helper/#download) · [Инструкция](https://fagomson.info/ru/guide/) · [English](./README.en.md)

AUH помогает выбрать, какие приложения будут работать через VPN. Утилита сохраняет выбор в резервную копию, которую можно импортировать в Amnezia VPN. `AUH.exe` запускается без установки.

## Быстрый старт

1. Экспортируйте резервную копию из Amnezia VPN и откройте её в AUH. Подойдёт копия с пустым списком исключений.
2. Запустите сканирование и отметьте приложения, которые должны использовать VPN. Кнопка **«Отметить наоборот»** меняет текущий выбор на обратный.
3. Сохраните новый файл `.backup` и импортируйте его в Amnezia VPN. После импорта правила применяет клиент Amnezia VPN.

В инструкции есть [пример для Edge и Discord](https://fagomson.info/ru/examples/) и другие сценарии настройки. Обзоры проекта выходят на [канале Fagomson](https://www.youtube.com/@fagomson).

## Сборка

Для сборки нужны Windows и .NET 8 SDK. Выполните команду из корня репозитория.

```powershell
dotnet publish .\AmneziaBackupBuilderWpf\AmneziaBackupBuilderWpf\AmneziaBackupBuilderWpf.csproj -c Release -p:PublishProfile=WinX64SingleFile -o .\artifacts\win-x64
```

Готовый файл находится в `artifacts\win-x64\AUH.exe`.

Проверки чтения и сохранения резервных копий можно запустить командой `dotnet run --project .\tests\AUH.BackupSmoke\AUH.BackupSmoke.csproj -c Release`.

## Поддержка проекта

Если AUH оказался полезен, поддержать разработку можно через [страницу донатов на Fagomson.info](https://fagomson.info/ru/support/).

## Лицензия

Amnesia User Helper — независимый проект Fagomson. Код опубликован на условиях [GNU GPL версии 3 или более поздней](./LICENSE).
