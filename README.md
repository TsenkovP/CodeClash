# CodeClash 🚀

[![CodeClash CI (.NET 9)](https://github.com/TsenkovP/CodeClash/actions/workflows/dotnet.yml/badge.svg)](https://github.com/TsenkovP/CodeClash/actions/workflows/dotnet.yml)
![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet)
![SignalR](https://img.shields.io/badge/SignalR-Live%20Leaderboard-16A34A?style=flat-square)
![NUnit Tests](https://img.shields.io/badge/NUnit%20Tests-Passed-16A34A?style=flat-square)

**CodeClash** е уеб платформа за организиране и провеждане на състезания по програмиране, хакатони и ИТ олимпиади. Приложението управлява цялостния състезателен процес: обявяване на събития с таймер, регистрация на ученически отбори, решаване на задачи по C# и SQL в реално време, автоматично оценяване, предаване на GitHub проекти, преглед на код от жури, класиране на живо чрез SignalR и генериране на PDF грамоти и протоколи.

---

## 🛠️ Технологичен стек

- **Платформа:** .NET 9 (ASP.NET Core MVC & Razor Pages)
- **ORM и База данни:** Entity Framework Core (SQLite / Microsoft SQL Server)
- **Комуникация в реално време:** ASP.NET Core SignalR
- **Изпълнение и проверка на код:** Roslyn (`Microsoft.CodeAnalysis.CSharp`) за C# и `Microsoft.Data.Sqlite` (in-memory) за SQL заявки
- **Документи и импорт:** QuestPDF (PDF протоколи и грамоти), ClosedXML (Excel `.xlsx`), UglyToad.PdfPig & DocumentFormat.OpenXml (импорт на задачи от `.pdf` и `.docx`)
- **Потребителски интерфейс:** Bootstrap 5, Highlight.js, Custom CSS Micro-Cards
- **CI/CD и Деплой:** GitHub Actions, Azure Web App & Docker

---

## 📌 Основни модули и функционалности

### 1. Състезателна Арена (`Arena` — C# & SQL)

- **Вграден компилатор и пясъчник (Sandbox):** Изпълнение на C# (.NET 9) и SQL заявки с изолирани примерни и скрити тестови случаи, ограничение по време и защита срещу опасни операции (`CodeSecurityValidator`).
- **Таймер и заключване на кръга:** Обратно броене в реално време и автоматично блокиране на предаването на решения след изтичане на крайния час (`EndDate`).
- **Интелигентен импорт от документи (`.pdf`, `.docx`, `.txt`, `.md`):** Автоматично разделяне на многозадачни документи, почистване на PDF математически символи и нестандартни булети, разпознаване на език (C#/SQL) и екран за предварителен преглед и редакция преди запис, плюс готов `.docx` шаблон за изтегляне.

### 2. Състезания (`Competitions`) и Отбори (`Teams`)

- Пълен CRUD цикъл с начален и краен час (`EventDate`, `EndDate`), период за регистрация (`IsOpenForRegistration`) и лимит на членовете (`MaxTeamMembers`).
- Регистрация на ученически отбори с ръководител/ментор, уникалност на името на отбора в рамките на състезанието и сървърна защита срещу записване в приключили събития.

### 3. Предадени проекти (`ProjectSubmissions`) и Админ Code Review

- Прикачване на финален проект с валидиран GitHub URL адрес и проверка през GitHub REST API.
- **Административен и жури панел (`/Admin/Home/Submissions`):** Филтриране на предадените решения по състезание, задача и статус, преглед на изходния код с оцветяване на синтаксиса (Highlight.js) и възможност за ръчна корекция на точките и обратната връзка.

### 4. Класиране на живо (`Leaderboard`), Протоколи и Грамоти

- **SignalR Live Updates (`/hubs/leaderboard`):** Таблицата с класирането се обновява автоматично при всяко ново решение в Арената или оценка от жури без презареждане на страницата.
- **Официален експорт:** Генериране на официални протоколи в **Excel (`.xlsx`)** и **PDF (`.pdf`)** с пълна поддръжка на кирилица.
- **PDF Грамоти и верификация:** Автоматично издаване на персонални грамоти с уникален код за проверка (`/Leaderboard/Verify`).

---

## 🏗️ Архитектура на проекта

    CodeClash.sln
    ├── CodeClash/                  # ASP.NET Core MVC уеб приложение, Controllers, Areas/Admin, Hubs, Views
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

       git clone [https://github.com/TsenkovP/CodeClash.git](https://github.com/TsenkovP/CodeClash.git)
       cd CodeClash

2. **Възстановяване на пакетите и стартиране на проекта:**

       dotnet restore
       dotnet build
       dotnet run --project CodeClash

3. **Отворете в браузър:**
   Навигирайте до адреса, изписан в конзолата (по подразбиране: `http://localhost:5064`). Базата данни, ролите (`Administrator`, `Judge`, `User`) и началните данни се инициализират автоматично при стартиране.

---

## 🐳 Стартиране с Docker (с една команда)

Проектът включва `Dockerfile` и `docker-compose.yml`, които изграждат уеб приложението и стартират Microsoft SQL Server 2022 контейнер:

    docker compose up --build -d

След стартиране приложението е достъпно на **`http://localhost:8080`**.

---

## 📋 Реализирани етапи и планове

- [x] Управление на роли и права чрез ASP.NET Core Identity (`Administrator`, `Judge`, `User`).
- [x] Автоматизирана проверка на GitHub хранилищата през GitHub REST API.
- [x] Експорт на протоколите от класирането в PDF и Excel формат + PDF грамоти с код за проверка.
- [x] Състезателна Арена с изолирано изпълнение на C# и SQL задачи и таймер на кръга.
- [x] Импорт на задачи от `.pdf`, `.docx`, `.txt` и `.md` документи с предварителен преглед и санитизация.
- [x] Класиране в реално време чрез SignalR и панел за преглед на код (`Code Review`) за журито.

---

## 📄 Лиценз

Проектът се разпространява под лиценз MIT.
