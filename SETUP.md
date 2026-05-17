# Установка .NET 8 SDK

На вашем компьютере не найден .NET SDK. Без него проект не соберётся.

## Способ 1: Через winget (рекомендуется)

Откройте **PowerShell** или **cmd** (можно от имени администратора) и выполните:

```powershell
winget install Microsoft.DotNet.SDK.8
```

Дождитесь окончания установки.

## Способ 2: Установщик с сайта

1. Откройте в браузере: **https://dotnet.microsoft.com/download/dotnet/8.0**
2. В блоке **"Build apps - SDK"** найдите **SDK 8.0** (последняя версия).
3. Скачайте установщик для Windows:
   - **x64** — для большинства ПК: [Windows x64 installer](https://dotnet.microsoft.com/en-us/download/dotnet/thank-you/sdk-8.0.417-windows-x64-installer)
   - **x86** — только для 32-разрядной системы.
   - **Arm64** — для Windows на ARM.
4. Запустите скачанный `.exe` и пройдите шаги установки.

## После установки

1. **Закройте все окна терминала** (PowerShell, cmd) и откройте новое — чтобы обновился PATH.
2. Проверьте установку:
   ```powershell
   dotnet --version
   ```
   Должна отобразиться версия, например `8.0.417`.

3. Установите глобальный инструмент для миграций EF Core (один раз):
   ```powershell
   dotnet tool install --global dotnet-ef
   ```

4. Перейдите в папку проекта и соберите решение:
   ```powershell
   cd c:\Users\folki\Desktop\diplom
   dotnet restore
   dotnet build
   ```

Если после установки `dotnet --version` по-прежнему не работает, перезагрузите компьютер и проверьте снова.
