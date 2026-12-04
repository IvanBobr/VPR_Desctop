# ВПР.СП — Сервис подготовки к ВПР

Десктопное приложение для подготовки к Всероссийским проверочным работам.

**Стек:** C# · .NET 8 · WinForms · SQLite (Entity Framework Core) · Windows 10/11 x64

---

## Для пользователей

1. Откройте страницу релиза: **[Releases → v3.0.0](https://github.com/IvanBobr/VPR_Desctop/releases#release-v3.0.0)**.
2. В блоке **Assets** скачайте **`Vpr.Desktop-v3.0.0-win-x64-SingleExe.zip`** (~67 МБ).
   > Файлы `Source code (zip/tar.gz)` и `Vpr.Desktop-v3.0.0-source.zip` — это исходники без exe, они нужны только разработчикам.
3. Распакуйте архив: внутри папка `SingleExe` с `Vpr.Desktop.exe`, `tasks.json` и папкой `picters`.
4. Запустите `Vpr.Desktop.exe`.

**Данные для входа:** логин `student`, пароль `123456`.

Установка .NET Runtime не требуется — exe собран как self-contained. База данных создаётся автоматически в `%LOCALAPPDATA%\Vpr.Desktop\vpr.db`, поэтому при замене exe результаты сохраняются.

---

## Для разработчиков

**Требования:** Windows 10/11 x64, .NET 8 SDK.

Можно склонировать репозиторий или скачать `Vpr.Desktop-v3.0.0-source.zip` из [Assets релиза](https://github.com/IvanBobr/VPR_Desctop/releases/tag/v3.0.0) (там только код, без exe).

```powershell
# 1. Клонирование
git clone https://github.com/IvanBobr/VPR_Desctop.git
cd VPR_Desctop

# 2. Восстановление пакетов
dotnet restore .\Vpr.Desktop\Vpr.Desktop.slnx

# 3. Запуск из исходников
dotnet run --project .\Vpr.Desktop\Vpr.Desktop\Vpr.Desktop.csproj
```

**Сборка одного exe для Windows x64:**

```powershell
dotnet publish .\Vpr.Desktop\Vpr.Desktop\Vpr.Desktop.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o .\publish\SingleExe
```

После публикации рядом с `Vpr.Desktop.exe` должны находиться `tasks.json` и папка `picters` (копируются из проекта автоматически).

При старте приложение применяет миграции EF Core и заполняет пустую базу демонстрационными предметами, заданиями и вариантами.

---

## Архитектура

Решение состоит из трёх слоёв; зависимости направлены сверху вниз: `Vpr.Desktop → Vpr.Data → Vpr.Core`.

| Слой | Назначение | Содержимое |
|------|------------|------------|
| **Vpr.Core** | Ядро, не зависит от UI и БД | DTO/модели (`Models`), контракты репозиториев (`Contracts`), интерфейсы `IUserService`/`IAttemptService`/`IExportService`, моки для UI |
| **Vpr.Data** | Доступ к данным | `AppDbContext`, сущности, миграции, `SqliteTaskRepository`, сервисы `UserService`, `AttemptService`, `ExportService`, сидеры `DbSeeder`/`DbInitializer` |
| **Vpr.Desktop** | Интерфейс и точка входа | WinForms-экраны (`UserControls`: вход, каталог, тест, кабинет), `MainForm`, `Program.cs` |

**Dependency Injection.** Слои общаются только через интерфейсы `Vpr.Core`. Реализации внедряются вручную в composition root — методе `Main()` (`Program.cs`): создаются `DbContextOptions`, `IDbContextFactory<AppDbContext>`, затем `SqliteTaskRepository`, `UserService` и `AttemptService` передаются в конструктор `MainForm` и далее в пользовательские контролы. Благодаря этому слой данных можно подменить моками и тестировать UI без БД.
