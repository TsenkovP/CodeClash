# CodeClash 🚀

[![CodeClash CI (.NET 9)](https://github.com/TsenkovP/CodeClash/actions/workflows/dotnet.yml/badge.svg)](https://github.com/TsenkovP/CodeClash/actions/workflows/dotnet.yml)
![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet)
![SignalR](https://img.shields.io/badge/SignalR-Live%20Leaderboard-16A34A?style=flat-square)
![NUnit Tests](https://img.shields.io/badge/NUnit%20Tests-Passed-16A34A?style=flat-square)
[![Live Demo](https://img.shields.io/badge/Live%20Demo-Azure%20Web%20App-0078D4?style=flat-square&logo=microsoftazure)](https://codeclash-burgas-ewambtb9b7bhccgr.swedencentral-01.azurewebsites.net)

🌐 **Работеща уеб версия (Live Demo):** [https://codeclash-burgas-ewambtb9b7bhccgr.swedencentral-01.azurewebsites.net](https://codeclash-burgas-ewambtb9b7bhccgr.swedencentral-01.azurewebsites.net)

**CodeClash** е уеб платформа за организиране и провеждане на състезания по програмиране, хакатони, теоретични тестове и ИТ олимпиади. Приложението управлява цялостния състезателен и изпитен процес: регистрация с имейл или Google акаунт, обявяване на събития с таймер, регистрация и редакция на ученически отбори, решаване на задачи по C# и SQL в реално време, електронни тестове (**SmartTest**) с импорт от `.pdf`/`.docx`, предаване на GitHub проекти, преглед и оценяване от проверяващи/жури, класиране на живо чрез SignalR и генериране на PDF грамоти и протоколи.

---

## 🛠️ Технологичен стек

- **Платформа:** .NET 9 (ASP.NET Core MVC & Razor Pages)
- **Идентичност и сигурност:** ASP.NET Core Identity, Google OAuth 2.0, Persistent Data Protection Keys
- **ORM и База данни:** Entity Framework Core с миграции (`CodeClash.Data/Migrations`) — Microsoft SQL Server (`Server=127.0.0.1,1433;Database=CodeClashDb`) и автоматичен SQLite fallback за разработка/облак
- **Комуникация в реално време:** ASP.NET Core SignalR
- **Изпълнение и проверка на код:** Roslyn (`Microsoft.CodeAnalysis.CSharp`) за C# и `Microsoft.Data.Sqlite` (in-memory) с T-SQL съвместимост за SQL заявки
- **Документи и импорт:** QuestPDF (PDF протоколи и грамоти), ClosedXML (Excel `.xlsx`), UglyToad.PdfPig & DocumentFormat.OpenXml (импорт на задачи и SmartTest тестове от `.pdf` и `.docx`)
- **Потребителски интерфейс:** Bootstrap 5, Highlight.js, Custom CSS Micro-Cards
- **CI/CD и Деплой:** GitHub Actions, Azure App Service & Docker

---

## 📌 Основни модули и функционалности

### 1. Автентикация и управление на роли (`Identity` & `Google OAuth 2.0`)

- **Вход и регистрация с Google:** Интегрирана поддръжка на Google OAuth 2.0 с автоматично създаване на потребителски профил и присвояване на роля `User`.
- **Роли и права:** Три нива на достъп — `Administrator` (пълен административен контрол), `Judge` / **Проверяващ** (проверка и оценяване на код и тестове) и `User` (участник/ментор).
- **Постоянни сесии и данни в облака:** Съхранение на базата данни и криптографските ключове (`DataProtection`) в `/home/site/data` на Azure App Service.

### 2. Състезателна Арена (`Arena` — C# & SQL)

- **Вграден компилатор и пясъчник (Sandbox):** Изпълнение на C# (.NET 9) и SQL заявки с примерни и скрити тестови случаи, защита срещу опасни операции (`CodeSecurityValidator`), търсене по заглавие и филтриране по език и статус.
- **T-SQL към SQLite съвместимост:** Автоматична транслация на `SELECT TOP N`, конкатенация с `+` и ясна диагностика при грешка в схемата (`Setup SQL`).
- **Интелигентен импорт от документи и бази данни (`.pdf`, `.docx`, `.txt`, `.md` + `.sql`, `.db`, `.sqlite`):** Автоматично разделяне на многозадачни документи, извличане на тестови случаи и зареждане на примерна база данни.

### 3. Електронни тестове (`SmartTest` — Избираем и отворен отговор)

- **Комбинирани тестове:** Поддръжка на въпроси с избираем отговор (`SingleChoice`) и въпроси с отворен отговор (`OpenAnswer`) с таймер с обратно броене, автоматично предаване при изтичане на времето и моментално изчисляване на точки, процент и оценка по шестобалната система.
- **Импорт на тестове от Word (`.docx`) и PDF (`.pdf`):** Автоматично разпознаване на заглавие, време за работа, въпроси с варианти `А, Б, В, Г`, отворени въпроси и секция **„КЛЮЧ С ВЕРНИТЕ ОТГОВОРИ“** с преглед преди публикуване.
- **Панел за Проверяващ (`/Tests/Review`):** Преглед на всички предадени тестове и ръчна корекция на точките на въпросите от потребители с роля `Judge` (Проверяващ) или `Administrator`.

### 4. Състезания (`Competitions`) и Отбори (`Teams`)

- Пълен CRUD цикъл върху състезанията с начален и краен час (`EventDate`, `EndDate`), период за регистрация и лимит на членовете (`MaxTeamMembers`).
- Регистрация, добавяне на състезатели и редакция на отбори (`Team/Edit`) от ментора на отбора или администратор.

### 5. Административен панел (`/Admin`), Класиране на живо (`SignalR`) и Грамоти

- **Админ панел:** Пълен списък на регистрираните потребители с търсачка и филтър по роля, смяна на роля (`User` / `Judge (Проверяващ)` / `Administrator`) само от администратор, изтриване на потребители и Code Review на предадените решения.
- **SignalR Live Leaderboard (`/hubs/leaderboard`):** Автоматично обновяване на класирането в реално време, официален експорт в **Excel (`.xlsx`)** и **PDF (`.pdf`)** и издаване на персонални PDF грамоти с уникален код за проверка (`/Leaderboard/Verify`).

---

## 🏗️ Архитектура на проекта

    CodeClash.sln
    ├── CodeClash/                  # ASP.NET Core MVC уеб приложение, Controllers, Areas/Admin, Areas/Identity, Hubs, Views
    ├── CodeClash.Common/           # Общи константи, роли и изброими типове
    ├── CodeClash.Data/             # ApplicationDbContext, EF Core Migrations и DbInitializer
    ├── CodeClash.Data.Models/      # Entity модели (Competition, Team, CodingProblem, ProblemTestCase, CodeSubmission, ...)
    ├── CodeClash.Services.Data/    # Бизнес логика (Arena, SmartTest, DocumentImport, Leaderboard, Export, Certificate, GitHub)
    ├── CodeClash.Web.ViewModels/   # ViewModels за формуляри, тестове, импорт, класиране и админ преглед
    └── CodeClash.Services.Tests/   # NUnit модулни тестове

---

## ⚙️ Инсталация, конфигурация и миграции

### Предварителни изисквания

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- Microsoft SQL Server (конфигуриран в `CodeClash/appsettings.json` на `Server=127.0.0.1,1433;Database=CodeClashDb`) или SQLite в режим `Development`

### Стъпки за локално стартиране

1. **Клониране на хранилището:**

       git clone https://github.com/TsenkovP/CodeClash.git
       cd CodeClash

2. **Конфигуриране на връзката към SQL Server (`CodeClash/appsettings.json`):**
   Попълнете паролата за `DefaultConnection` в `CodeClash/appsettings.json` или чрез `dotnet user-secrets`:

       dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1,1433;Database=CodeClashDb;User Id=sa;Password=<YOUR_SQL_PASSWORD>;TrustServerCertificate=True;" --project CodeClash

   *(Забележка: В режим `Development`, ако `DatabaseProvider` не е зададен на `SqlServer`, приложението автоматично използва локална SQLite база `CodeClash.db` без нужда от инсталиран SQL Server.)*

3. **Прилагане на EF Core миграциите (при използване на SQL Server):**

       dotnet ef database update --project CodeClash.Data --startup-project CodeClash

4. **Стартиране на приложението:**

       dotnet restore
       dotnet build
       dotnet run --project CodeClash

   При стартиране `DbInitializer.SeedAsync` автоматично създава ролите (`Administrator`, `Judge`, `User`) и началните данни.

---

## 🐳 Стартиране с Docker

    docker compose up --build -d

Приложението стартира на **`http://localhost:8080`** заедно с Microsoft SQL Server 2022 контейнер.

---

## 🧪 Модулни тестове (NUnit)

Проектът включва **30 модулни теста** в `CodeClash.Services.Tests`, покриващи бизнес услугите за състезания, отбори, Арена (C# и SQL изпълнение), импорт на документи, SmartTest оценяване, класиране, експорт и грамоти:

    dotnet test CodeClash.sln --collect:"XPlat Code Coverage"

---

## 📄 Лиценз

Проектът се разпространява под лиценз MIT.
