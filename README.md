# CodeClash 🚀

[![CodeClash CI (.NET 9)](https://github.com/TsenkovP/CodeClash/actions/workflows/dotnet.yml/badge.svg)](https://github.com/TsenkovP/CodeClash/actions/workflows/dotnet.yml)
![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet)
![SignalR](https://img.shields.io/badge/SignalR-Live%20Leaderboard-16A34A?style=flat-square)
![NUnit Tests](https://img.shields.io/badge/NUnit%20Tests-Passed-16A34A?style=flat-square)
[![Live Demo](https://img.shields.io/badge/Live%20Demo-Azure%20Web%20App-0078D4?style=flat-square&logo=microsoftazure)](https://codeclash-burgas-ewambtb9b7bhccgr.swedencentral-01.azurewebsites.net)

🌐 **Работеща уеб версия (Live Demo):** [https://codeclash-burgas-ewambtb9b7bhccgr.swedencentral-01.azurewebsites.net](https://codeclash-burgas-ewambtb9b7bhccgr.swedencentral-01.azurewebsites.net)

**CodeClash** е уеб платформа за организиране и провеждане на състезания по програмиране, хакатони и ИТ олимпиади. Приложението управлява цялостния състезателен процес: регистрация с имейл или Google акаунт, обявяване на събития с таймер, регистрация на ученически отбори, решаване на задачи по C# и SQL в реално време, автоматично оценяване, предаване на GitHub проекти, преглед на код от жури, класиране на живо чрез SignalR и генериране на PDF грамоти и протоколи.

---

## 🛠️ Технологичен стек

- **Платформа:** .NET 9 (ASP.NET Core MVC & Razor Pages)
- **Идентичност и сигурност:** ASP.NET Core Identity, Google OAuth 2.0, Persistent Data Protection Keys
- **ORM и База данни:** Entity Framework Core (SQLite с постоянно съхранение `/home/site/data` в Azure / Microsoft SQL Server)
- **Комуникация в реално време:** ASP.NET Core SignalR
- **Изпълнение и проверка на код:** Roslyn (`Microsoft.CodeAnalysis.CSharp`) за C# и `Microsoft.Data.Sqlite` (in-memory) с T-SQL съвместимост за SQL заявки
- **Документи и импорт:** QuestPDF (PDF протоколи и грамоти), ClosedXML (Excel `.xlsx`), UglyToad.PdfPig & DocumentFormat.OpenXml (импорт на задачи от `.pdf` и `.docx` + примерни `.sql`/`.db` бази данни)
- **Потребителски интерфейс:** Bootstrap 5, Highlight.js, Custom CSS Micro-Cards
- **CI/CD и Деплой:** GitHub Actions, Azure App Service & Docker

---

## 📌 Основни модули и функционалности

### 1. Автентикация и потребителски профили (`Identity` & `Google OAuth 2.0`)

- **Вход и регистрация с Google:** Интегрирана поддръжка на Google OAuth 2.0 с автоматично създаване на потребителски профил, попълване на имена от Google акаунта и присвояване на роля `User`.
- **Локална регистрация и управление на роли:** Персонализирани страници на български език за регистрация (с име, фамилия и училище/организация) и вход, както и управление на права (`Administrator`, `Judge`, `User`).
- **Постоянни сесии и данни в облака:** Съхранение на SQLite базата данни и криптографските ключове (`DataProtection`) в постоянната директория `/home/site/data` на Azure App Service, гарантиращо запазване на потребителите, задачите и активните сесии при рестарт или нов деплой.

### 2. Състезателна Арена (`Arena` — C# & SQL)

- **Вграден компилатор и пясъчник (Sandbox):** Изпълнение на C# (.NET 9) и SQL заявки с изолирани примерни и скрити тестови случаи, ограничение по време и защита срещу опасни операции (`CodeSecurityValidator`).
- **T-SQL към SQLite съвместимост:** Автоматична транслация на популярни T-SQL конструкции (`SELECT TOP N`, конкатенация с `+`) при проверка на ученически SQL заявки в изолираната in-memory база.
- **Таймер и заключване на кръга:** Обратно броене в реално време и автоматично блокиране на предаването на решения след изтичане на крайния час (`EndDate`).
- **Интелигентен импорт от документи и бази данни (`.pdf`, `.docx`, `.txt`, `.md` + `.sql`, `.db`, `.sqlite`):**
  - Автоматично разделяне на многозадачни документи, пропускане на слайдове с решения (`Solution:`) и извличане на очакван изход от секции `Example` или референтни заявки.
  - Качване на примерна база данни (`.sql` скрипт или `.db`/`.sqlite` файл) заедно с документа за автоматично инициализиране на таблиците и данните по всички SQL задачи, плюс вградена учебна база `SoftUni` и масово превключване на езика (`C#` / `SQL`) с един клик.

### 3. Състезания (`Competitions`) и Отбори (`Teams`)

- Пълен CRUD цикъл с начален и краен час (`EventDate`, `EndDate`), период за регистрация (`IsOpenForRegistration`) и лимит на членовете (`MaxTeamMembers`).
- Регистрация на ученически отбори с ръководител/ментор, уникалност на името на отбора в рамките на състезанието и сървърна защита срещу записване в приключили събития.

### 4. Предадени проекти (`ProjectSubmissions`) и Админ Code Review

- Прикачване на финален проект с валидиран GitHub URL адрес и проверка през GitHub REST API.
- **Административен и жури панел (`/Admin` и `/Admin/Home/Submissions`):** Управление на ролите на журито, преглед на регистрираните потребители, филтриране на предадените решения по състезание, задача и статус, преглед на изходния код с оцветяване на синтаксиса (Highlight.js) и ръчна корекция на точките и обратната връзка.

### 5. Класиране на живо (`Leaderboard`), Протоколи и Грамоти

- **SignalR Live Updates (`/hubs/leaderboard`):** Таблицата с класирането се обновява автоматично при всяко ново решение в Арената или оценка от жури без презареждане на страницата.
- **Официален експорт:** Генериране на официални протоколи в **Excel (`.xlsx`)** и **PDF (`.pdf`)** с пълна поддръжка на кирилица.
- **PDF Грамоти и верификация:** Автоматично издаване на персонални грамоти с уникален код за проверка (`/Leaderboard/Verify`).

---

## 🏗️ Архитектура на проекта

    CodeClash.sln
    ├── CodeClash/                  # ASP.NET Core MVC уеб приложение, Controllers, Areas/Admin, Areas/Identity, Hubs, Views
    ├── CodeClash.Common/           # Общи константи, роли и изброими типове (ProblemLanguage, SubmissionStatus)
    ├── CodeClash.Data/             # ApplicationDbContext, миграции и DbInitializer
    ├── CodeClash.Data.Models/      # Entity модели (Competition, Team, CodingProblem, ProblemTestCase, CodeSubmission, ...)
    ├── CodeClash.Services.Data/    # Бизнес логика (Arena, DocumentImport, Leaderboard, Export, Certificate, GitHub)
    ├── CodeClash.Web.ViewModels/   # ViewModels за формуляри, импорт, класиране и админ преглед
    └── CodeClash.Services.Tests/   # NUnit модулни тестове

---

## ⚙️ Инсталация и локално стартиране

### Предварителни изисквания

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [JetBrains Rider](https://www.jetbrains.com/rider/) или [Visual Studio](https://visualstudio.microsoft.com/)
- *(По избор)* Microsoft SQL Server — в режим `Development` приложението използва локална SQLite база (`CodeClash.db`) без нужда от допълнителна конфигурация.

### Инструкции за пускане

1. **Клониране на хранилището:**

       git clone https://github.com/TsenkovP/CodeClash.git
       cd CodeClash

2. *(По избор)* **Настройка на Google OAuth 2.0 за локална разработка:**

       dotnet user-secrets set "Authentication:Google:ClientId" "<YOUR_CLIENT_ID>" --project CodeClash
       dotnet user-secrets set "Authentication:Google:ClientSecret" "<YOUR_CLIENT_SECRET>" --project CodeClash

3. **Възстановяване на пакетите и стартиране на проекта:**

       dotnet restore
       dotnet build
       dotnet run --project CodeClash

4. **Отворете в браузър:**
   Навигирайте до адреса, изписан в конзолата (по подразбиране: `http://localhost:5064`). Базата данни, ролите (`Administrator`, `Judge`, `User`) и началните данни се инициализират автоматично при стартиране.

---

## 🐳 Стартиране с Docker (с една команда)

Проектът включва `Dockerfile` и `docker-compose.yml`, които изграждат уеб приложението и стартират Microsoft SQL Server 2022 контейнер:

    docker compose up --build -d

След стартиране приложението е достъпно на **`http://localhost:8080`**.

---

## 🧪 Модулни тестове и покритие (Unit Tests)

Проектът включва **25+ модулни теста** на базата на **NUnit** и **EF Core InMemory** в проекта `CodeClash.Services.Tests`, покриващи основните бизнес услуги и защити:

| Тестов пакет (`CodeClash.Services.Tests`) | Покрита бизнес логика |
| :--- | :--- |
| `ArenaServiceTests` | Компилация и изпълнение на C# (Roslyn) и SQL (SQLite), защита от опасни системни операции (`CodeSecurityValidator`), изчисляване на точки |
| `DocumentImportAndAdminArenaTests` | Импорт на многозадачни документи, санитизация и транслация на T-SQL схеми, качване на `.sql`/`.db` бази данни, админ управление на видимост и масово изтриване |
| `ServicesTests` | Управление на състезания, регистрация на отбори, проверка на срокове и валидации на бизнес правилата |
| `LeaderboardExportServiceTests` | Изчисляване на класиране, генериране на официални протоколи в Excel (`.xlsx`) и PDF (`.pdf`) |
| `CertificateServiceTests` | Генериране на персонални PDF грамоти с уникален код и верификация |
| `GitHubServiceTests` | Валидация на GitHub URL адреси и интеграция с GitHub REST API |

Стартиране на тестовете и измерване на покритието:

    dotnet test CodeClash.sln --collect:"XPlat Code Coverage"

---

## 📋 Реализирани етапи и планове

- [x] Управление на роли и права чрез ASP.NET Core Identity (`Administrator`, `Judge`, `User`) и вход/регистрация с Google OAuth 2.0.
- [x] Автоматизирана проверка на GitHub хранилищата през GitHub REST API.
- [x] Експорт на протоколите от класирането в PDF и Excel формат + PDF грамоти с код за проверка.
- [x] Състезателна Арена с изолирано изпълнение на C# и SQL задачи, T-SQL съвместимост и таймер на кръга.
- [x] Импорт на задачи от `.pdf`, `.docx`, `.txt` и `.md` документи заедно с примерни `.sql`/`.db` бази данни и автоматично извличане на очаквания изход.
- [x] Класиране в реално време чрез SignalR и панел за преглед на код (`Code Review`) за журито.
- [x] Постоянно съхранение на базата данни и криптографските ключове (`/home/site/data`) в Azure App Service с автоматичен CI/CD деплой през GitHub Actions.

---

## 📄 Лиценз

Проектът се разпространява под лиценз MIT.
